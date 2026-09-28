/**
 * A required element, typed. Throws at load if the page is missing it, so a
 * renamed id fails loudly on the page that broke rather than later, as a
 * "cannot read properties of null" deep inside an event handler.
 */
export function byId<T extends HTMLElement = HTMLElement>(id: string): T {
  const el = document.getElementById(id);
  if (!el) throw new Error(`Missing #${id} on this page.`);
  return el as T;
}

/** An optional element: null when this page variant doesn't render it. */
export function maybeById<T extends HTMLElement = HTMLElement>(
  id: string,
): T | null {
  return document.getElementById(id) as T | null;
}

/** Visual state of a status banner. "" is neutral. */
export type StatusKind = "" | "ok" | "error";

/** Text for an unknown thrown value: its message, or failing that, itself. */
export function errorMessage(error: unknown): string {
  return (error instanceof Error && error.message) || String(error);
}
