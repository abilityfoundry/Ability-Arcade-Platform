/**
 * Remembers which role last signed in on this browser, so the header can show
 * that role's account links on pages that don't know who is signed in.
 *
 * The session itself is an HttpOnly cookie that page scripts can't read, and
 * the site is prebuilt, so a public page can't know who is signed in until it
 * asks the API. Waiting for that answer would show "Sign in" first and then
 * swap the header for every signed-in visitor. Instead:
 *
 *   1. Sign-in stores the role here; sign-out removes it. Each role has its
 *      own flag (one person can be both), and the header shows the role
 *      signed in most recently. Signed-in pages also check their role's flag
 *      before first paint (signInGateScript).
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

const ROLES: readonly Role[] = ["player", "caretaker"];

/** localStorage key: the role signed in most recently, which the header shows. */
export const SIGNED_IN_ROLE_KEY = "abilityarcade-signed-in-as";

/**
 * localStorage key per role: "1" while that role is signed in on this
 * browser. Separate from SIGNED_IN_ROLE_KEY because one person can be signed
 * in as both, and each role's pages check for their own role.
 */
export function signedInFlagKey(role: Role): string {
  return `abilityarcade-signed-in:${role}`;
}

/** Attribute on <html> that SiteHeader's CSS reads. */
export const SIGNED_IN_ROLE_ATTRIBUTE = "data-signed-in-as";

function isRole(value: unknown): value is Role {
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

/**
 * For a signed-in page: before anything is drawn, sends a visitor who isn't
 * signed in as `role` on this browser straight to `signInHref`. Without it the
 * page renders, asks the API, gets a 401 and only then redirects, so a
 * signed-out visitor sees the page flash up and be replaced.
 *
 * The page is hidden while the redirect starts, so none of it is painted.
 * This decides what to show, not who may see data: the API still refuses
 * every request without a valid session. When storage is blocked it does
 * nothing, and the page's own API check redirects instead.
 */
export function signInGateScript(role: Role, signInHref: string): string {
  return `
(function () {
  try {
    if (localStorage.getItem(${JSON.stringify(signedInFlagKey(role))}) !== "1") {
      document.documentElement.style.visibility = "hidden";
      location.replace(${JSON.stringify(signInHref)});
    }
  } catch (e) {
    // Blocked storage: can't tell, so the page's own check decides.
  }
})();
`.trim();
}

/** Shows `role` (or signed out, for null) in every header on the page. */
export function applySignedInRole(role: Role | null): void {
  const root = document.documentElement;
  if (role) root.setAttribute(SIGNED_IN_ROLE_ATTRIBUTE, role);
  else root.removeAttribute(SIGNED_IN_ROLE_ATTRIBUTE);
}

/** The role the header shows: the one signed in most recently. */
export function readSignedInRole(): Role | null {
  try {
    const value = localStorage.getItem(SIGNED_IN_ROLE_KEY);
    return isRole(value) ? value : null;
  } catch {
    return null;
  }
}

function isSignedInAs(role: Role): boolean {
  try {
    return localStorage.getItem(signedInFlagKey(role)) === "1";
  } catch {
    return false;
  }
}

/** Call once the API has confirmed a session for `role`. */
export function rememberSignedInRole(role: Role): void {
  try {
    localStorage.setItem(signedInFlagKey(role), "1");
    localStorage.setItem(SIGNED_IN_ROLE_KEY, role);
  } catch {
    // Not persisting only means the next page checks with the API instead.
  }
  applySignedInRole(role);
}

/**
 * Call when `role` is known to be signed out. Another role that is still
 * signed in stays signed in, and the header switches to it.
 */
export function forgetSignedInRole(role: Role): void {
  const other = ROLES.find((r) => r !== role && isSignedInAs(r)) ?? null;
  try {
    localStorage.removeItem(signedInFlagKey(role));
    if (readSignedInRole() === role) {
      if (other) localStorage.setItem(SIGNED_IN_ROLE_KEY, other);
      else localStorage.removeItem(SIGNED_IN_ROLE_KEY);
    }
  } catch {
    // Nothing stored that can be removed.
  }
  applySignedInRole(readSignedInRole());
}

/** True for a localStorage key this module owns, for cross-tab updates. */
export function isSignedInStorageKey(key: string | null): boolean {
  return (
    key === SIGNED_IN_ROLE_KEY ||
    ROLES.some((role) => key === signedInFlagKey(role))
  );
}
