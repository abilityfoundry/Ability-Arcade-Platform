# Hosting and deployment

Where the site runs, how a change reaches it, and what to do when a deploy
goes wrong.

---

## 1. Two environments

**Deploys are manual. Nothing deploys automatically.** A maintainer runs the
deploy command when they choose to. GitHub checks
every change but never deploys, and holds no Cloudflare credentials.

|                | Staging                           | Live                                            |
| -------------- | --------------------------------- | ----------------------------------------------- |
| Deploy command | `npm run deploy:staging`          | `npm run deploy:production`                     |
| Deploy from    | Any branch                        | Any branch, once it has passed the checks below |
| Worker         | `ability-arcade-site-staging`     | `ability-arcade-site`                           |
| Address        | https://staging.abilityarcade.com | https://abilityarcade.com                       |
| Search engines | Hidden (see below)                | Public pages indexed; signed-in pages never     |
| Analytics      | Never                             | Only once `PUBLIC_GA_MEASUREMENT_ID` is set     |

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
working branch ──▶ npm run deploy:staging     ──▶ staging.abilityarcade.com
       │                                          (test with test accounts)
       │
       └─────────▶ npm run deploy:production  ──▶ abilityarcade.com

GitHub: build ▶ check ▶ audit ▶ site-ci, on every pull request and push to main.
It never deploys.
```

### What GitHub does: checks only

`.github/workflows/site.yml` runs on every pull request and every push to
`main`:

| Job                 | Runs                 | Does                                                                                                          |
| ------------------- | -------------------- | ------------------------------------------------------------------------------------------------------------- |
| Detect site changes | Always               | Decides whether `Website/` changed. A push to `main` always counts as changed.                                   |
| Build and check     | When `Website/` changed | `npm ci`, then `npm run build` (lint, unit tests, typecheck, build). A PR into `main` is built as production. |
| Accessibility audit | After the build      | Runs the Playwright suite and pa11y against that exact build.                                                 |
| **site-ci**         | Always               | The one required status check. Passes if `Website/` didn't change, or if build and audit both passed.            |

It never deploys.

### What you do: deploy

Deploying needs Wrangler signed in to a login that's a member of the Ability
Foundry Cloudflare account, which owns `abilityarcade.com` (`npx wrangler login`;
check with `npx wrangler whoami`). `wrangler.jsonc` pins that account's ID. Then, from
`Website/`:

```sh
npm run deploy:staging       # any branch, to try something out
npm run deploy:production    # see the checklist below
```

Each command:

1. Builds for that environment. The build runs lint, the unit tests and the
   typecheck first, and stops the deploy if any fail.
2. Deploys that build to the environment's Worker.
3. Runs the smoke test (section 3) against the real address, and reports any
   failure.

The build records the current commit, so deploy from a clean working tree:
what you deploy should be exactly what's committed.

The accessibility audits (`npm run test:app`, `npm run test:a11y`) are **not**
part of the deploy command. For live, rely on site-ci having passed on that
commit in GitHub, or run both suites yourself before deploying.

### Before deploying to live

1. No uncommitted changes, and the commit is pushed to GitHub, so what's live
   can always be found.
2. The checks passed on that commit: site-ci on its pull request, or
   `npm run test:app` and `npm run test:a11y` run locally.
3. On staging (`npm run deploy:staging` from the same commit), with test
   accounts:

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

`scripts/smoke-test.ts` runs at the end of every deploy command, against the
real address, and reports any check that fails. It retries for up to two
minutes while a new deploy spreads across Cloudflare, or while DNS for a new
address catches up.

| Check                                                                               | Proves                                                              |
| ----------------------------------------------------------------------------------- | ------------------------------------------------------------------- |
| `/version.json` has this commit and environment                                     | The build that answers is the one just deployed, in the right place |
| Home page has its heading and `site-env` tag                                        | Pages render, not just return 200                                   |
| `/account` has the sign-in form                                                     | A second page renders                                               |
| `/v1/me/summary` → 401 JSON `unauthorized`                                          | `/v1` reaches the API through the service binding is right          |
| `/v1/<unknown>` → 404 JSON `not_found`                                              | `/v1` is routed to the proxy, not the site's HTML 404               |
| `/game/index.html` isolation headers                                                | The Unity build can load                                            |
| Staging: noindex header, meta tag and robots.txt. Live: none of them, and a sitemap | Search visibility matches the environment                           |
| Security headers on the home page and on a `/v1` response                           | Both `_headers` and the middleware are applying them                |
| `security.txt` has a contact and a future expiry                                    | Security reports have somewhere to go                               |
| No `googletagmanager.com`                                                           | Analytics is off until deliberately turned on                       |

Run it by hand at any time. It only reads, and changes nothing:

```sh
npm run smoke:staging
npm run smoke:production
```

Both compare against your current commit, so after you've committed
something new, the `version.json` check fails until that commit is deployed.
That's the check doing its job: it tells you the site is behind.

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
  minutes), the deploy went to the other Worker (check the Worker name in the
  deploy output), or you've committed since the deploy.
- **Every page 404s, but /v1 works**: the Worker isn't serving its static
  files. Check `compatibility_flags` in `wrangler.jsonc` still includes
  `global_fetch_strictly_public`, and that the deploy used
  `dist/server/wrangler.json`.
- **/v1 checks fail**: the API Worker (`ability-foundry-api`) is down or
  not deployed, or the `API` service binding in `wrangler.jsonc` names the
  wrong Worker.
- **Search visibility**: the build had the wrong `PUBLIC_SITE_ENV`. Use the
  `deploy:` commands rather than building and deploying by hand.
- **Can't resolve the address** (`ENOTFOUND`) right after a first deploy: DNS
  for the new address hasn't reached the local resolver yet. It clears within
  30 minutes, or flush the operating system's DNS cache.

### The audit failed

Download the `playwright-report` artifact from the workflow run and open
`playwright-report/index.html`. Each failure lists the axe rule and the
element. See `README-Testing.md`.

---

## 5. One-time setup

Done once; kept here so it can be checked and redone.

**Cloudflare** (the Ability Foundry account, which owns `abilityarcade.com`)

1. The `abilityarcade.com` zone is on this account, with its nameservers
   active.
2. The first `npm run deploy:staging` and `npm run deploy:production` create
   each Worker and attach its custom domain. On a brand-new Worker the first
   run can fail right after "Uploaded" with "This Worker does not exist on
   your account" (Cloudflare hasn't finished registering it). Run the same
   command again.
3. `www`: a proxied `AAAA www 100::` record, plus a redirect rule from `www` to
   the root (301).

**GitHub**

1. Optional: branch protection on `main` requiring the **site-ci** status
   check. Deploys don't depend on `main`; this only keeps `main` passing.

No Cloudflare token, secrets, or GitHub environments are needed, because
GitHub never deploys.
