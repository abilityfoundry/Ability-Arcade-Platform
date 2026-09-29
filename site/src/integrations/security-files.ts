/*
  Adds the security headers to _headers, and writes
  /.well-known/security.txt, into the finished build. Both come from
  src/config/security.ts.

  Done after the build rather than from files in public/: security.txt carries
  an expiry date that has to be renewed by each build.
*/
import { appendFile, mkdir, readFile, writeFile } from "node:fs/promises";
import type { AstroIntegration } from "astro";
import { headersRule, SECURITY_HEADERS, securityTxt } from "../config/security";
import { isIndexable, type SiteEnv } from "../config/site-env";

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
            headersRule("/*", SECURITY_HEADERS),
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

        logger.info("security headers and security.txt written");
      },
    },
  };
}
