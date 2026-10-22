/*
  The site name is appended to page titles automatically, and the interesting
  case is the one where it must not be: a title that already names the site.
  The last block reads every page's title from source, so a title too long to
  survive a search result fails the build rather than shipping truncated.
*/
import { readdirSync, readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { join } from "node:path";
import { describe, expect, it } from "vitest";
import {
  canonicalUrl,
  pageTitle,
  SITE_NAME,
  TITLE_BUDGET,
} from "../src/lib/seo";

describe("pageTitle", () => {
  it("is the site name alone when there is no page title", () => {
    expect(pageTitle()).toBe(SITE_NAME);
  });

  it("appends the site name when the title does not carry it", () => {
    expect(pageTitle("Games")).toBe("Games — Ability Arcade");
  });

  it("leaves a title that already names the site alone", () => {
    const title = "How Ability Arcade adapts to each player";
    expect(pageTitle(title)).toBe(title);
  });

  it("is idempotent", () => {
    for (const title of ["Games", `Games — ${SITE_NAME}`, SITE_NAME]) {
      expect(pageTitle(pageTitle(title))).toBe(pageTitle(title));
    }
  });
});

describe("canonicalUrl", () => {
  it.each([
    ["/", "https://abilityarcade.com/"],
    ["/index.html", "https://abilityarcade.com/"],
    ["/games", "https://abilityarcade.com/games"],
    ["/games.html", "https://abilityarcade.com/games"],
    ["/games/", "https://abilityarcade.com/games"],
  ])("maps %s to %s", (path, url) => {
    expect(canonicalUrl(path)).toBe(url);
  });
});

describe("page titles fit a search result", () => {
  const dir = fileURLToPath(new URL("../src/pages/", import.meta.url));
  const pages = readdirSync(dir).filter((file) => file.endsWith(".astro"));

  it.each(pages)("%s", (file) => {
    const source = readFileSync(join(dir, file), "utf8");
    const title = /\btitle="([^"]+)"/.exec(source)?.[1];
    const rendered = pageTitle(title);
    expect(
      rendered.length,
      `<title> is ${rendered.length} characters: "${rendered}"`,
    ).toBeLessThanOrEqual(TITLE_BUDGET);
  });
});
