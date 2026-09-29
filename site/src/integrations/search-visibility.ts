/*
  Writes robots.txt into the finished build. The rules live in
  src/config/site-env.ts; the matching noindex header is added with the other
  site-wide headers by src/integrations/security-files.ts.

  Done after the build rather than from files in public/, because public/ is
  the same for every environment and these files are not.
*/
import { writeFile } from "node:fs/promises";
import type { AstroIntegration } from "astro";
import { robotsTxt, type SiteEnv } from "../config/site-env";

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

        logger.info(
          env === "production"
            ? "production build: indexable, sitemap in robots.txt"
            : `${env} build: noindex on every response, robots.txt disallows all`,
        );
      },
    },
  };
}
