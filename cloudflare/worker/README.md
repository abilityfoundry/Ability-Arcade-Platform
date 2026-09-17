# Xogo Phase 2 Worker (`xogo-api`)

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

Unity `CloudSyncSettings` defaults to the deployed Worker:
`https://xogo-api.xogo-rehab.workers.dev`.

To point the Editor at local `wrangler dev`, put that URL in
`cloudsync.url.txt` under `Application.persistentDataPath`.

## First-time Cloudflare account setup (manual)

These steps require your Cloudflare login. They are not run by the agent.

1. Create a free Cloudflare account if you do not have one.
2. From `cloudflare/worker`: `npx wrangler login`
3. `npx wrangler d1 create xogo-analytics`
4. Put the printed `database_id` into `wrangler.toml` (`[[d1_databases]].database_id`).
5. `npx wrangler d1 migrations apply xogo-analytics --remote`
6. `npx wrangler r2 bucket create xogo-player-saves`
7. `npx wrangler secret put SESSION_SECRET` (use a long random string; cookie HMAC).
8. `npx wrangler deploy`

Firebase project id is already `xogo-test` (`FIREBASE_PROJECT_ID`).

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
