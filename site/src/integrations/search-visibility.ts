/*
  Writes robots.txt, and appends the environment's rules to _headers, into the
  finished build. The rules themselves live in src/config/site-env.ts.

  Done after the build rather than from files in public/, because public/ is
  the same for every environment and these files are not.
*/
import { appendFile, readFile, writeFile } from "node:fs/promises";
import type { AstroIntegration } from "astro";
import { extraHeaders, robotsTxt, type SiteEnv } from "../config/site-env";

export function searchVisibility(env: SiteEnv): AstroIntegration {
  let site = "";
  return {
    name: "ability-arcade:search-visibility",
    hooks: {
      "astro:config:done": ({ config }) => {
        if (!config.site) throw new Error("astro.config.ts must set `site`.");
        site = config.site;
      },
      "astro:build:done": async ({ dir, logger }) => {
        await writeFile(new URL("robots.txt", dir), robotsTxt(env, site));

        const headers = extraHeaders(env);
        if (headers) {
          const file = new URL("_headers", dir);
          const existing = await readFile(file, "utf8").catch(() => "");
          await appendFile(
            file,
            (existing.endsWith("\n") ? "\n" : "\n\n") + headers,
          );
        }

        logger.info(
          env === "production"
            ? "production build: indexable, sitemap in robots.txt"
            : `${env} build: noindex on every response, robots.txt disallows all`,
        );
      },
    },
  };
}
