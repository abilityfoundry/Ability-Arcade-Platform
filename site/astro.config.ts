import { defineConfig, envField } from "astro/config";
import cloudflare from "@astrojs/cloudflare";
import sitemap from "@astrojs/sitemap";
import { isPublicRoute } from "./src/config/routes";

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
  ],
  // The site renders no astro:assets images, so passthrough avoids
  // provisioning a Cloudflare Images binding. Switch to "compile" (build-time
  // optimization with sharp) if <Image> or <Picture> is ever used.
  adapter: cloudflare({ imageService: "passthrough" }),
  // No Astro sessions: auth is the API Worker's HttpOnly cookie. Leaving this on
  // would make the adapter provision a KV namespace we don't use.
  session: false,
  env: {
    schema: {
      // Firebase Web config is public by design (it identifies the project; it
      // is not a secret). Override per environment at build time, e.g.
      // PUBLIC_FIREBASE_PROJECT_ID=... npm run build.
      PUBLIC_FIREBASE_API_KEY: envField.string({
        context: "client",
        access: "public",
        default: "AIzaSyCOWh-yf93qa3LcsfmUGbRVeaWQ2ThyTqg",
      }),
      PUBLIC_FIREBASE_PROJECT_ID: envField.string({
        context: "client",
        access: "public",
        default: "xogo-test",
      }),
      PUBLIC_FIREBASE_MESSAGING_SENDER_ID: envField.string({
        context: "client",
        access: "public",
        default: "1035672669052",
      }),
    },
  },
});
