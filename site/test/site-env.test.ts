/*
  Staging must never be indexed, and production must be. Getting either wrong
  is silent until a search engine acts on it, so every environment's rules are
  pinned here.
*/
import { describe, expect, it } from "vitest";
import {
  searchHeaders,
  siteHeaders,
  isIndexable,
  parseSiteEnv,
  robotsTxt,
  SITE_ENVS,
} from "../src/config/site-env";

const SITE = "https://abilityarcade.com";

describe("parseSiteEnv", () => {
  it("defaults to development, which is never indexed", () => {
    expect(parseSiteEnv(undefined)).toBe("development");
    expect(parseSiteEnv("")).toBe("development");
  });

  it.each(SITE_ENVS)("accepts %s", (env) => {
    expect(parseSiteEnv(env)).toBe(env);
  });

  it("rejects a typo rather than guessing", () => {
    expect(() => parseSiteEnv("prod")).toThrow(/PUBLIC_SITE_ENV/);
  });
});

describe("production", () => {
  it("is indexable, with the sitemap in robots.txt", () => {
    expect(isIndexable("production")).toBe(true);
    expect(robotsTxt("production", SITE)).toContain("Allow: /");
    expect(robotsTxt("production", SITE)).toContain(
      "Sitemap: https://abilityarcade.com/sitemap-index.xml",
    );
  });

  it("adds no noindex header", () => {
    expect(searchHeaders("production")).toEqual({});
    expect(siteHeaders("production")).not.toHaveProperty("X-Robots-Tag");
  });
});

describe.each(["staging", "development"] as const)("%s", (env) => {
  it("is not indexable", () => {
    expect(isIndexable(env)).toBe(false);
  });

  it("disallows every path in robots.txt, with no sitemap", () => {
    expect(robotsTxt(env, SITE)).toBe("User-agent: *\nDisallow: /\n");
  });

  it("sends noindex on every response, alongside the security headers", () => {
    expect(siteHeaders(env)).toMatchObject({
      "X-Robots-Tag": "noindex, nofollow",
      "X-Content-Type-Options": "nosniff",
    });
  });
});
