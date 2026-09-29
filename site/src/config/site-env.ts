/*
  Which deployment a build is for, and what that means for search engines.

  Set at build time with PUBLIC_SITE_ENV (see astro.config.ts). Only a
  production build can be indexed. Staging and local builds are hidden from
  search engines three ways - a robots.txt that disallows everything, an
  X-Robots-Tag header on every response, and a robots meta tag on every page -
  so a staging URL shared by mistake never ends up in search results.

  Pure functions only, so test/site-env.test.ts can check every environment
  without a build.
*/
import { SECURITY_HEADERS } from "./security";

export const SITE_ENVS = ["production", "staging", "development"] as const;

export type SiteEnv = (typeof SITE_ENVS)[number];

/** The safe default: a build that forgets to say is never indexed. */
export const DEFAULT_SITE_ENV: SiteEnv = "development";

export function parseSiteEnv(value: string | undefined): SiteEnv {
  if (value === undefined || value === "") return DEFAULT_SITE_ENV;
  if ((SITE_ENVS as readonly string[]).includes(value)) return value as SiteEnv;
  throw new Error(
    `PUBLIC_SITE_ENV must be one of ${SITE_ENVS.join(", ")}; got "${value}".`,
  );
}

export function isIndexable(env: SiteEnv): boolean {
  return env === "production";
}

/** robots.txt for a build. Production points crawlers at the sitemap. */
export function robotsTxt(env: SiteEnv, siteUrl: string): string {
  if (!isIndexable(env)) {
    return "User-agent: *\nDisallow: /\n";
  }
  return `User-agent: *\nAllow: /\n\nSitemap: ${new URL("/sitemap-index.xml", siteUrl)}\n`;
}

/**
 * Headers that depend on the environment. Off production that's
 * `X-Robots-Tag: noindex`, which covers what a meta tag can't (images, PDFs,
 * JSON).
 */
export function searchHeaders(env: SiteEnv): Record<string, string> {
  return isIndexable(env) ? {} : { "X-Robots-Tag": "noindex, nofollow" };
}

/**
 * Every header every response carries in a build: the security headers plus
 * searchHeaders. Applied to files through one `/*` rule in _headers
 * (src/integrations/security-files.ts) and to the Worker's own responses by
 * src/middleware.ts.
 *
 * One rule, not one per concern: Cloudflare doesn't merge two `/*` rules, and
 * the later one silently replaces the earlier.
 */
export function siteHeaders(env: SiteEnv): Record<string, string> {
  return { ...SECURITY_HEADERS, ...searchHeaders(env) };
}
