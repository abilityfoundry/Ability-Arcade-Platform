# The API, from the website's side

How the site talks to the Ability Arcade API: how requests get there, how
sign-in works, every endpoint the site calls, and how to add or change one.

This covers the **website** only. The games (Unity, VR and WebGL) use the same
API differently: a bearer token instead of a cookie, and the save and sync
endpoints. They'll get their own document.

The API itself is a separate Cloudflare Worker in `Server/cloudflare/worker/`
(`ability-foundry-api`), with its own package, tests and deploys. When this
document and the Worker's code disagree, the code is right; fix this document.

---

## 1. How a request gets there

```
browser ──/v1/*──▶ site Worker (abilityarcade.com) ──HTTPS──▶ API Worker (ability-foundry-api)
                   src/pages/v1/[...path].ts                 Server/cloudflare/worker/
                                                                 ├─ D1 (sessions, events, Caretakers)
                                                                 └─ R2 (saves)
```

- **The browser only ever calls its own origin**, at `/v1/...`. Page scripts
  build URLs with `workerUrl()` (`src/scripts/config.ts`), which returns a
  same-origin path.
- **`src/pages/v1/[...path].ts` forwards every `/v1` request** through the
  `API` service binding (`wrangler.jsonc`), unchanged: method, headers, body,
  query. A service binding is a direct Worker-to-Worker call on the same
  Cloudflare account; the request never crosses the public internet.
  Redirects aren't followed (`redirect: "manual"`), and the API's response
  comes back as it is. `src/middleware.ts` then adds the site's security
  headers, keeping any the API already set.
- **Why a proxy.** The session cookie is set by the API, but because the
  browser receives it from `abilityarcade.com` it's a first-party cookie.
  Browsers that block third-party cookies still keep it, and there's no CORS.
  The API has no public `workers.dev` address, so `abilityarcade.com/v1` is
  its only public entrance.
- **Cross-site request forgery.** The cookies are `SameSite=Lax`, so another
  site's POST doesn't carry them, and the API refuses any POST, PUT or DELETE
  whose `Origin` isn't in its `ALLOWED_ORIGINS` (`403 forbidden_origin`).
  The site's own origins (live, staging, `localhost:4321` for `npm run dev`)
  must stay in that list, or signing in and every change from the site
  fails.
  Astro's own origin check is off (`security.checkOrigin: false` in
  `astro.config.ts`): it covered only the `/v1` proxy and refused the headset's
  and the app's POSTs. The smoke test checks a native client's POST reaches the
  API.
- **Staging and live share one API, one database and one Firebase project.**
  Anything done on staging happens to real records. See
  [README-Hosting.md](./README-Hosting.md).

### Local development hits the real API

`npm run dev` forwards `/v1` to the same deployed API as staging and live
(the binding is marked `remote`, so local development calls the deployed
Worker; it needs `npx wrangler login`).
Signing in locally signs in to real accounts, and approving a request locally
really connects a Caretaker to a Player. **Use the dedicated test accounts
only.** The browser suite (section 6) never reaches the API at all.

---

## 2. Signing in

Both roles sign in with Firebase email and password, then exchange the
Firebase ID token for the API's own session cookie. After that, every API
call is authorized by the cookie alone; the page never handles a token again.

```
1. signInWithEmailAndPassword          (Firebase, in the browser)
2. POST /v1/auth/session  { idToken }  (API verifies it with Google's public keys)
3. ◀── 200 { playerId, expiresInSec }  + Set-Cookie: xogo_session=…; HttpOnly
4. GET /v1/me/…                        (cookie sent automatically)
```

|          | Player                  | Caretaker                         |
| -------- | ----------------------- | --------------------------------- |
| Module   | `src/scripts/auth.ts`   | `src/scripts/caretaker-auth.ts`   |
| Exchange | `POST /v1/auth/session` | `POST /v1/caretaker/auth/session` |
| Cookie   | `xogo_session`          | `xogo_caretaker_session`          |
| Sign out | `POST /v1/auth/logout`  | `POST /v1/caretaker/auth/logout`  |
| Returns  | `playerId`              | `caretakerId`                     |

Things to know:

- **An account has one role.** A Firebase sign-in belongs to one account,
  which is either a Player or a Caretaker, chosen at sign-up
  (`POST /v1/accounts`). The session exchange never creates an account: it
  returns `403 account_required` when sign-up isn't finished and
  `409 role_conflict` when the account is the other role. Each role still has
  its own module, its own Firebase app instance and its own cookie. **A page
  imports one of the two modules, never both.**
- **IDs are the API's own** (`playerId`, `caretakerId`), never Firebase UIDs.
  Don't send or store Firebase UIDs.
- **The cookie lasts one hour** (`Max-Age=3600`) and nothing renews it in
  the background. Firebase keeps its user in IndexedDB, so a new cookie can be
  had without asking for the password again:
  - **Caretaker pages** re-exchange on every load: `watchAuth` reports the
    Firebase user, and the page calls `exchangeFirebaseIdTokenForCaretaker`
    before loading data.
  - **Player pages** (`/dashboard`, `/play`) just use the cookie. When it has
    expired they get a 401 and go to `/account?next=…`, which re-exchanges
    (`exchangeFirebaseIdToken`) and sends them straight back. The visitor sees
    a quick bounce, not a sign-in form.

  A page left open for over an hour gets 401s on its next call, until it's
  reloaded.

- **The cookie is `HttpOnly`**, so page scripts can't read it. Whether someone
  is signed in is only known by asking the API. The header's "signed in as"
  hint (`src/config/signed-in-role.ts`) is a display hint saved at sign-in,
  never a credential.
- **Sign-out clears both** the API cookie and the Firebase user
  (`logout()` in each module). The Player account page then confirms it with
  a follow-up request that must return 401, and offers a retry if it doesn't.

### Signing up

An account is created only by sign-up, and only once its email is verified.
`/sign-up` asks Player or Caretaker; each choice has its own page
(`/player-sign-up`, `/caretaker-sign-up`) that imports only its own role's
module, like the sign-in pages.

```
1. createUserWithEmailAndPassword             (Firebase; an email that already has a
                                               sign-in signs in with the same password instead)
2. sendEmailVerification                      (Firebase sends the link, back to this page)
3. user.reload() until emailVerified          ("I've opened the link", or on return from the link)
4. POST /v1/accounts  { role }                (Authorization: Bearer <fresh ID token>)
5. ◀── 201 { accountId, role }                (200 if it already exists with this role)
6. POST /v1/auth/session  (or caretaker)      (session cookie, then on to the dashboard)
```

| Where                                | Module                                                                                                               |
| ------------------------------------ | -------------------------------------------------------------------------------------------------------------------- |
| Firebase steps, shared by both roles | `src/scripts/sign-up.ts` (`signUpFor`, called by `auth.ts` and `caretaker-auth.ts` with their own Firebase instance) |
| The page's steps                     | `src/scripts/sign-up-page.ts`, markup `src/components/SignUpFlow.astro`                                              |
| The request                          | `createAccount` in `src/scripts/session-exchange.ts`                                                                 |

The page works out its step from whoever is signed in to Firebase: nobody
(email and password), unverified (check your email), verified (create the
account). So it also finishes a sign-up that was interrupted, and it's where
the sign-in pages send someone whose sign-up isn't finished.

**When the account can't be used.** Sign-in pages and sign-up turn the API's
account errors into a message and the one link that fixes it
(`src/scripts/account-problems.ts`):

| API answer                                   | Message                                      | Link                     |
| -------------------------------------------- | -------------------------------------------- | ------------------------ |
| `403 account_required` or `email_unverified` | Setting up your account isn't finished       | This role's sign-up page |
| `409 role_conflict`                          | This email belongs to the other account type | The other role's sign-in |

The Firebase sign-in is kept, so the linked page carries on without asking
for the password again. The session exchange raises `ApiRequestError`, which
keeps the status and code; `apiErrorCode(error)` reads it.

### Linking a headset

A headset signs in by showing a code that a signed-in person enters on
`/link` (then `/player-link` or `/caretaker-link`). The whole flow, and what a
Player's versus a Caretaker's approval grants, is in
[`Unity/docs/README-Devices.md`](../../Unity/docs/README-Devices.md). On the website:

- The link pages use only the session cookie (`src/scripts/device-links.ts`),
  never Firebase, so they work for whoever is signed in as that page's role.
  Signed out, they offer sign-in and sign-up with `?next=player-link` (or
  `caretaker-link`) and the code, and those pages come straight back
  (`linkReturn`, which honors only that exact page). The verification email
  keeps the query too.
- `?code=` from the headset's QR code fills the code in; the confirm step
  shows it large so it can be checked against the headset.
- The **Headsets** section on each account page lists linked headsets, with
  Remove behind an in-place confirmation.

A signed-in page (`/play`, `/dashboard`, the Caretaker pages) runs a check in
`<head>` before anything is painted (`signInGateScript` in
`src/config/signed-in-role.ts`). If this browser isn't signed in as the page's
role, it hides the page and goes straight to that role's sign-in page, with
`?next=` to come back. There's no API call and no flash of the page.

It reads a per-role flag in `localStorage` that sign-in sets and sign-out or
any 401 clears. It only decides what to show: the API still checks every
request. If the flag is wrong (for example, set but the session has expired),
the page's own API call catches it, as below.

### When a signed-in page gets a 401

- **A 401 always sends the visitor to sign in**, with `?next=<page>`
  (`redirectToSignIn` / `redirectToCaretakerSignIn`), however many times it
  happens. After signing in, the sign-in page sends them back. Only known
  page names are accepted for `next`, so it can't be used to send someone to
  another site.
- **The one exception is a sign-in that didn't stick.** Just before sending
  someone back, the sign-in page marks the return trip in `sessionStorage`
  (`markReturnFromSignIn` / `markCaretakerReturnFromSignIn`). If the page they
  return to still gets a 401, sign-in worked but the browser isn't keeping
  the cookie, so the page says that instead of redirecting into a loop.
  Never show that message to someone who simply isn't signed in.
- **A successful load clears the mark** (`clearReturnFromSignIn` /
  `clearCaretakerReturnFromSignIn`).
- **The header follows the page.** A signed-in page that gets a 401 calls
  `forgetSignedInRole`, and one that loads calls `rememberSignedInRole`, so
  the header never shows a role's links to someone who isn't signed in as it.
- **Cross-role:** if a Caretaker page's exchange fails, it checks whether the
  visitor is a signed-in Player (`redirectIfPlayerSignedIn`, via
  `probeSession`) and sends them to the Player dashboard instead.

---

## 3. Calling the API from page code

Every call goes through a helper in `auth.ts` or `caretaker-auth.ts`, which
returns an `ApiResult<T>` (`src/scripts/api-types.ts`):

```ts
interface ApiResult<T> {
  status: number; // the HTTP status
  body: T | null; // validated success data, or null
  error?: ApiError; // { error, message } when the API sent one
  raw?: string; // a body that wasn't JSON
}
```

- **Always `credentials: "include"`**, so the cookie is sent. The helpers do
  this; don't call `fetch` on `/v1` directly from page code.
- **Every success body is validated before use.** `readApiResult`
  (`src/scripts/session-exchange.ts`) runs the response through a validator
  from `src/scripts/api-validation.ts`. A 2xx response with the wrong shape
  throws ("Invalid response from the server"), so a changed API fails loudly
  instead of rendering `undefined`. A non-2xx response never becomes `body`.
- **Check `status` before `body`.** Handle 401 (signed out) separately from
  everything else. Treat anything else that isn't 200 as a failure, and say
  so. Never show an empty state for a failed load: "No sessions yet" when the
  request failed is a false statement about someone's progress.
- **Transport errors throw.** Wrap calls in `try`; a dropped connection is
  not a 500.

### Errors

Every error body has one shape (`errorResponse` in the Worker's `http.ts`):

```json
{ "error": "unauthorized", "message": "Missing Caretaker session cookie." }
```

| Status | `error`           | When                                                                                                                                 |
| ------ | ----------------- | ------------------------------------------------------------------------------------------------------------------------------------ |
| 400    | `invalid_request` | Bad input, and also "not found" and "conflict" for requests and connections (see section 7)                                          |
| 401    | `unauthorized`    | No cookie (or bearer token) at all                                                                                                   |
| 401    | `invalid_token`   | An expired or tampered cookie, or a Firebase token that fails verification                                                           |
| 401    | `missing_secret`  | **The API is misconfigured** (`SESSION_SECRET` isn't set). Looks like signed out to a page, so check for it when every sign-in fails |
| 404    | `not_found`       | Unknown route only. A missing record is a 400, not a 404                                                                             |
| 500    | `internal_error`  | Anything unexpected                                                                                                                  |

**Branch on `status`, not on `message`.** The messages are written for
developers ("Request is no longer pending.") and can change. Pages show their
own plain-language text instead (see the voice rules in
[README-StyleGuide.md](./README-StyleGuide.md)). Sign-in errors, which come
from Firebase, are mapped to plain words in `src/scripts/auth-errors.ts`.

---

## 4. Endpoints the site uses

All paths are under `/v1`. "Cookie" means the role's session cookie from
section 2. Timestamps are ISO 8601 strings. Field names are camelCase except
in session and event rows, which come straight from the database in
snake_case.

### Player

| Endpoint                                  | Auth               | Returns                                                                              | Called from                     |
| ----------------------------------------- | ------------------ | ------------------------------------------------------------------------------------ | ------------------------------- |
| `POST /auth/session`                      | Body `{ idToken }` | `{ playerId, expiresInSec }` + cookie                                                | `auth.ts` → account page        |
| `POST /auth/logout`                       | None               | `{ ok: true }`, clears the cookie                                                    | `auth.ts` → account page        |
| `GET /me/save`                            | Cookie             | `{ playerId, save, etag?, updatedAt? }`. `save` is `null` until the game first syncs | account page, `/play`           |
| `GET /me/summary`                         | Cookie             | `{ playerId, sessionCount, eventCount, openSessionCount, player, lastSession }`      | dashboard, header session check |
| `GET /me/sessions`                        | Cookie             | `{ sessions: SessionRow[] }`, newest first, **at most 50**                           | dashboard                       |
| `GET /me/events`                          | Cookie             | `{ events: EventRow[] }`, newest first, **at most 100**                              | dashboard                       |
| `GET /me/caretaker-requests`              | Cookie             | `{ requests: CaretakerRequest[] }`, pending only, newest first                       | account page                    |
| `POST /me/caretaker-requests/:id/approve` | Cookie             | `{ requestId, status: "approved" }`; connects the Caretaker                          | account page                    |
| `POST /me/caretaker-requests/:id/reject`  | Cookie             | `{ requestId, status: "rejected" }`                                                  | account page                    |

- `GET /me/caretaker-requests` includes each Caretaker's `avatar`, shown
  next to their name.
- The site's `MeSummary` type only declares the three counts. `player` and
  `lastSession` are returned but unused.
- The session and event lists have no paging. The dashboard says it's showing
  the most recent ones.
- Approve and reject return **400** if the request isn't pending anymore
  (answered elsewhere, or withdrawn by the Caretaker) or isn't this Player's.
  The account page explains that and reloads the list.

### Caretaker

| Endpoint                                     | Auth                     | Returns                                                                                               | Called from                                |
| -------------------------------------------- | ------------------------ | ----------------------------------------------------------------------------------------------------- | ------------------------------------------ |
| `POST /caretaker/auth/session`               | Body `{ idToken }`       | `{ caretakerId, expiresInSec }` + cookie                                                              | `caretaker-auth.ts` → every Caretaker page |
| `POST /caretaker/auth/logout`                | None                     | `{ ok: true }`, clears the cookie                                                                     | Caretaker account page                     |
| `GET /caretaker/players`                     | Cookie                   | `{ players: CaretakerPlayer[] }`, newest connection first                                             | dashboard, Your players                    |
| `POST /caretaker/player-requests`            | Cookie, body `{ email }` | **201** `{ requestId, status: "pending" }` when new; **200** with the existing one if already pending | Your players                               |
| `POST /caretaker/player-requests/:id/cancel` | Cookie                   | `{ requestId, status: "cancelled" }`                                                                  | Your players                               |
| `DELETE /caretaker/players/:playerId`        | Cookie                   | `{ ok: true }`. Removes the connection only, never the Player's account or progress                   | Your players                               |

- `GET /caretaker/players` includes each Player's `avatar`, shown next to
  their name.
- Sending a request returns **400** if no Player account uses that email, or
  if this Caretaker is already connected to that Player.
- Cancel returns **400** if the request isn't pending anymore; remove returns
  **400** if there's no such connection.
- **There's no endpoint listing a Caretaker's own sent requests.** Your
  players remembers the requests _this browser_ sent, in `localStorage`
  (`xogo-caretaker-pending-requests:<caretakerId>`), so requests sent from
  another device don't appear there.

### Avatars (both account types)

| Endpoint                                        | Auth                         | Returns                                                        | Called from                       |
| ----------------------------------------------- | ---------------------------- | -------------------------------------------------------------- | --------------------------------- |
| `GET /account`                                  | Firebase ID token (`Bearer`) | `{ accountId, role, email, displayName, avatar }`              | `avatars.ts` → both account pages |
| `PUT /me/avatar`, `PUT /caretaker/avatar`       | Cookie                       | Body JSON `{ preset: 1-5 }`, or the photo itself; `{ avatar }` | `avatar-picker.ts`                |
| `DELETE /me/avatar`, `DELETE /caretaker/avatar` | Cookie                       | `{ avatar: null }`                                             | `avatar-picker.ts`                |
| `GET /avatars/:photoId`                         | Cookie                       | The photo, to people allowed to see it; otherwise **404**      | any `<img>` showing a photo       |

- **The five built-in pictures are the site's own files**,
  `public/avatars/preset-1.svg` to `preset-5.svg` (the "arcade badges": a
  controller, music notes, a flower, a rocket, a star), listed with their
  spoken names in `src/config/avatars.ts`. The API stores only the number,
  and the companion app and headset ship the same five pictures under the
  same numbers, so never renumber or reuse one. `public/avatars/none.svg`
  stands in for an account with no avatar.
- **A photo is shrunk in the browser before upload**
  (`src/scripts/avatar-image.ts`): cropped to a centred square, scaled to
  256×256, and encoded once at quality 0.5 as WebP (JPEG where the browser
  can't encode WebP): a few KB, far under the API's 128 KB limit. The
  canvas drops the photo's metadata, including GPS location, and the API
  strips it again on arrival. The API never resizes; it refuses anything
  that isn't a small square still image, and its error message is shown as
  it comes.
- A photo's `url` is on this origin, so a plain `<img src>` sends the
  session cookie through the `/v1` proxy. `avatarImage()` in `avatars.ts`
  builds one (decorative, `alt=""`, because the name beside it says who it
  is) and falls back to the placeholder if the photo can't load, for
  example after a link was removed.
- Ten changes a minute per account; more is **429**.

### Deleting an account (both account types)

| Endpoint                          | Auth                                               | Returns                                                                                                                             | Called from                 |
| --------------------------------- | -------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------- | --------------------------- |
| `DELETE /account`                 | Firebase ID token from a sign-in in the last 5 min | Body `{ confirm: "delete my account" }`; **200** `{ status: "deleted", receipt }`, or **202** `deleting` if a step is being retried | `delete-account-section.ts` |
| `GET /account-deletions/:receipt` | None                                               | `{ status: "deleting" \| "deleted" }`                                                                                               | `/delete-account`           |

- "Delete your account" is at the bottom of both account pages
  (`DeleteAccountSection.astro`). It asks in place (Delete / Keep), and asks
  for the password again only when the sign-in is more than 4 minutes old
  (`needsPasswordAgain` in `account-deletion.ts`), then gets a fresh token.
  A **401** `recent_sign_in_required` brings the password field back.
- The API deletes everything in that request, so the usual answer is
  **200** `deleted`: the page clears what the browser kept for the account,
  signs out, and goes to `/delete-account?status=deleted`, which says
  "Your account was deleted." straight away. If a step failed (**202**
  `deleting`), it keeps the receipt in `localStorage` and goes to
  `?status=started`, which checks the receipt every 5 seconds until it
  says deleted. No email is sent.
- `/delete-account` is public (the address the app stores ask for): it
  says what is deleted and sends people to `/account?next=delete-account`
  or `/caretaker-account?next=delete-account`, which scroll to the
  section after sign-in.
- Any call answering **410** `account_deleted` means the account is gone
  or going.

### Shapes

The site's copies of every shape are in `src/scripts/api-types.ts`, each
naming the Worker handler it mirrors. The ones you'll meet most:

```ts
interface CaretakerRequest {
  // GET /me/caretaker-requests
  requestId: string;
  status: "pending";
  createdAt: string;
  caretaker: {
    caretakerId: string;
    email: string | null;
    displayName: string | null;
    avatar: Avatar;
  };
}

interface CaretakerPlayer {
  // GET /caretaker/players
  playerId: string;
  email: string | null;
  displayName: string | null;
  avatar: Avatar;
  linkedAt: string;
  playerCreatedAt: string | null;
  lastSeenAt: string | null;
  lastPlatform: string | null;
  lastGame: string | null; // a game id; gameLabel() turns it into a name
}

type Avatar =
  | { kind: "preset"; preset: number } // 1-5, public/avatars/preset-N.svg
  | { kind: "photo"; url: string } // "/v1/avatars/<photoId>"
  | null; // no avatar: show public/avatars/none.svg
```

A person's `displayName` and `email` can both be `null`. `displayName` is
never guessed from the email: it stays `null` until the person sets a name,
which is optional. Always have a fallback ("this player", "A Caretaker").

Game ids (`monster_mash`, `music_cafe`, ...) match `src/data/games.ts`. Use
`gameLabel()` to display one. It shows an unknown id as-is instead of hiding
it.

---

## 5. Adding or changing an endpoint

The Worker and the site are separate packages, so the site keeps its own
copy of each shape. A change on one side needs its counterpart on the other,
in the same pull request where possible:

1. **Worker:** the handler in `Server/cloudflare/worker/src/`, the route in
   `index.ts`, and the Worker's own tests.
2. **Type:** add or update the interface in `src/scripts/api-types.ts`, with a
   comment naming the handler.
3. **Validator:** a matching `is…` function in `src/scripts/api-validation.ts`
   that checks every field the page reads, including `null`s. Add a valid and
   an invalid case to `test/api-validation.test.ts`.
4. **Helper:** a function in `auth.ts` or `caretaker-auth.ts`, depending on
   which cookie the endpoint needs, returning `ApiResult<T>` through
   `request()`.
5. **Fixtures:** realistic responses in `test/fixtures/api.ts`, with
   `@example.com` emails only, each listed in `test/fixtures.test.ts` so it's
   checked against the validator.
6. **Browser tests:** the page's populated, empty and failed states in
   `test/a11y/` (or `APP_STATES` in `test/a11y/routes.ts` for a signed-in
   page), and add the new route to every existing test that loads that page.
   An unplanned `/v1` call fails the test (section 6).
7. **This document:** the endpoint tables in section 4.

---

## 6. Testing without the API

Nothing in the test suites reaches the real API or Firebase.

- **Unit tests** (`npm test`) mock the helper modules. `test/page-failures.test.ts`
  drives the page scripts through failures (a 500, a thrown fetch) and checks
  that they never claim empty data.
- **The browser suite** (`npm run test:app`) blocks every request that isn't
  for the local build. `offline(page, fixtures)` in `test/a11y/harness.ts`
  answers `/v1` from a map of `"METHOD /v1/path"` to a response. A request
  with no fixture gets a 501 and is recorded, and tests assert that list is
  empty, so a page that starts calling a new endpoint fails until the test
  says what it returns.
- **Firebase** sign-in is answered by `fakeFirebase()`, and `signIn()` goes
  through the real form, so the page scripts run their real sign-in path.

What they can't prove: that the real API returns what the fixtures claim.
The validators turn a mismatch into a visible error rather than a broken
page. The post-deploy smoke test ([README-Hosting.md](./README-Hosting.md))
proves `/v1` is routed and answering, and a staging sign-in with a test
account proves the rest.

---

## 7. Known gaps

API behavior worth knowing before building on it:

- **400 stands in for 404 and 409.** "No such request", "already answered",
  "already connected" and "no Player with that email" are all 400
  `invalid_request`. Pages can't tell them apart except by message, which
  they shouldn't rely on.
- **Sending a request tells the Caretaker whether an email has a Player
  account.** The 400 for an unknown email differs from the 201 for a known
  one. Fine while Caretakers are trusted, but worth changing before open
  sign-up.
- **Players can't remove a Caretaker.** Only the Caretaker can end a
  connection (`DELETE /caretaker/players/:playerId`).
- **No list of a Caretaker's sent requests** (section 4), so the pending list
  on Your players is per browser.
- **Session cookies aren't renewed.** A page left open for over an hour gets
  401s until it's reloaded (section 2).
- **A misconfigured API looks like a signed-out visitor.** A missing
  `SESSION_SECRET` is a 401 (`missing_secret`), not a 500.
- **Sessions and events aren't paged**: the newest 50 and 100 only.
- **A Caretaker can't set a linked Player's avatar from the website yet.**
  The API has it (`PUT|DELETE /caretaker/players/:playerId/avatar`, in
  `Server/cloudflare/worker/README.md`); only the companion app is meant to use it
  so far.
