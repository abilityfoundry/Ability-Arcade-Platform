# Hosting and deployment

Where the site runs, how a change reaches it, and what to do when a deploy
goes wrong.

---

## 1. Two environments

|                | Staging                           | Live                                           |
| -------------- | --------------------------------- | ---------------------------------------------- |
| Branch         | `staging`                         | `main`                                         |
| Worker         | `ability-arcade-site-staging`     | `ability-arcade-site`                          |
| Address        | https://staging.abilityarcade.com | https://abilityarcade.com                      |
| Deploys        | On every push to `staging`        | On every push to `main`, **after an approval** |
| Search engines | Hidden (see below)                | Public pages indexed; signed-in pages never    |
| Analytics      | Never                             | Only once `PUBLIC_GA_MEASUREMENT_ID` is set    |

Both environments currently use the **same API, database and Firebase
project**. Staging is not a sandbox: anything done there happens to real
records. Test on staging with dedicated test accounts only.

### How staging stays out of search results

Three layers, all set by `PUBLIC_SITE_ENV` at build time
(`src/config/site-env.ts`):

1. `robots.txt` disallows every path.
2. Every response carries `X-Robots-Tag: noindex, nofollow`, with the
   security headers below.
3. Every page carries `<meta name="robots" content="noindex, nofollow">`.

A build that doesn't set `PUBLIC_SITE_ENV` is a development build, which gets
all three, so forgetting it can never make a site indexable.

### Headers and security.txt

Every response in both environments carries these headers
(`SECURITY_HEADERS` in `src/config/security.ts`):

| Header                                             | Does                                                                                                     |
| -------------------------------------------------- | -------------------------------------------------------------------------------------------------------- |
| `Strict-Transport-Security` (1 year, subdomains)   | Browsers only ever use HTTPS                                                                             |
| `X-Content-Type-Options: nosniff`                  | Files are only treated as the type they're served as                                                     |
| `Referrer-Policy: strict-origin-when-cross-origin` | Other sites see the domain, never the page or its query                                                  |
| `Content-Security-Policy: frame-ancestors 'self'`  | Only this site can embed its pages (`/play` embeds `/game/`)                                             |
| `Permissions-Policy`                               | Camera, microphone, location and payments off. Gamepad stays allowed, since some switches present as one |

They reach responses two ways, from the same list (`siteHeaders` in
`src/config/site-env.ts`, which adds staging's noindex header):

- **Files served as they are** (pages, images, scripts): one `/*` rule
  appended to `_headers` by `src/integrations/security-files.ts`. Keep it one
  rule: Cloudflare doesn't merge two rules for the same path, and the later
  silently replaces the earlier.
- **Responses the Worker makes** (the 404 page, `/v1`): `src/middleware.ts`.

A full Content-Security-Policy (which scripts and connections are allowed) is
not set yet. It has to allow the inline theme and header scripts, Firebase
sign-in and the Unity game, so it needs a trial on staging before live.

`/.well-known/security.txt` (RFC 9116) tells people where to report a
security problem: `info@abilityfoundry.org`. It's written at build time with
an expiry 360 days out, so every deploy renews it. **A site not deployed for
a year serves an expired file**; the smoke test fails on one.

---

## 2. How a change reaches the site

```
feature branch ──PR──▶ staging ──push──▶ build ▶ check ▶ audit ▶ deploy ▶ smoke test
                          │                                            staging.abilityarcade.com
                          │  test on staging, then
                          ▼
                        PR to main ──merge──▶ build ▶ check ▶ audit ▶ ⏸ approve ▶ deploy ▶ smoke test
                                                                                abilityarcade.com
```

All of it is `.github/workflows/site.yml`:

| Job                 | Runs                                       | Does                                                                                                             |
| ------------------- | ------------------------------------------ | ---------------------------------------------------------------------------------------------------------------- |
| Detect site changes | Always                                     | Decides whether `site/` changed. Pushes to `staging`/`main` always count as changed.                             |
| Build and check     | When `site/` changed                       | `npm ci`, then `npm run build` (lint, unit tests, typecheck, build) for the target environment. Uploads `dist/`. |
| Accessibility audit | After the build                            | Downloads that same `dist/` and runs the Playwright suite and pa11y against it.                                  |
| **site-ci**         | Always                                     | The one required status check. Passes if `site/` didn't change, or if build and audit both passed.               |
| Deploy              | Push to `staging` or `main`, after site-ci | Deploys the audited `dist/` with `wrangler deploy -c dist/server/wrangler.json`, then runs the smoke test.       |

**One build per commit.** What is audited is exactly what deploys; nothing is
rebuilt in between. The environment is baked in at build time, so a pull
request is built for the branch it merges into: a PR into `main` is audited
as a live build.

**Live is rebuilt from `main`, not copied from staging.** The merge to `main`
runs every check again on its own build, and that build is what the approval
releases.

### The approval

The `production` GitHub environment requires a reviewer. After a merge to
`main`, the workflow builds and audits, then stops at **Review deployments**
until someone clicks **Approve**. Merging and releasing can happen on
different days. Staging deploys without approval.

### Before approving a release to live

On staging, with test accounts:

- [ ] Player: sign in, see progress, open Play, sign out.
- [ ] Caretaker: sign in, see the dashboard, send a request, cancel it, remove
      a test player, sign out.
- [ ] The manual accessibility checks in `README-Accessibility.md`, section 2,
      recorded in the pull request.

The Player and Caretaker sign-ins are also the only proof that the API's
secrets are configured. The smoke test can't check them, because an
unauthenticated request is refused before the API reads its secrets.

---

## 3. The smoke test

`scripts/smoke-test.ts` runs in the deploy job against the real address, and
fails the job if any check fails. It retries for up to two minutes while a new
deploy spreads across Cloudflare.

| Check                                                                               | Proves                                                              |
| ----------------------------------------------------------------------------------- | ------------------------------------------------------------------- |
| `/version.json` has this commit and environment                                     | The build that answers is the one just deployed, in the right place |
| Home page has its heading and `site-env` tag                                        | Pages render, not just return 200                                   |
| `/account` has the sign-in form                                                     | A second page renders                                               |
| `/v1/me/summary` → 401 JSON `unauthorized`                                          | `/v1` reaches the API; `API_ORIGIN` is right                        |
| `/v1/<unknown>` → 404 JSON `not_found`                                              | `/v1` is routed to the proxy, not the site's HTML 404               |
| `/game/index.html` isolation headers                                                | The Unity build can load                                            |
| Staging: noindex header, meta tag and robots.txt. Live: none of them, and a sitemap | Search visibility matches the environment                           |
| Security headers on the home page and on a `/v1` response                           | Both `_headers` and the middleware are applying them                |
| `security.txt` has a contact and a future expiry                                    | Security reports have somewhere to go                               |
| No `googletagmanager.com`                                                           | Analytics is off until deliberately turned on                       |

Run it by hand against any deployment:

```sh
node scripts/smoke-test.ts --base https://staging.abilityarcade.com \
  --env staging --commit "$(git rev-parse HEAD)"
```

`test/smoke-test.test.ts` proves each check fails when it should.

---

## 4. When something goes wrong

### Roll back

Cloudflare dashboard → Workers & Pages → the Worker → **Deployments** → pick
the previous version → **Rollback**. It is instant and needs no rebuild. Do
this first; fix forward afterwards.

### The smoke test failed

Read which check failed; the log prints what it saw.

- **version.json**: an older build is still answering (it retried for two
  minutes), or the deploy went to the other Worker. Check the deploy step's
  log for the Worker name.
- **Every page 404s, but /v1 works**: the Worker isn't serving its static
  files. Check `compatibility_flags` in `wrangler.jsonc` still includes
  `global_fetch_strictly_public`, and that the deploy used
  `dist/server/wrangler.json`.
- **/v1 checks fail**: the API Worker is down or `API_ORIGIN` is wrong.
- **Search visibility**: the build had the wrong `PUBLIC_SITE_ENV`. See the
  "Choose environment" step in the build job.

### The audit failed

Download the `playwright-report` artifact from the workflow run and open
`playwright-report/index.html`. Each failure lists the axe rule and the
element. See `README-Testing.md`.

---

## 5. One-time setup

Done once per repository; kept here so it can be checked and redone.

**Cloudflare** (Ray Abel account)

1. The `abilityarcade.com` zone is on this account, with its nameservers
   active.
2. An API token from the "Edit Cloudflare Workers" template, limited to this
   account and the `abilityarcade.com` zone.
3. The first deploy of each Worker creates its custom domain and certificate.
4. `www`: a proxied `AAAA www 100::` record, plus a redirect rule from `www` to
   the root (301).

**GitHub**

1. A `staging` branch, created from `main`.
2. Environments **staging** and **production**, each with the secrets
   `CLOUDFLARE_API_TOKEN` and `CLOUDFLARE_ACCOUNT_ID`.
3. **production** → Required reviewers → the people who can release to live.
   Deployment branches: `main` only.
4. Branch protection on `staging` and `main`: require a pull request, require
   the **site-ci** status check, no direct pushes.
