/*
  Adds the site-wide headers to _headers as a single `/*` rule, and writes
  /.well-known/security.txt, into the finished build. The headers come from
  siteHeaders in src/config/site-env.ts, and security.txt from
  src/config/security.ts.

  Done after the build rather than from files in public/: security.txt carries
  an expiry date that has to be renewed by each build.
*/
import { appendFile, mkdir, readFile, writeFile } from "node:fs/promises";
import type { AstroIntegration } from "astro";
import { headersRule, securityTxt } from "../config/security";
import { isIndexable, siteHeaders, type SiteEnv } from "../config/site-env";

export function securityFiles(env: SiteEnv): AstroIntegration {
  let site = "";
  return {
    name: "ability-arcade:security-files",
    hooks: {
      "astro:config:done": ({ config }) => {
        if (!config.site) throw new Error("astro.config.ts must set `site`.");
        site = config.site;
      },
      "astro:build:done": async ({ dir, logger }) => {
        const file = new URL("_headers", dir);
        const existing = await readFile(file, "utf8").catch(() => "");
        await appendFile(
          file,
          (existing.endsWith("\n") ? "\n" : "\n\n") +
            headersRule("/*", siteHeaders(env)),
        );

        const wellKnown = new URL(".well-known/", dir);
        await mkdir(wellKnown, { recursive: true });
        // Only live names itself as the file's official address; staging's
        // copy is for testing and isn't indexed.
        const canonical = isIndexable(env)
          ? new URL("/.well-known/security.txt", site).toString()
          : undefined;
        await writeFile(
          new URL("security.txt", wellKnown),
          securityTxt(new Date(), { canonical }),
        );

        logger.info("site-wide headers and security.txt written");
      },
    },
  };
}
