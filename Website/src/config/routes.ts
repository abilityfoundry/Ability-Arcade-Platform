/*
  Every HTML page on the site, sorted by how it is audited for accessibility.

  This file is the single source for three things that must agree:
    - the sitemap (astro.config.ts keeps PUBLIC_ROUTES and drops the rest),
    - the Playwright application audit (test/a11y/routes.ts),
    - the route-coverage test (test/routes.test.ts), which fails if a page in
      src/pages/ is missing from here, or listed here but missing there.

  Only pages belong here. Endpoints (`.ts` files in src/pages/, such as the
  /v1 proxy) are not pages and are never audited.
*/

/** Public pages: in the sitemap, audited signed out by pa11y and Playwright. */
export const PUBLIC_ROUTES = [
  "/",
  "/games",
  "/sign-in",
  "/sign-up",
  "/account",
  "/caretaker-account",
  "/player-sign-up",
  "/caretaker-sign-up",
  "/link",
  "/player-link",
  "/caretaker-link",
  "/delete-account",
] as const;

/**
 * Application pages: need a signed-in session and redirect to a sign-in page
 * without one. Kept out of the sitemap and search results (`noindex`), and
 * audited by Playwright with the API intercepted, so the audit sees the real
 * page rather than wherever the redirect lands.
 */
export const APP_ROUTES = [
  "/play",
  "/dashboard",
  "/send-request",
  "/caretaker-dashboard",
  "/caretaker-players",
] as const;

/**
 * Pages audited directly by both suites but kept out of the sitemap for their
 * own reasons. /404 is served for unknown URLs and must never be indexed.
 */
export const SEPARATELY_AUDITED_ROUTES = ["/404"] as const;

export type AppRoute = (typeof APP_ROUTES)[number];

/** Normalizes a URL pathname or built file path to its route: `/games.html` → `/games`. */
export function toRoute(pathname: string): string {
  const path = pathname
    .replace(/\.html$/, "")
    .replace(/(^|\/)index$/, "/")
    .replace(/(.)\/$/, "$1");
  return path.startsWith("/") ? path : `/${path}`;
}

/** True for a pathname that belongs in the sitemap. */
export function isPublicRoute(pathname: string): boolean {
  return (PUBLIC_ROUTES as readonly string[]).includes(toRoute(pathname));
}
