/*
  The smoke test is the last line of defense after a deploy, so it has to be
  able to fail. Each case here breaks one thing on a fake site and checks that
  exactly the matching check reports it.
*/
import { describe, expect, it } from "vitest";
import { SECURITY_HEADERS } from "../src/config/security";
import {
  runSmokeChecks,
  smokeTest,
  type SmokeTarget,
} from "../scripts/smoke-test";

type Page = {
  status?: number;
  type?: string;
  body?: string;
  headers?: Record<string, string>;
  /** Leaves out the security headers every other fake response carries. */
  withoutSecurityHeaders?: boolean;
};

function site(
  env: "staging" | "production",
  commit: string,
  overrides: Record<string, Page> = {},
) {
  const noindex = env === "staging";
  const pages: Record<string, Page> = {
    "/version.json": {
      type: "application/json",
      body: JSON.stringify({ env, commit, builtAt: "2026-09-28T00:00:00Z" }),
    },
    "/": {
      type: "text/html",
      body: `<html><head><meta name="site-env" content="${env}">${noindex ? '<meta name="robots" content="noindex, nofollow">' : ""}</head><h1 id="intro-heading" data-astro-cid-x>Games you can play with one button.</h1></html>`,
      headers: noindex ? { "x-robots-tag": "noindex, nofollow" } : {},
    },
    "/account": { type: "text/html", body: '<input id="email">' },
    "/v1/me/summary": {
      status: 401,
      type: "application/json",
      body: JSON.stringify({ error: "unauthorized", message: "x" }),
    },
    "/v1/device/revoke": {
      status: 401,
      type: "application/json",
      body: JSON.stringify({ error: "unauthorized", message: "x" }),
    },
    "/v1/smoke-test-unknown-route": {
      status: 404,
      type: "application/json",
      body: JSON.stringify({ error: "not_found", message: "x" }),
    },
    "/.well-known/security.txt": {
      body: `Contact: mailto:info@abilityfoundry.org\nExpires: ${new Date(Date.now() + 86_400_000).toISOString()}\n`,
    },
    "/game/index.html": {
      type: "text/html",
      headers: {
        "cross-origin-embedder-policy": "credentialless",
        "cross-origin-opener-policy": "same-origin",
      },
    },
    "/robots.txt": {
      type: "text/plain",
      body: noindex
        ? "User-agent: *\nDisallow: /\n"
        : "User-agent: *\nAllow: /\n\nSitemap: https://abilityarcade.com/sitemap-index.xml\n",
    },
    ...overrides,
  };
  return async (url: string) => {
    const page = pages[new URL(url).pathname] ?? {
      status: 404,
      type: "text/html",
      body: "<h1>Page not found</h1>",
    };
    return new Response(page.body ?? "", {
      status: page.status ?? 200,
      headers: {
        ...(page.withoutSecurityHeaders ? {} : SECURITY_HEADERS),
        "content-type": page.type ?? "text/plain",
        ...page.headers,
      },
    });
  };
}

const staging: SmokeTarget = {
  base: "https://staging.example",
  env: "staging",
  commit: "abc",
};
const live: SmokeTarget = {
  base: "https://live.example",
  env: "production",
  commit: "abc",
};

const failures = async (
  target: SmokeTarget,
  fetchImpl: ReturnType<typeof site>,
) =>
  (await runSmokeChecks(target, fetchImpl))
    .filter((r) => !r.ok)
    .map((r) => r.name);

describe("smoke test", () => {
  it("passes a healthy staging site", async () => {
    expect(await failures(staging, site("staging", "abc"))).toEqual([]);
  });

  it("fails when something in front of the API blocks a native client's POST", async () => {
    const blocked = site("staging", "abc", {
      "/v1/device/revoke": {
        status: 403,
        type: "text/plain",
        body: "Cross-site POST form submissions are forbidden",
      },
    });
    expect(await failures(staging, blocked)).toEqual([
      "a native client's POST reaches the API",
    ]);
  });

  it("passes a healthy live site", async () => {
    expect(await failures(live, site("production", "abc"))).toEqual([]);
  });

  it("fails when an older build is still answering", async () => {
    expect(await failures(staging, site("staging", "old"))).toEqual([
      "version.json reports this commit and environment",
    ]);
  });

  it("fails when a staging build is deployed to live", async () => {
    const result = await failures(live, site("staging", "abc"));
    expect(result).toContain(
      "version.json reports this commit and environment",
    );
    expect(result).toContain("live is indexable");
  });

  it("fails when staging is visible to search engines", async () => {
    expect(
      await failures(
        staging,
        site("production", "abc", {
          "/version.json": {
            type: "application/json",
            body: JSON.stringify({ env: "staging", commit: "abc" }),
          },
          "/": {
            type: "text/html",
            body: '<meta name="site-env" content="staging"><h1 id="intro-heading" data-astro-cid-x>Games you can play with one button.</h1>',
          },
        }),
      ),
    ).toEqual(["staging is hidden from search engines"]);
  });

  it("fails when /v1 isn't routed to the API", async () => {
    const htmlNotFound = {
      status: 404,
      type: "text/html",
      body: "<h1>Page not found</h1>",
    };
    expect(
      await failures(
        staging,
        site("staging", "abc", {
          "/v1/me/summary": htmlNotFound,
          "/v1/smoke-test-unknown-route": htmlNotFound,
        }),
      ),
    ).toEqual([
      "signed-out API call reaches the API and is refused",
      "unknown API route gets the API's JSON 404",
    ]);
  });

  it("fails when every page 404s but the deploy said it succeeded", async () => {
    const broken = async () =>
      new Response("error code: 1042", { status: 404 });
    expect((await failures(staging, broken)).length).toBeGreaterThanOrEqual(6);
  });

  it("fails when the game loses its isolation headers", async () => {
    expect(
      await failures(
        staging,
        site("staging", "abc", {
          "/game/index.html": { type: "text/html" },
        }),
      ),
    ).toEqual(["game page sends cross-origin isolation headers"]);
  });

  it("fails when the Worker's own responses lose the security headers", async () => {
    expect(
      await failures(
        live,
        site("production", "abc", {
          "/v1/smoke-test-unknown-route": {
            status: 404,
            type: "application/json",
            body: JSON.stringify({ error: "not_found", message: "x" }),
            withoutSecurityHeaders: true,
          },
        }),
      ),
    ).toEqual(["Worker response sends the security headers"]);
  });

  it("fails when security.txt has expired", async () => {
    expect(
      await failures(
        live,
        site("production", "abc", {
          "/.well-known/security.txt": {
            body: "Contact: mailto:info@abilityfoundry.org\nExpires: 2020-01-01T00:00:00Z\n",
          },
        }),
      ),
    ).toEqual(["security.txt names a contact and hasn't expired"]);
  });

  it("fails when analytics appears before it's turned on", async () => {
    expect(
      await failures(
        live,
        site("production", "abc", {
          "/": {
            type: "text/html",
            body: '<meta name="site-env" content="production"><h1 id="intro-heading" data-astro-cid-x>Games you can play with one button.</h1><script src="https://www.googletagmanager.com/gtag/js"></script>',
          },
        }),
      ),
    ).toEqual(["no analytics code is served"]);
  });

  it("reports a network failure as failed checks instead of crashing", async () => {
    const offline = async () => {
      throw new TypeError("fetch failed");
    };
    const results = await runSmokeChecks(staging, offline);
    expect(results.length).toBeGreaterThan(0);
    expect(
      results
        .filter((r) => r.name !== "no analytics code is served")
        .every((r) => !r.ok),
    ).toBe(true);
  });

  it("retries through DNS that isn't resolving yet", async () => {
    let calls = 0;
    const lateDns = async (url: string) => {
      if (new URL(url).pathname === "/version.json") calls++;
      if (calls < 2) throw new TypeError("fetch failed");
      return site("staging", "abc")(url);
    };
    const results = await smokeTest(staging, {
      attempts: 4,
      delayMs: 0,
      fetchImpl: lateDns,
    });
    expect(results.every((r) => r.ok)).toBe(true);
  });

  it("retries until a propagating deploy is ready", async () => {
    let calls = 0;
    const flaky = async (url: string) => {
      if (new URL(url).pathname === "/version.json") calls++;
      return site("staging", calls < 3 ? "old" : "abc")(url);
    };
    const results = await smokeTest(staging, {
      attempts: 5,
      delayMs: 0,
      fetchImpl: flaky,
    });
    expect(results.every((r) => r.ok)).toBe(true);
    expect(calls).toBe(3);
  });
});
