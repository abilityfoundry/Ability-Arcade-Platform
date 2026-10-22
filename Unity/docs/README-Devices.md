# Devices — signing in on the website, the headset and the companion app

Ability Arcade runs on three kinds of client, and each signs in differently.
They all reach the same account in the API (`Server/cloudflare/worker/`), which
decides what each may do.

| Client                               | Who uses it                              | How it proves who it is                                               | Where it can go                                  |
| ------------------------------------ | ---------------------------------------- | --------------------------------------------------------------------- | ------------------------------------------------ |
| **Website** (`abilityarcade.com`)    | Players and Caretakers                   | Firebase sign-in, exchanged once for an `HttpOnly` session cookie     | Everything for that account's role               |
| **Companion app** (iPhone, Android)  | Caretakers                               | A Firebase ID token on every request (`Authorization: Bearer`)        | The Caretaker routes                             |
| **Headset** (VR, and desktop builds) | Players, or a Caretaker's shared headset | Its own **device credential**, from pairing by code; never a password | Gameplay only: saves, sync, the Player's history |

The rules behind all three are in the root [`README.md`](../../README.md)
("Accounts, roles and identity"). In short: every person has one account with
one role, Player or Caretaker; Firebase proves who someone is, and the API
decides what they are and may do.

---

## 1. Pairing a headset

Nobody types a password on a headset. It shows a short code, and a signed-in
person enters it on the website. This is the device authorization grant
(RFC 8628), the pattern TVs and consoles use.

```
Headset                                   Website (a signed-in person)
────────                                  ────────────────────────────
asks the API for a code
shows  BCDF-GHJK
       abilityarcade.com/link
       and a QR code of the same, with the code filled in
                                          opens /link, signs in if needed,
                                          checks the code and the headset's
                                          name, and approves
polls until approved
receives its device credential, once
lists who it may play as, picks a Player
plays, with a one-hour access token for that Player
```

**Who approves decides what the headset is:**

- **A Player** approves → the headset plays only as that Player. Their own
  headset at home.
- **A Caretaker** approves → the headset plays as any Player that Caretaker
  is linked to, now or later. A shared headset at a clinic or school: the
  Caretaker picks the Player on the headset. When a link is removed, the
  headset loses that Player at once.

The approval page shows the code, the headset's name and exactly what
approving grants, so a person can check it's the headset in front of them.

**Removing a headset:** the **Headsets** section on the account page (`/account`
for Players, `/caretaker-account` for Caretakers) shows each headset and when it
was last used, with
**Remove**. Removing it ends its access immediately. A headset can also sign
itself out. A Caretaker can't see or remove a linked Player's own headsets.

---

## 2. The headset's three secrets

| Secret                             | Lifetime                         | What it's for                                                   |
| ---------------------------------- | -------------------------------- | --------------------------------------------------------------- |
| **Device code**                    | 10 minutes, one use              | Held by the headset while it waits for approval                 |
| **Device credential** (`aad_dc_…`) | Until removed, or 90 days unused | The headset's own sign-in. Rotated by the headset every 30 days |
| **Access token** (`aad_at_…`)      | 1 hour                           | One Player's gameplay requests. Renewed with the credential     |

- The **code on screen** (`XXXX-XXXX`) only identifies the request on the
  approval page. It can't be used to get anything, so it's safe to show and
  to put in the QR code. The device code never leaves the headset.
- The API stores only hashes of the device code and the credential.
- Access tokens are signed with their own secret (`DEVICE_TOKEN_SECRET`), so
  a headset token can never pass as a website cookie or the reverse.
- On the headset, the credential is encrypted with an Android Keystore key
  and kept in app-private storage, excluded from backup.

---

## 3. What a headset may and may not do

**May:** load and save progress (`/v1/save`, `/v1/me/save`), sync sessions
and events (`/v1/sync`), read the Player's own summary and history
(`/v1/me/summary`, `/v1/me/sessions`, `/v1/me/events`), and raise, list and
complete the Player's tasks (`/v1/me/tasks`): asking for help ("I'm
thirsty") is what the headset's communication panel is for. It may not delete
a task.

**May not:** anything a person should decide. A headset's token is refused on
account sign-up and details, Caretaker link requests and approvals, pairing
or removing headsets, and every Caretaker route. A shared headset in a
Caretaker's hands can never approve new access on a Player's behalf.

**Every upload names its Player.** Each save, session and event a headset
sends, and the sync request itself, must carry the `playerId` of the Player
its token is for. Data queued for one Player can never be accepted under
another's token, even when the headset switches Players mid-queue.

---

## 4. When something goes wrong on the headset

| The API says                                          | The headset                                     |
| ----------------------------------------------------- | ----------------------------------------------- |
| `401 token_expired` or `invalid_token`                | Gets a new access token with its credential     |
| `403 device_not_allowed`, `reason: "player_unlinked"` | Keeps its credential; refreshes the Player list |
| Network failure or `5xx`                              | Keeps its credential and queued data; retries   |
| `401 device_revoked`                                  | Clears its credential; shows the pairing screen |
| `400 access_denied` or `expired_token` while pairing  | Offers "Get a new code"; a person presses it    |
| `429 rate_limited`                                    | Waits the `Retry-After` seconds                 |

A lost response never locks a headset out: the credential is issued once, and
if that response is lost the headset starts pairing again; a rotated
credential doesn't replace the old one until the headset first uses it.

---

## 5. The companion app

The Caretaker companion app signs in with Firebase (email and password, and
later Google and Apple) against the same Firebase project as the website,
then calls the API with the Firebase ID token:

1. **Sign-up:** `POST /v1/accounts` with `{ "role": "caretaker" }`, once the
   email is verified.
2. **Every request:** `Authorization: Bearer <Firebase ID token>`. The token
   lasts an hour; the Firebase SDK renews it.
3. **After sign-in:** `GET /v1/account` says whether sign-up is finished
   (`403 account_required` if not).

4. **Push notifications:** after sign-in, and whenever FCM gives it a new
   token (and about daily while signed in), the app sends `PUT
/v1/caretaker/push-registration` with its install ID, token, platform and
   a sequence number that only goes up. On sign-out it sends `DELETE`
   first. A notification says only who sent a request; tapping it opens the
   request through the API.

The app never uses cookies, and it never holds a device credential: the app
is a person, not a headset. Its connection to a headset on the same network
(casting, controls) is separate from all of this and doesn't touch the API.

---

## 6. Limits on guessing and flooding

- Asking for codes, and polling with an unknown code, are limited per IP
  address per minute, sized so a clinic with several headsets on one network
  isn't affected.
- Entering codes on the website is limited per account, with an exact limit on
  wrong codes: after 10 wrong codes in 10 minutes, code entry pauses. A wrong
  code matches no request, so the limit is on the person entering codes.
- A headset polling faster than asked is told to slow down (`slow_down`), and
  the longer interval sticks.

The per-minute limits use Cloudflare's rate limiting, which counts per
location and is approximate by design; the wrong-code limit is exact.

---

## 7. Where it lives

| Part                                                                                                                         | Location                                                                                              |
| ---------------------------------------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------- |
| Pairing, credentials, tokens, who a headset may act as                                                                       | `Server/cloudflare/worker/src/devices.ts`                                                                    |
| The pairing and headset routes                                                                                               | `Server/cloudflare/worker/src/deviceHandlers.ts`                                                             |
| Which routes accept a headset token                                                                                          | `authenticateRequest(…, { allowDevice: true })` in `Server/cloudflare/worker/src/auth.ts`                    |
| Tables                                                                                                                       | `Server/cloudflare/worker/migrations/0007_devices.sql`                                                       |
| Tests (real SQLite)                                                                                                          | `Server/cloudflare/worker/test/devices.test.ts`                                                              |
| Every route, request and response                                                                                            | [`Server/cloudflare/worker/README.md`](../../Server/cloudflare/worker/README.md), "Headsets"                           |
| The website's pairing pages (the API calls: `Website/src/scripts/device-links.ts`; the steps: `LinkFlow.astro`, `link-page.ts`) | `Website/src/pages/link.astro`, `player-link.astro`, `caretaker-link.astro`                              |
| The website's Headsets section                                                                                               | `Website/src/components/HeadsetsSection.astro` and `Website/src/scripts/headsets.ts`, on both account pages |

The headset's side (pairing screen, Player picker, token renewal, secure
storage, switching Players) is built in Unity on top of
`Assets/_Shared/Cloud/IAuthTokenSource.cs`, so the sync code doesn't change.
