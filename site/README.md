# Ability Arcade site

Astro site deployed as a Cloudflare Worker. Replaces `web/`.

**Start with [`documentation/`](./documentation/README.md)**: accessibility
rules, the style guide, testing, and hosting. Accessibility is the first
requirement for every change.

| Branch    | Environment | Worker                        | URL                               |
| --------- | ----------- | ----------------------------- | --------------------------------- |
| `staging` | staging     | `ability-arcade-site-staging` | https://staging.abilityarcade.com |
| `main`    | live        | `ability-arcade-site`         | https://abilityarcade.com         |

`.github/workflows/site.yml` checks and audits every pull request, deploys
`staging` on push, and deploys `main` after an approval. See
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
  signed in: fixed on signed-in pages, and elsewhere read before first paint
  from a hint saved at sign-in (`src/config/signed-in-role.ts`), then checked
  against the API by `src/scripts/site-header.ts`.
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

# What CI builds for each environment:
PUBLIC_SITE_ENV=staging CLOUDFLARE_ENV=staging npm run build
PUBLIC_SITE_ENV=production npm run build

npx wrangler dev -c dist/server/wrangler.json   # serve the last build in workerd
npm run generate-types                          # after changing wrangler.jsonc
npm run icons                                   # after changing the logo (icons + share image)
```
