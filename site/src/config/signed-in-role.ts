/**
 * Remembers which role last signed in on this browser, so the header can show
 * that role's account links on pages that don't know who is signed in.
 *
 * The session itself is an HttpOnly cookie that page scripts can't read, and
 * the site is prebuilt, so a public page can't know who is signed in until it
 * asks the API. Waiting for that answer would show "Sign in" first and then
 * swap the header for every signed-in visitor. Instead:
 *
 *   1. Sign-in stores the role here; sign-out removes it.
 *   2. SIGNED_IN_ROLE_INIT_SCRIPT copies it onto <html> before first paint,
 *      and CSS in SiteHeader shows the matching links. No flash.
 *   3. The page's own API call corrects it: signed-in pages forget the role on
 *      a 401 and remember it when they load, the sign-in pages do the same as
 *      people sign in and out, and every other public page asks the API in
 *      src/scripts/site-header.ts.
 *
 * It's a hint for the header only, never a credential: it holds "player" or
 * "caretaker" and nothing else, and no page trusts it for access. The API
 * decides every request from the cookie.
 */
import type { Role } from "./navigation";

/** localStorage key. */
export const SIGNED_IN_ROLE_KEY = "abilityarcade-signed-in-as";

/** Attribute on <html> that SiteHeader's CSS reads. */
export const SIGNED_IN_ROLE_ATTRIBUTE = "data-signed-in-as";

export function isRole(value: unknown): value is Role {
  return value === "player" || value === "caretaker";
}

/**
 * Runs before first paint, so it must stay dependency-free and synchronous.
 * Inlined into <head> by BaseLayout, next to the theme script, for the same
 * reason: a bundled script runs too late to prevent the swap.
 */
export const SIGNED_IN_ROLE_INIT_SCRIPT = `
(function () {
  try {
    var role = localStorage.getItem(${JSON.stringify(SIGNED_IN_ROLE_KEY)});
    if (role === "player" || role === "caretaker") {
      document.documentElement.setAttribute(${JSON.stringify(SIGNED_IN_ROLE_ATTRIBUTE)}, role);
    }
  } catch (e) {
    // Blocked storage: the header shows "Sign in", which is always safe.
  }
})();
`.trim();

/** Shows `role` (or signed out, for null) in every header on the page. */
export function applySignedInRole(role: Role | null): void {
  const root = document.documentElement;
  if (role) root.setAttribute(SIGNED_IN_ROLE_ATTRIBUTE, role);
  else root.removeAttribute(SIGNED_IN_ROLE_ATTRIBUTE);
}

export function readSignedInRole(): Role | null {
  try {
    const value = localStorage.getItem(SIGNED_IN_ROLE_KEY);
    return isRole(value) ? value : null;
  } catch {
    return null;
  }
}

/** Call once the API has confirmed a session for `role`. */
export function rememberSignedInRole(role: Role): void {
  try {
    localStorage.setItem(SIGNED_IN_ROLE_KEY, role);
  } catch {
    // Not persisting only means the next page shows "Sign in" until checked.
  }
  applySignedInRole(role);
}

/**
 * Call when `role` is known to be signed out. Leaves a different role alone,
 * so signing out of (or never signing in to) the Player side doesn't hide a
 * Caretaker who is still signed in.
 */
export function forgetSignedInRole(role: Role): void {
  if (readSignedInRole() !== role) return;
  try {
    localStorage.removeItem(SIGNED_IN_ROLE_KEY);
  } catch {
    // Nothing stored that can be removed.
  }
  applySignedInRole(null);
}
