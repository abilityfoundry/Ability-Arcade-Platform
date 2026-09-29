# Ability Arcade API Worker (`ability-foundry-api`)

Cloudflare Worker API for PlayerSave (R2) and Sessions / GameplayEvents (D1).
Unity and the Website never talk to R2 or D1 directly.

Free-plan MVP: Workers + D1 + R2. No paid Cloudflare features are required.

## Local development

```bash
cd cloudflare/worker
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

The API's storage lives on the Cloudflare account that owns
`abilityarcade.com` (account ID `6e6f7e1d87158cd2ab1a887a7c1b5473`).

| Resource          | Name                           | ID / binding                                                                                                                                                                                                           | Dashboard                                                                                                                      |
| ----------------- | ------------------------------ | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------ |
| D1 database       | `ability-foundry`              | `f24cecdc-b5c2-46e4-ac4d-a85881d94b05`, `DB`                                                                                                                                                                           | [Open](https://dash.cloudflare.com/6e6f7e1d87158cd2ab1a887a7c1b5473/workers/d1/databases/f24cecdc-b5c2-46e4-ac4d-a85881d94b05) |
| R2 bucket (saves) | `ability-foundry-player-saves` | `SAVES`. Private: no public or `r2.dev` access                                                                                                                                                                         | [Open](https://dash.cloudflare.com/6e6f7e1d87158cd2ab1a887a7c1b5473/r2/default/buckets/ability-foundry-player-saves)           |
| R2 bucket (game)  | `ability-foundry-webgl-assets` | Not bound to the API. Holds the WebGL build's large files (`Build/*.unityweb`). Public, read-only, at `https://assets.abilityarcade.com`; CORS rules in [`../r2/webgl-assets-cors.json`](../r2/webgl-assets-cors.json) | [Open](https://dash.cloudflare.com/6e6f7e1d87158cd2ab1a887a7c1b5473/r2/default/buckets/ability-foundry-webgl-assets)           |

Player saves hold personal progress. Never give the saves bucket a public
domain or turn on its `r2.dev` address.

## First-time Cloudflare account setup (manual)

These steps require your Cloudflare login. They are not run by the agent.

1. Create a free Cloudflare account if you do not have one.
2. From `cloudflare/worker`: `npx wrangler login`
3. `npx wrangler d1 create ability-foundry`
4. Put the printed `database_id` into `wrangler.toml` (`[[d1_databases]].database_id`).
5. `npx wrangler d1 migrations apply ability-foundry --remote`
6. `npx wrangler r2 bucket create ability-foundry-player-saves` (stays private)
7. `openssl rand -base64 48 | npx wrangler secret put SESSION_SECRET` (signs session cookies).
8. Firebase console → Project settings → Service accounts → **Generate new private key**, then
   put its `client_email` into `FIREBASE_SERVICE_ACCOUNT_EMAIL` and its `private_key` into
   `FIREBASE_SERVICE_ACCOUNT_PRIVATE_KEY` with `npx wrangler secret put`. Delete the key file after.
9. `npx wrangler deploy`

The Firebase project is `ability-foundry` (`FIREBASE_PROJECT_ID`); see
[`../../firebase/README.md`](../../firebase/README.md).

VR Unity authenticates with `Authorization: Bearer <Firebase ID token>`.
`POST /v1/auth/session` is only for a future Website HttpOnly cookie.

## API

Every route is under `/v1`. Players and Caretakers authenticate with a
Firebase ID token (`Authorization: Bearer …`) or a session cookie from the
website. See [`../../site/documentation/README-API.md`](../../site/documentation/README-API.md)
for the flows the website uses.

**Accounts**

| Route                                                    | Auth                           | Does                                                                                                                                                                                                         |
| -------------------------------------------------------- | ------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `POST /v1/accounts`                                      | Firebase token, verified email | Sign-up. Body `{ "role": "player" \| "caretaker" }` and nothing else. `201` created, `200` already registered with that role (safe to retry), `409 role_conflict` for the other role, `403 email_unverified` |
| `GET /v1/account`                                        | Firebase token                 | `{ accountId, role, email, displayName }`, or `403 account_required` if sign-up isn't finished                                                                                                               |
| `POST /v1/auth/session`                                  | Firebase token in the body     | Player session cookie `xogo_session`                                                                                                                                                                         |
| `POST /v1/caretaker/auth/session`                        | Firebase token in the body     | Caretaker session cookie `xogo_caretaker_session`                                                                                                                                                            |
| `POST /v1/auth/logout`, `POST /v1/caretaker/auth/logout` | none                           | Clear the cookie                                                                                                                                                                                             |

**Player**

| Route                                                            | Does                                              |
| ---------------------------------------------------------------- | ------------------------------------------------- |
| `GET\|PUT /v1/save`, `GET /v1/me/save`                           | The Player's save (R2)                            |
| `POST /v1/sync`                                                  | Save, sessions and gameplay events in one request |
| `GET /v1/me/sessions`, `GET /v1/me/events`, `GET /v1/me/summary` | The Player's history and progress                 |
| `GET /v1/me/caretaker-requests`                                  | Pending link requests from Caretakers             |
| `POST /v1/me/caretaker-requests/{id}/approve`, `…/reject`        | Answer a request                                  |

**Caretaker** (Firebase token or the Caretaker session cookie; a token takes precedence)

| Route                                            | Does                                                                       |
| ------------------------------------------------ | -------------------------------------------------------------------------- |
| `POST /v1/caretaker/player-requests`             | Ask to link with a Player, by email. The Player must have a verified email |
| `POST /v1/caretaker/player-requests/{id}/cancel` | Cancel a pending request                                                   |
| `GET /v1/caretaker/players`                      | Linked Players                                                             |
| `DELETE /v1/caretaker/players/{playerId}`        | Remove a link                                                              |

**Errors** are JSON `{ "error": code, "message": … }`:

| Status | Code                            | Means                                                                     |
| ------ | ------------------------------- | ------------------------------------------------------------------------- |
| 400    | `invalid_request`               | Malformed or unexpected input                                             |
| 401    | `unauthorized`, `invalid_token` | No valid token or session                                                 |
| 403    | `forbidden_origin`              | A request that changes data came from a web page not in `ALLOWED_ORIGINS` |
| 403    | `account_required`              | Signed in, but sign-up isn't finished                                     |
| 403    | `email_unverified`              | Sign-up needs a verified email                                            |
| 409    | `role_conflict`                 | The account has the other role                                            |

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

| Table                                                    | Holds                                                                                                                    |
| -------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------ |
| `accounts`                                               | One row per account: random ID and role (`player` or `caretaker`), never changed                                         |
| `account_identities`                                     | Sign-in identity (provider + UID, e.g. a Firebase UID) → account. One identity, one account; an account may have several |
| `players`, `caretakers`                                  | Role-specific details, keyed by the account ID and pinned to their role by a composite foreign key                       |
| `sessions`, `gameplay_events`                            | A Player's play history                                                                                                  |
| `caretaker_player_requests`, `caretaker_player_bindings` | Link requests and the approved links                                                                                     |

## Tests

```sh
npm test        # Vitest, on real SQLite with every migration applied
npm run types   # typechecks src/ (Workers types) and test/ (Node types)
```

`test/sqlite-d1.ts` is a D1 database on Node's built-in `node:sqlite` (Node
22.13 or later), the engine D1 runs on, loaded with the real migration files
and with foreign keys enforced. `.github/workflows/api.yml` runs both on
every pull request that touches this folder.
