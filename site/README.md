# Ability Arcade site

Astro site deployed as a Cloudflare Worker. Replaces `web/`.

**Start with [`documentation/`](./documentation/README.md)**: accessibility
rules, the style guide, testing, and hosting. Accessibility is the first
requirement for every change.

**Deploys are manual.** Nothing deploys automatically: a maintainer runs the
deploy command when they choose to.

| Environment | Deploy command              | Worker                        | URL                               |
| ----------- | --------------------------- | ----------------------------- | --------------------------------- |
| staging     | `npm run deploy:staging`    | `ability-arcade-site-staging` | https://staging.abilityarcade.com |
| live        | `npm run deploy:production` | `ability-arcade-site`         | https://abilityarcade.com         |

Each deploy command builds (lint, tests and typecheck first), deploys, then
smoke-tests the real address. `.github/workflows/site.yml` builds, tests and
audits every pull request and push to `main`, but **never deploys**. See
[`documentation/README-Hosting.md`](./documentation/README-Hosting.md).

## How it fits together

- **Pages** (`src/pages/*.astro`) are prerendered to static HTML and share
  `src/layouts/BaseLayout.astro`. Page behavior lives in `src/scripts/*.ts`,
  bundled by Astro.
- **`/v1/*`** is the only on-demand route (`src/pages/v1/[...path].ts`). It
  forwards to the API Worker at `API_ORIGIN` (`wrangler.jsonc`), so the API's
  session cookie is first-party on this domain. The API, D1 and R2 are on the
  xogo-rehab Cloudflare account, which is why this is an HTTP proxy rather than
  a service binding.
- **Routes** are listed in `src/config/routes.ts`, which drives the sitemap and
  the accessibility audits.
- **Header links** are in `src/config/navigation.ts`, shared by every page.
  Pages don't choose a header. Which account links show depends on who is
  signed in, which no page knows at build time: every page reads a hint saved
  at sign-in before first paint (`src/config/signed-in-role.ts`), and whatever
  the page then learns from the API corrects it. Signed-in pages forget the
  hint on a 401; other public pages check it in `src/scripts/site-header.ts`.
  Signed-in pages also check it before first paint, and send anyone not
  signed in as their role straight to sign-in without drawing the page.
- **Game catalog**: `src/data/games.ts` feeds the home page, the Games page and
  the dashboard labels.
- **Unity WebGL**: copy the build into `public/game/` (`Build/` etc. are
  gitignored). Large files load from R2 via `remoteAssetsUrl` in
  `public/game/index.html`.
- **Build settings** are in `astro.config.ts` (`env.schema`): the environment
  (`PUBLIC_SITE_ENV`), the commit, analytics, and the Firebase config.

## Commands

```sh
npm install
npm run dev              # astro dev on http://localhost:4321
npm run build            # lint + unit tests + typecheck, then a local build
npm run test:app         # build, then the browser suite
npm run test:a11y        # build, then pa11y

# Deploy (manual only; see documentation/README-Hosting.md):
npm run deploy:staging
npm run deploy:production       # after the checks pass (see README-Hosting.md)
npm run smoke:staging           # re-check a deployed site (read-only)

npx wrangler dev -c dist/server/wrangler.json   # serve the last build in workerd
npm run generate-types                          # after changing wrangler.jsonc
npm run icons                                   # after changing the logo (icons + share image)
```
