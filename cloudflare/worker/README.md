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
`https://abilityarcade.com` (see [`../../unity-migration.md`](../../unity-migration.md)).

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

- `POST /v1/auth/session`
- `POST /v1/auth/logout`
- `GET|PUT /v1/save`
- `POST /v1/sync`
- `GET /v1/me/save`
- `GET /v1/me/sessions`
- `GET /v1/me/events`
- `GET /v1/me/summary`
