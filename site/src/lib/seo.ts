/*
  Title and description helpers, shared by the layout. Tested in
  test/seo.test.ts.
*/

export const SITE_NAME = "Ability Arcade";

export const SITE_URL = "https://abilityarcade.com";

/** Used by any page that doesn't set its own description. */
export const SITE_DESCRIPTION =
  "Accessible VR and 2D web games that adapt to each player's own switch and timing, with a Caretaker view for the people who support them.";

/**
 * Google shows roughly this much of a title. Past it the tail is replaced with
 * an ellipsis, so anything that has to be read has to fit.
 */
export const TITLE_BUDGET = 60;

/**
 * The `<title>` for a page: the site name appended unless the title already
 * carries it. With no title (the home page) it's the site name alone.
 *
 * Idempotent, so passing an already-suffixed title is safe.
 */
export function pageTitle(title?: string): string {
  if (!title) return SITE_NAME;
  return title.includes(SITE_NAME) ? title : `${title} — ${SITE_NAME}`;
}

/** Absolute canonical URL for a route, without `.html` or a trailing slash. */
export function canonicalUrl(pathname: string): string {
  const path = pathname.replace(/\.html$/, "").replace(/\/index$/, "/");
  const clean = path.length > 1 ? path.replace(/\/$/, "") : "/";
  return new URL(clean, SITE_URL).toString();
}
