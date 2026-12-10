# Ability Arcade API Worker (`ability-foundry-api`)

Cloudflare Worker API for PlayerSave (R2) and Sessions / GameplayEvents (D1).
Unity and the Website never talk to R2 or D1 directly.

Free-plan MVP: Workers + D1 + R2. No paid Cloudflare features are required.

## Local development

```bash
cd Server/cloudflare/worker
npm install
cp dev.vars.example .dev.vars
npx wrangler dev
```

Local D1/R2 are created automatically. Local URL: `http://127.0.0.1:8787`.

This Worker has no public `workers.dev` address. Its only public entrance is
`https://abilityarcade.com/v1/*`, which the site forwards through a service
binding. Unity's `CloudSyncSettings.DefaultBaseUrl` should be
`https://abilityarcade.com`.

To point the Editor at local `wrangler dev`, put that URL in
`cloudsync.url.txt` under `Application.persistentDataPath`.

## Cloudflare resources

The API's storage lives on the Ability Foundry Cloudflare account, which owns
`abilityarcade.com` (account ID `d192ba52b6d7109f577ace6a546ddac8`).

| Resource          | Name                           | ID / binding                                                                                                                                                                                                           | Dashboard                                                                                                                      |
| ----------------- | ------------------------------ | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------ |
| D1 database       | `ability-foundry`              | `c8f36cf1-e58f-405f-b242-f0b051ea58c0`, `DB`                                                                                                                                                                           | [Open](https://dash.cloudflare.com/d192ba52b6d7109f577ace6a546ddac8/workers/d1/databases/c8f36cf1-e58f-405f-b242-f0b051ea58c0) |
| R2 bucket (saves) | `ability-foundry-player-saves` | `SAVES`. Private: no public or `r2.dev` access                                                                                                                                                                         | [Open](https://dash.cloudflare.com/d192ba52b6d7109f577ace6a546ddac8/r2/default/buckets/ability-foundry-player-saves)           |
| R2 bucket (game)  | `ability-foundry-webgl-assets` | Not bound to the API. Holds the WebGL build's large files (`Build/*.unityweb`). Public, read-only, at `https://assets.abilityarcade.com`; CORS rules in [`../r2/webgl-assets-cors.json`](../r2/webgl-assets-cors.json) | [Open](https://dash.cloudflare.com/d192ba52b6d7109f577ace6a546ddac8/r2/default/buckets/ability-foundry-webgl-assets)           |

| R2 bucket (avatars) | `ability-foundry-avatars` | `AVATARS`. Private: no public or `r2.dev` access. Uploaded avatar photos at `avatars/{accountId}/{photoId}` | [Open](https://dash.cloudflare.com/d192ba52b6d7109f577ace6a546ddac8/r2/default/buckets/ability-foundry-avatars) |

Player saves hold personal progress, and avatar photos are often pictures of
people. Never give either bucket a public domain or turn on its `r2.dev`
address.

## Secrets

Set on the Worker with `npx wrangler secret put <NAME>` (from
`Server/cloudflare/worker`). `npx wrangler secret list` shows the names only;
Cloudflare never shows a value again, so keep every value in the
organization's password manager. Local development reads placeholder values
from `.dev.vars` (copied from `dev.vars.example`).

| Secret                                 | What it does                                                                                                                               | Where the value comes from                                                                              | If it's replaced                                                                                |
| -------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------ | ------------------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------- |
| `SESSION_SECRET`                       | Signs the session cookies of signed-in Players and Caretakers                                                                              | A random value: `openssl rand -base64 48`                                                               | Everyone is signed out once and signs in again                                                  |
| `DEVICE_TOKEN_SECRET`                  | Signs headset access tokens (`deviceCredential`). Never the same value as `SESSION_SECRET`                                                 | A random value: `openssl rand -base64 48`                                                               | Every paired headset stops working and is paired again with a device code                       |
| `FIREBASE_SERVICE_ACCOUNT_EMAIL`       | The Firebase service account the API uses to send push notifications (FCM) and act on Firebase Auth users, for example on account deletion | `client_email` in the service account's JSON key (Firebase console, Project settings, Service accounts) | Change together with the private key                                                            |
| `FIREBASE_SERVICE_ACCOUNT_PRIVATE_KEY` | The private key for that service account                                                                                                   | `private_key` in the same JSON key file. Firebase shows a key only once, when it's generated            | Generate a new key, set both secrets, deploy, check a push, then delete the old key in Firebase |

Plain settings that aren't secret (`FIREBASE_PROJECT_ID`, `ALLOWED_ORIGINS`
and the like) are in `wrangler.toml` under `[vars]`.

## First-time Cloudflare account setup (manual)

These steps require your Cloudflare login. They are not run by the agent.

1. Create a free Cloudflare account if you do not have one.
2. From `Server/cloudflare/worker`: `npx wrangler login`
3. `npx wrangler d1 create ability-foundry`
4. Put the printed `database_id` into `wrangler.toml` (`[[d1_databases]].database_id`).
5. `CLOUDFLARE_ACCOUNT_ID=<account id> npx wrangler d1 migrations apply ability-foundry --remote`
   (the `d1 migrations` commands don't read `account_id` from `wrangler.toml`; without the
   variable they ask which account when the login can see more than one)
6. `npx wrangler r2 bucket create ability-foundry-player-saves` and
   `npx wrangler r2 bucket create ability-foundry-avatars` (both stay private)
7. `openssl rand -base64 48`, save the value in the password manager as `SESSION_SECRET`, then
   `npx wrangler secret put SESSION_SECRET` and paste it (signs session cookies).
8. Firebase console → Project settings → Service accounts → **Generate new private key**, save
   the JSON file in the password manager, then put its `client_email` into
   `FIREBASE_SERVICE_ACCOUNT_EMAIL` and its `private_key` into
   `FIREBASE_SERVICE_ACCOUNT_PRIVATE_KEY` with `npx wrangler secret put`.
9. `openssl rand -base64 48` again, save it as `DEVICE_TOKEN_SECRET`, then
   `npx wrangler secret put DEVICE_TOKEN_SECRET` and paste it (signs headset access tokens; never
   the same value as `SESSION_SECRET`).
10. `npx wrangler deploy`

The Firebase project is `ability-foundry` (`FIREBASE_PROJECT_ID`); see
[`../../firebase/README.md`](../../firebase/README.md).

VR Unity authenticates with `Authorization: Bearer <Firebase ID token>`.
`POST /v1/auth/session` is only for a future Website HttpOnly cookie.

## API

Every route is under `/v1`. Players and Caretakers authenticate with a
Firebase ID token (`Authorization: Bearer …`) or a session cookie from the
website. See [`../../../Website/documentation/README-API.md`](../../../Website/documentation/README-API.md)
for the flows the website uses.

**Accounts**

| Route                                                    | Auth                           | Does                                                                                                                                                                                                         |
| -------------------------------------------------------- | ------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `POST /v1/accounts`                                      | Firebase token, verified email | Sign-up. Body `{ "role": "player" \| "caretaker" }` and nothing else. `201` created, `200` already registered with that role (safe to retry), `409 role_conflict` for the other role, `403 email_unverified` |
| `GET /v1/account`                                        | Firebase token                 | `{ accountId, role, email, displayName, avatar }`, or `403 account_required` if sign-up isn't finished                                                                                                       |
| `POST /v1/auth/session`                                  | Firebase token in the body     | Player session cookie `xogo_session`                                                                                                                                                                         |
| `POST /v1/caretaker/auth/session`                        | Firebase token in the body     | Caretaker session cookie `xogo_caretaker_session`                                                                                                                                                            |
| `POST /v1/auth/logout`, `POST /v1/caretaker/auth/logout` | none                           | Clear the cookie                                                                                                                                                                                             |

**Player**

| Route                                                            | Does                                              |
| ---------------------------------------------------------------- | ------------------------------------------------- |
| `GET\|PUT /v1/save`, `GET /v1/me/save`                           | The Player's save (R2)                            |
| `POST /v1/sync`                                                  | Save, sessions and gameplay events in one request |
| `GET /v1/me/sessions`, `GET /v1/me/events`, `GET /v1/me/summary` | The Player's history and progress                 |
| `GET /v1/me/progress?days=`                                      | Sessions and finished levels of the last `days` (default 90, at most 365), oldest first, for the progress charts. Not from a headset |
| `GET /v1/me/caretaker-requests`                                  | Pending link requests from Caretakers             |
| `POST /v1/me/caretaker-requests/{id}/approve`, `…/reject`        | Answer a request                                  |

**Caretaker** (Firebase token or the Caretaker session cookie; a token takes precedence)

| Route                                            | Does                                                                       |
| ------------------------------------------------ | -------------------------------------------------------------------------- |
| `POST /v1/caretaker/player-requests`             | Ask to link with a Player, by email. The Player must have a verified email |
| `POST /v1/caretaker/player-requests/{id}/cancel` | Cancel a pending request                                                   |
| `GET /v1/caretaker/players`                      | Linked Players                                                             |
| `DELETE /v1/caretaker/players/{playerId}`        | Remove a link                                                              |
| `GET /v1/caretaker/players/{playerId}/progress?days=` | A linked Player's progress, the same as `/v1/me/progress`; `404` when not linked |

**Headsets** (sign-in by device code; how pairing works, for every client: [`../../../Unity/docs/README-Devices.md`](../../../Unity/docs/README-Devices.md))

| Route                                                                              | Auth                    | Does                                                                                                                                                                                                                                  |
| ---------------------------------------------------------------------------------- | ----------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `POST /v1/device/authorizations`                                                   | none                    | `{ deviceName }` → `201 { deviceCode, userCode, verificationUri, verificationUriComplete, expiresIn: 600, interval: 5 }`. Show `userCode` (`XXXX-XXXX`), the URL and a QR code of `verificationUriComplete`; keep `deviceCode` secret |
| `POST /v1/device/token`                                                            | device code in the body | Poll every `interval` seconds. `400 authorization_pending`, `slow_down` (with a longer `interval`), `access_denied`, `expired_token` or `invalid_grant`; once approved, `200 { deviceId, deviceCredential, owner }`, exactly once     |
| `GET\|POST /v1/me/device-authorizations/{userCode}` (`…/approve`, `…/deny`)        | Player                  | Preview, then approve or deny a waiting headset                                                                                                                                                                                       |
| `GET\|POST /v1/caretaker/device-authorizations/{userCode}` (`…/approve`, `…/deny`) | Caretaker               | The same, for a Caretaker's headset                                                                                                                                                                                                   |
| `GET /v1/device/players`                                                           | device credential       | Who the headset may play as                                                                                                                                                                                                           |
| `POST /v1/device/session`                                                          | device credential       | `{ playerId }` → a one-hour access token (`aad_at_…`) for that Player                                                                                                                                                                 |
| `POST /v1/device/credential/rotate`                                                | device credential       | `{ rotationId }` → a new credential; the old one works until the new one is first used                                                                                                                                                |
| `POST /v1/device/revoke`                                                           | device credential       | The headset signs itself out                                                                                                                                                                                                          |
| `GET /v1/me/devices`, `DELETE /v1/me/devices/{id}`                                 | Player                  | Their headsets; remove one                                                                                                                                                                                                            |
| `GET /v1/caretaker/devices`, `DELETE /v1/caretaker/devices/{id}`                   | Caretaker               | The same                                                                                                                                                                                                                              |

A headset's access token works only on the gameplay routes (`/v1/save`,
`/v1/me/save`, `/v1/sync`, `/v1/me/summary`, `/v1/me/sessions`,
`/v1/me/events`), and every save, session and event it sends must carry its
Player's `playerId`. A Player's headset plays only as that Player; a
Caretaker's headset plays as any Player the Caretaker is linked to at the
moment of each request, so removing a link ends that access at once.

**Tasks** (requests from a Player, mostly raised on the headset, and tasks a
Caretaker sets for a Player; rules in `src/tasks.ts`)

| Route                                                                   | Who             | Does                                                                                                                       |
| ----------------------------------------------------------------------- | --------------- | -------------------------------------------------------------------------------------------------------------------------- |
| `GET /v1/me/tasks?status=open\|done&limit=&cursor=`                     | Player, headset | Their tasks, newest first; `{ tasks, nextCursor }`                                                                         |
| `POST /v1/me/tasks`                                                     | Player, headset | `{ taskId, category, text, details? }` (a headset also sends `playerId`). `201`, or `200` for a retry of the same `taskId` |
| `POST /v1/me/tasks/{taskId}/done`, `…/reopen`                           | Player, headset | `{ revision }` (a headset also sends `playerId`)                                                                           |
| `DELETE /v1/me/tasks/{taskId}`                                          | Player          | `{ revision }`. Any task of theirs, including one a Caretaker set. Never from a headset                                    |
| `GET /v1/caretaker/tasks?status=open\|done`                             | Caretaker       | Tasks across every linked Player, with `playerDisplayName`                                                                 |
| `GET\|POST /v1/caretaker/players/{playerId}/tasks`                      | Caretaker       | List, or create for a linked Player                                                                                        |
| `POST /v1/caretaker/players/{playerId}/tasks/{taskId}/done`, `…/reopen` | Caretaker       | `{ revision }`                                                                                                             |
| `DELETE /v1/caretaker/players/{playerId}/tasks/{taskId}`                | Caretaker       | `{ revision }`. Only tasks this Caretaker set                                                                              |

- `taskId` is a UUID the client chooses, so a retry never makes a second task.
  A `taskId` used for something else is `409 task_id_taken`; one that was
  deleted is `410 gone` (remembered for 30 days).
- Done, reopen and delete must send the `revision` they saw; a newer change
  makes it `409 stale`, with the current task. Marking done something already
  done keeps who did it first.
- `category`: `food_and_drink`, `personal_care` or `other`. `text` 1-200
  characters, `details` up to 500.
- A Caretaker's access is the live link; an unlinked Player's tasks answer
  `404`. Done tasks expire 30 days after they were done; open tasks never do.
- Task responses are `Cache-Control: private, no-store`, and task text is never
  logged.

**Avatars** (rules in `src/avatars.ts` and `src/avatarImage.ts`)

Every account has an avatar: one of five built-in pictures, its own photo,
or none. Responses that show a person (`GET /v1/account`, the Caretaker's
Players list, a Player's Caretaker requests, the headset's Players list)
include it as `avatar`:

```json
null
{ "kind": "preset", "preset": 3 }
{ "kind": "photo", "url": "/v1/avatars/6f1c…" }
```

With `null`, show a neutral placeholder. The built-in pictures ship with
each app; the API stores only their number. A photo's `url` is relative to
`https://abilityarcade.com` and needs the same sign-in as any other request.

| Route                                                 | Who                      | Does                                                    |
| ----------------------------------------------------- | ------------------------ | ------------------------------------------------------- |
| `PUT /v1/me/avatar`, `DELETE /v1/me/avatar`           | Player (not a headset)   | Set or remove their own avatar                          |
| `PUT\|DELETE /v1/caretaker/avatar`                    | Caretaker                | The same, for the Caretaker                             |
| `PUT\|DELETE /v1/caretaker/players/{playerId}/avatar` | Caretaker, linked        | Set or remove a linked Player's avatar for them         |
| `GET /v1/avatars/{photoId}`                           | anyone allowed to see it | The photo. Not found and not allowed are the same `404` |

A `PUT` body is either JSON `{ "preset": 1-5 }` to choose a built-in picture,
or the photo itself with `Content-Type: image/webp`, `image/jpeg` or
`image/png`. The response is `{ avatar }`. Choosing anything else deletes the
previous photo.

**Each app shrinks the photo before uploading it.** The API never resizes
images (that would need a paid image service); it only checks them:

- Crop to a centred square, scale to **256×256**, and encode as WebP at
  quality 0.5, or JPEG at 0.5 where WebP encoding isn't available: one
  encode, no retries at other qualities. That is a few KB. Apply the photo's EXIF orientation before encoding, so
  it isn't sideways once the metadata is gone.
- The API accepts only a square still image, 64-512 pixels a side, at most
  128 KB, whose bytes match its `Content-Type`. Otherwise `413
image_too_large`, `415 unsupported_image_type` or `400 invalid_image`,
  and the current avatar is kept.
- The API removes metadata that can identify a person or place from every
  upload: EXIF (including GPS location), XMP, IPTC, text comments and
  timestamps. Colour profiles are kept.
- Ten avatar changes per account per minute (`AVATAR_WRITE_LIMITER`).

Who may see a photo: its owner; a Caretaker and a Player who are linked see
each other's; and a Player sees the photo of a Caretaker who is asking to
link with them. A Caretaker never sees a Player's photo before the Player
approves, or after the link is removed. A headset sees what the account that
linked it sees; an access token sees what its Player sees. Photos are served
`Cache-Control: private, max-age=86400` (a new photo always gets a new URL;
a day, so a deleted photo doesn't linger in other people's caches for
long), `nosniff`, and a CSP that allows nothing to run. Photos are stored
under their account (`avatars/{accountId}/`); a change deletes the photo it
replaced and sweeps any older stray one.

**Account deletion** (rules in `src/deletion.ts`)

| Route                                 | Who                                                 | Does                                                                                         |
| ------------------------------------- | --------------------------------------------------- | -------------------------------------------------------------------------------------------- |
| `DELETE /v1/account`                  | Firebase token from a sign-in at most 5 minutes old | Body `{ "confirm": "delete my account" }`. `202 { status: "deleting", receipt }`             |
| `GET /v1/account-deletions/{receipt}` | none                                                | `{ status: "deleting" \| "deleted" }`, so a signed-out page can show progress; `404` unknown |

- **Fresh sign-in:** the token's `auth_time` must be present, at most 5
  minutes old and not in the future; otherwise `401
recent_sign_in_required`. Clients re-authenticate (password again), then
  get a new ID token. A cookie or a headset can't delete (`401`, `403`).
  The `confirm` value is sent by the Delete button, never typed.
- **Access ends at once**, in one batch: the account is marked deleted,
  its headsets revoked, its links, link requests, push registrations and
  pending jobs removed, and a Caretaker's tasks deleted (Players' own
  requests stay). Every cookie, Firebase token, headset credential and
  access token of the account is refused from then on (`410
account_deleted` for a Firebase token). A Caretaker's headset loses a
  deleted Player and keeps its others.
- **Then everything is removed straight away, in the same request:** the
  Firebase user (by UID; already gone counts as done), everything under
  the account's R2 prefixes (`players/{id}/`, `avatars/{id}/`), then every
  database row. The answer is `200 { status: "deleted", receipt }`. If a
  step fails it's `202 { status: "deleting", receipt }`, and the
  every-minute cron retries it with backoff (up to an hour apart) until it
  finishes, never giving up. The steps are independent, so a Firebase
  problem doesn't hold back the rest.
- **Behind the scenes,** about a minute after a deletion completes, the cron
  sweeps its R2 prefixes once more, for an upload that was still in
  progress and failed to remove itself. It never changes the answer.
- **Signing up again:** the deleted Firebase sign-in is refused (`410`)
  until its user is deleted and for 2 hours after (its ID tokens last an
  hour). The same email under a new sign-in is a new account.
- A sign-in whose sign-up never finished has only a Firebase user: it is
  deleted at once, `200 { status: "deleted" }`.
- Kept afterwards: `account_deletions` (account ID, step times, error
  codes; no personal data) and receipt hashes, for 30 days. D1 Time Travel
  keeps point-in-time copies (7 days on Workers Free, 30 on Paid); after a
  restore, run every deletion in `account_deletions` again before opening
  access.

**Stuck deletions.** A deletion unfinished after a day is logged every
cron run as `account_deletion_stuck` and emailed to info@abilityfoundry.org
(once a day, account ID and error code only). To see them:

```sh
npx wrangler d1 execute ability-foundry --remote --command \
  "SELECT account_id, requested_at, firebase_done_at, storage_done_at, data_done_at, attempts, last_error FROM account_deletions WHERE completed_at IS NULL"
```

| `last_error`                             | Means                                                                                           | Fix                                                                                               |
| ---------------------------------------- | ----------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------- |
| `FIREBASE_DELETE_401`, `_403`            | The service account can't delete users                                                          | Give it the Firebase Authentication Admin role (or check the key in `FIREBASE_SERVICE_ACCOUNT_*`) |
| `FIREBASE_DELETE_5xx`, `FIREBASE_FAILED` | Google was unavailable                                                                          | Nothing: it retries                                                                               |
| `STORAGE_FAILED`                         | R2 was unavailable                                                                              | Nothing: it retries                                                                               |
| `DATA_FAILED`                            | The database batch failed, e.g. a new table refers to the account and isn't in `dataStatements` | Add the table to `dataStatements` in `src/deletion.ts` and deploy                                 |

Nothing needs to be run by hand: once the cause is fixed, the next retry
finishes it.

**Push notifications and email** (rules in `src/delivery.ts`)

| Route                                                     | Who                           | Does                                                                                                                                                                                                 |
| --------------------------------------------------------- | ----------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `PUT /v1/caretaker/push-registration`                     | Caretaker (the companion app) | `{ installationId, fcmToken, platform, sequence }`: register or refresh this install. `sequence` only goes up (for example milliseconds since 1970); an older one changes nothing (`applied: false`) |
| `DELETE /v1/caretaker/push-registration/{installationId}` | Caretaker                     | On sign-out; only removes the caller's own registration                                                                                                                                              |

- When a **Player** creates a task, their linked Caretakers' phones get a
  notification: "{Player} sent a request", "Open Ability Arcade to see it."
  The request itself never appears in the notification; the data carries
  only `kind`, `taskId` and `playerId`. Android: channel `requests`, one
  notification per Player (`tag`). iOS: alert, priority 10, collapse per
  Player. Nothing is delivered more than an hour after the task was created.
- Every new account gets a welcome email from `hello@abilityarcade.com`,
  replies to `info@abilityfoundry.org`, through Cloudflare Email Service
  (`EMAIL` binding).
- Both go through the `outbox` table, written with the task or account in
  one batch, tried straight after the response, and retried by a cron every
  minute: five attempts in total. Delivery is at least once: a duplicate is
  possible if the Worker stops after a provider accepted a message.
- Registrations unused for 60 days, and jobs finished 30 days ago, are
  removed. Nothing logs message content, tokens or addresses.

**Errors** are JSON `{ "error": code, "message": … }`:

| Status | Code                             | Means                                                                                                                              |
| ------ | -------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------- |
| 400    | `invalid_request`                | Malformed or unexpected input                                                                                                      |
| 400    | `invalid_image`                  | An avatar photo that is damaged, animated, not square, the wrong size in pixels, or not the type it claims                         |
| 413    | `image_too_large`                | An avatar photo over 128 KB                                                                                                        |
| 415    | `unsupported_image_type`         | An avatar body that isn't JSON, WebP, JPEG or PNG                                                                                  |
| 401    | `unauthorized`, `invalid_token`  | No valid token or session                                                                                                          |
| 403    | `forbidden_origin`               | A request that changes data came from a web page not in `ALLOWED_ORIGINS`                                                          |
| 403    | `account_required`               | Signed in, but sign-up isn't finished                                                                                              |
| 403    | `email_unverified`               | Sign-up needs a verified email                                                                                                     |
| 409    | `role_conflict`                  | The account has the other role                                                                                                     |
| 410    | `account_deleted`                | The account is deleted or being deleted; clear anything kept for it                                                                |
| 401    | `recent_sign_in_required`        | Deleting an account needs a sign-in from the last 5 minutes                                                                        |
| 401    | `token_expired`, `invalid_token` | A headset's access token: get a new one with the device credential                                                                 |
| 401    | `device_revoked`                 | The headset was removed, signed out, or unused for 90 days: link it again                                                          |
| 403    | `device_not_allowed`             | A headset tried something only a person can do, or a Player it can't play as (`reason: "player_unlinked"` when a link was removed) |
| 409    | `stale`, `task_id_taken`         | A task changed since the client loaded it (the current task is included); a `taskId` already used for something else               |
| 410    | `gone`                           | A task that was deleted; a retry can't bring it back                                                                               |
| 409    | `no_longer_pending`              | The headset code was already answered or has expired                                                                               |
| 429    | `rate_limited`                   | Too many requests; wait `Retry-After` seconds                                                                                      |

**Cross-site request forgery.** Session cookies are `HttpOnly`, `Secure` and
`SameSite=Lax`, so browsers don't send them on another site's POST. And a
request that changes data and carries an `Origin` header (every browser page
does) must come from one of `ALLOWED_ORIGINS`, or it gets `403
forbidden_origin` before any handler runs. The headset and companion app send
no `Origin` and use tokens. A new local-development origin (another port)
has to be added to `ALLOWED_ORIGINS` in `.dev.vars` for sign-in to work there.

Only `POST /v1/accounts` creates an account. Every other route looks the
account up and never creates one.

## Database

D1 `ability-foundry`, schema in [`migrations/`](migrations/):

| Table                                                    | Holds                                                                                                                                 |
| -------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------- |
| `accounts`                                               | One row per account: random ID and role (`player` or `caretaker`), never changed; its avatar; `deleted_at` once deletion is asked for |
| `account_deletions`, `account_deletion_receipts`         | Deletions in progress (and for 30 days after): which steps are done, retries, receipt hashes. No personal data                        |
| `deleted_identities`                                     | Sign-ins of deleted accounts, refused at sign-up until their tokens can no longer be valid                                            |
| `account_identities`                                     | Sign-in identity (provider + UID, e.g. a Firebase UID) → account. One identity, one account; an account may have several              |
| `players`, `caretakers`                                  | Role-specific details, keyed by the account ID and pinned to their role by a composite foreign key                                    |
| `sessions`, `gameplay_events`                            | A Player's play history                                                                                                               |
| `caretaker_player_requests`, `caretaker_player_bindings` | Link requests and the approved links                                                                                                  |
| `device_authorizations`                                  | A headset's request to be linked: hashed device code, user code, status, expiry. Consumed at most once                                |
| `devices`                                                | Linked headsets: owner account, hashed credential (and a pending rotated one), last used, revoked                                     |
| `code_entry_attempts`                                    | Wrong headset codes per account, for the limit on guessing                                                                            |

## Tests

```sh
npm test        # Vitest, on real SQLite with every migration applied
npm run types   # typechecks src/ (Workers types) and test/ (Node types)
```

`test/sqlite-d1.ts` is a D1 database on Node's built-in `node:sqlite` (Node
22.13 or later), the engine D1 runs on, loaded with the real migration files
and with foreign keys enforced. `.github/workflows/api.yml` runs both on
every pull request that touches this folder.
