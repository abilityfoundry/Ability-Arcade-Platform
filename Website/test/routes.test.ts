/*
  Every page must be audited for accessibility by something.

  Pages are discovered from src/pages/ and compared against the three lists in
  src/config/routes.ts. A new page that is in none of them fails here, rather
  than shipping without ever being audited. A listed route whose page was
  deleted fails too, so the lists can't collect dead entries.

  Only `.astro` and `.md` files are pages. `.ts` files in src/pages/ are
  endpoints (the /v1 proxy) and are excluded by rule, not by listing.
*/
import { readdirSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { relative, sep } from "node:path";
import { describe, expect, it } from "vitest";
import {
  APP_ROUTES,
  PUBLIC_ROUTES,
  SEPARATELY_AUDITED_ROUTES,
  toRoute,
} from "../src/config/routes";

const PAGES_DIR = fileURLToPath(new URL("../src/pages/", import.meta.url));
const PAGE_EXTENSIONS = /\.(astro|md)$/;

function pageRoutes(): string[] {
  return readdirSync(PAGES_DIR, { recursive: true, encoding: "utf8" })
    .filter((file) => PAGE_EXTENSIONS.test(file))
    .map((file) =>
      toRoute(
        relative(".", file).split(sep).join("/").replace(PAGE_EXTENSIONS, ""),
      ),
    )
    .sort();
}

const listed = [...PUBLIC_ROUTES, ...APP_ROUTES, ...SEPARATELY_AUDITED_ROUTES];

describe("route coverage", () => {
  it("lists every page in src/pages/ for an accessibility audit", () => {
    const unlisted = pageRoutes().filter(
      (route) => !listed.includes(route as never),
    );
    expect(
      unlisted,
      "add these to PUBLIC_ROUTES, APP_ROUTES or SEPARATELY_AUDITED_ROUTES in src/config/routes.ts",
    ).toEqual([]);
  });

  it("lists only pages that exist", () => {
    const pages = new Set(pageRoutes());
    const missing = listed.filter((route) => !pages.has(route));
    expect(missing, "remove these from src/config/routes.ts").toEqual([]);
  });

  it("lists each page exactly once", () => {
    expect(new Set(listed).size).toBe(listed.length);
  });

  it("treats endpoint files as endpoints, not pages", () => {
    expect(pageRoutes().some((route) => route.startsWith("/v1"))).toBe(false);
  });
});
