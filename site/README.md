# Ability Arcade site

Astro site deployed as a Cloudflare Worker (`ability-arcade-site`). Replaces `web/`.

**Start with [`documentation/`](./documentation/README.md)**: accessibility
rules, the style guide, and how the site is tested. Accessibility is the first
requirement for every change.

| Branch | Worker                    | URL                           |
| ------ | ------------------------- | ----------------------------- |
| `main` | `ability-arcade-site`     | https://abilityarcade.com     |
| `dev`  | `ability-arcade-site-dev` | https://dev.abilityarcade.com |

`.github/workflows/deploy-site.yml` builds every PR and deploys on push to either branch.

## How it fits together

- **Pages** (`src/pages/*.astro`) are prerendered to static HTML and share
  `src/layouts/BaseLayout.astro` and `src/components/SiteHeader.astro`.
  Page behaviour lives in `src/scripts/*.js`, bundled by Astro.
- **`/v1/*`** is the only on-demand route (`src/pages/v1/[...path].ts`). It
  forwards to the API Worker at `API_ORIGIN` (`wrangler.jsonc`), so the API's
  session cookie is first-party on this domain. The API, D1 and R2 are on the
  xogo-rehab Cloudflare account, which is why this is an HTTP proxy rather than
  a service binding.
- **Game catalog**: `src/data/games.ts` feeds both the Games page and the dashboard labels.
- **Unity WebGL**: copy the build into `public/game/` (Build/ etc. are gitignored).
  Large files load from R2 via `remoteAssetsUrl` in `public/game/index.html`.
- **Firebase config** is set in `astro.config.ts` (`env.schema`); override per
  environment with `PUBLIC_FIREBASE_*` env vars at build time.

## Commands

```sh
npm install
npm run dev                         # astro dev on http://localhost:4321
npm run build                       # production build
CLOUDFLARE_ENV=dev npm run build    # dev-environment build
npx wrangler dev                    # serve the last build locally in workerd
npx wrangler deploy                 # deploy the last build (CI does this)
```
