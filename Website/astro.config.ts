import { defineConfig, envField, fontProviders } from "astro/config";
import cloudflare from "@astrojs/cloudflare";
import sitemap from "@astrojs/sitemap";
import tailwindcss from "@tailwindcss/vite";
import { fileURLToPath } from "node:url";
import { searchForWorkspaceRoot } from "vite";
import { isPublicRoute } from "./src/config/routes";
import {
  DEFAULT_SITE_ENV,
  parseSiteEnv,
  SITE_ENVS,
} from "./src/config/site-env";
import { aacBoards } from "./src/integrations/aac-boards";
import { searchVisibility } from "./src/integrations/search-visibility";
import { securityFiles } from "./src/integrations/security-files";

/*
  Read from the process environment (CI sets it per branch), not from .env
  files, so the value that decides indexing is always visible in the build
  command. See src/config/site-env.ts.
*/
const siteEnv = parseSiteEnv(process.env.PUBLIC_SITE_ENV);

// https://astro.build/config
export default defineConfig({
  site: "https://abilityarcade.com",
  // Pages are prerendered to dist/<page>.html, so /account serves account.html
  // and old /account.html links are redirected to /account by Workers assets.
  build: { format: "file" },
  // Only public pages are listed. Signed-in pages and /404 stay out of search
  // results, and are audited from src/config/routes.ts instead.
  integrations: [
    sitemap({ filter: (url) => isPublicRoute(new URL(url).pathname) }),
    searchVisibility(siteEnv),
    securityFiles(siteEnv),
    aacBoards(),
  ],
  // The site renders no astro:assets images, so passthrough avoids
  // provisioning a Cloudflare Images binding. Switch to "compile" (build-time
  // optimization with sharp) if <Image> or <Picture> is ever used.
  // CI has no Cloudflare credentials; it only needs local bindings to build
  // prerendered pages. Deployed builds and local dev keep the remote API binding.
  adapter: cloudflare({
    imageService: "passthrough",
    remoteBindings: process.env.CI === "true" ? false : undefined,
  }),
  // Astro's own origin check applies only to on-demand routes, and here that's
  // only the /v1 proxy. It treats a POST with no Origin and no JSON
  // Content-Type as a cross-site form and refuses it, which locks out the
  // headset and the companion app. The API does this check itself, on the
  // Origin, for every request that changes data (see Server/cloudflare/worker/
  // README.md, "Cross-site request forgery"), so the proxy passes requests
  // through untouched. scripts/smoke-test.ts checks a native client's POST
  // reaches the API.
  security: { checkOrigin: false },
  // No Astro sessions: auth is the API Worker's HttpOnly cookie. Leaving this on
  // would make the adapter provision a KV namespace we don't use.
  session: false,
  vite: {
    plugins: [tailwindcss()],
    // Files shared with the Unity project live in ../Shared (see Shared/README.md).
    resolve: {
      alias: {
        "@shared": fileURLToPath(new URL("../Shared", import.meta.url)),
      },
    },
    // Setting fs.allow replaces Vite's default, so the site's own root stays
    // listed. Only ../Shared is allowed outside Website/, never the whole repo.
    server: {
      fs: { allow: [searchForWorkspaceRoot(process.cwd()), "../Shared"] },
    },
  },
  fonts: [
    {
      // Designed by the Braille Institute for readers with low vision:
      // disambiguated letterforms (I/l/1, 0/O) and open apertures. Downloaded
      // at build time and served from this site, so no request goes to Google
      // when a page loads.
      provider: fontProviders.google(),
      name: "Atkinson Hyperlegible Next",
      cssVariable: "--font-atkinson",
      weights: [400, 600, 700],
      fallbacks: ["sans-serif"],
    },
  ],
  env: {
    schema: {
      /*
        Which deployment this build is for. Only "production" is indexed by
        search engines or loads analytics; anything else gets `noindex` on
        every page. Set at build time: PUBLIC_SITE_ENV=production npm run build.
        The default is the safe one, so a build that forgets to set it can
        never be indexed.
      */
      PUBLIC_SITE_ENV: envField.enum({
        context: "client",
        access: "public",
        values: [...SITE_ENVS],
        default: DEFAULT_SITE_ENV,
      }),
      /*
        The commit this build was made from, published at /version.json so a
        deploy can be checked against the commit that was meant to ship. CI
        sets it to the Git SHA; local builds report "local".
      */
      PUBLIC_BUILD_COMMIT: envField.string({
        context: "client",
        access: "public",
        default: "local",
      }),
      /*
        GA4 measurement ID (G-XXXXXXXXXX). Unset means no analytics code is
        rendered at all. Only used when PUBLIC_SITE_ENV is "production".
      */
      PUBLIC_GA_MEASUREMENT_ID: envField.string({
        context: "client",
        access: "public",
        optional: true,
      }),
      // Firebase Web config is public by design (it identifies the project; it
      // is not a secret). Override per environment at build time, e.g.
      // PUBLIC_FIREBASE_PROJECT_ID=... npm run build.
      PUBLIC_FIREBASE_API_KEY: envField.string({
        context: "client",
        access: "public",
        default: "AIzaSyDcFxFnfux3ZBuiqDUDX7cEP-fRBxzY6B0",
      }),
      PUBLIC_FIREBASE_PROJECT_ID: envField.string({
        context: "client",
        access: "public",
        default: "ability-foundry",
      }),
      PUBLIC_FIREBASE_MESSAGING_SENDER_ID: envField.string({
        context: "client",
        access: "public",
        default: "855452981646",
      }),
    },
  },
});
