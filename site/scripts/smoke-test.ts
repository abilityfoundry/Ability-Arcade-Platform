/*
  Post-deploy smoke test. Runs in CI right after `wrangler deploy`, against the
  real address, and fails the deploy job if the site that answers isn't the
  one that was just built and configured correctly.

    node scripts/smoke-test.ts --base https://staging.abilityarcade.com \
      --env staging --commit <git sha>

  A deploy can report success while serving nothing useful (a missing
  compatibility flag makes every page 404), so this checks responses, not
  exit codes. It does NOT prove sign-in works: an unauthenticated API call is
  rejected before the API reads its secrets. The staging sign-in check in
  documentation/README-Hosting.md covers that.

  The checks are exported and take a fetch function, so test/smoke-test.test.ts
  can prove each one fails when it should, without a network.
*/
import { parseArgs } from "node:util";
import { SECURITY_HEADERS } from "../src/config/security.ts";

export interface SmokeTarget {
  /** Origin to test, e.g. https://staging.abilityarcade.com */
  base: string;
  env: "staging" | "production";
  /** The commit CI just built; /version.json must report it. */
  commit: string;
  /** True only once analytics is deliberately turned on for production. */
  analytics?: boolean;
}

export interface CheckResult {
  name: string;
  ok: boolean;
  detail: string;
}

type Fetch = (url: string, init?: RequestInit) => Promise<Response>;

/*
  The home page's heading, found by its id rather than its wording, so a copy
  edit doesn't fail a deploy. Its presence proves the real home page rendered,
  not an error page that happens to return 200.
*/
const HOME_HEADING = '<h1 id="intro-heading"';

/**
 * Fetches a URL. A network failure (DNS not yet resolving for a new domain,
 * a connection reset mid-deploy) becomes a status-0 response, so it fails
 * that check and the run is retried, instead of crashing the smoke test.
 */
async function text(fetchImpl: Fetch, url: string, init: RequestInit = {}) {
  try {
    const response = await fetchImpl(url, { ...init, redirect: "manual" });
    return { response, body: await response.text() };
  } catch (error) {
    const reason =
      error instanceof Error ? (error.cause ?? error.message) : error;
    return {
      response: new Response(null, {
        status: 599,
        statusText: "network error",
      }),
      body: `network error: ${String(reason)}`,
    };
  }
}

function json(body: string): Record<string, unknown> | undefined {
  try {
    const value: unknown = JSON.parse(body);
    return typeof value === "object" && value !== null
      ? (value as Record<string, unknown>)
      : undefined;
  } catch {
    return undefined;
  }
}

const isJson = (response: Response) =>
  (response.headers.get("content-type") ?? "").includes("application/json");

export async function runSmokeChecks(
  target: SmokeTarget,
  fetchImpl: Fetch = fetch,
): Promise<CheckResult[]> {
  const url = (path: string) => new URL(path, target.base).toString();
  const results: CheckResult[] = [];
  const check = (name: string, ok: boolean, detail: string) =>
    results.push({ name, ok, detail });

  // 1. The build that answers is the one CI just made, for this environment.
  {
    const { response, body } = await text(fetchImpl, url("/version.json"));
    const version = json(body);
    check(
      "version.json reports this commit and environment",
      response.status === 200 &&
        version?.commit === target.commit &&
        version?.env === target.env,
      `status ${response.status}, body ${body.slice(0, 200)}`,
    );
  }

  // 2. Pages render real content, not just a 200.
  const home = await text(fetchImpl, url("/"));
  check(
    "home page renders",
    home.response.status === 200 &&
      (home.response.headers.get("content-type") ?? "").includes("text/html") &&
      home.body.includes(HOME_HEADING) &&
      home.body.includes(`<meta name="site-env" content="${target.env}">`),
    `status ${home.response.status}`,
  );

  const account = await text(fetchImpl, url("/account"));
  check(
    "account page renders its sign-in form",
    account.response.status === 200 && account.body.includes('id="email"'),
    `status ${account.response.status}`,
  );

  // 3. /v1 reaches the API. A 401 with the API's own JSON proves the proxy
  //    and its service binding; the site's HTML 404 would mean /v1 isn't
  //    routed.
  {
    const { response, body } = await text(fetchImpl, url("/v1/me/summary"));
    check(
      "signed-out API call reaches the API and is refused",
      response.status === 401 &&
        isJson(response) &&
        json(body)?.error === "unauthorized",
      `status ${response.status}, body ${body.slice(0, 200)}`,
    );
  }
  const unknownApi = await text(fetchImpl, url("/v1/smoke-test-unknown-route"));
  {
    const { response, body } = unknownApi;
    check(
      "unknown API route gets the API's JSON 404",
      response.status === 404 &&
        isJson(response) &&
        json(body)?.error === "not_found",
      `status ${response.status}, body ${body.slice(0, 200)}`,
    );
  }

  // A POST as the headset and the companion app send it (no Origin, no body,
  // no Content-Type) must reach the API and get its JSON 401. Anything in
  // front of the API that treats it as a cross-site form would lock native
  // clients out of every POST.
  {
    const { response, body } = await text(fetchImpl, url("/v1/device/revoke"), {
      method: "POST",
    });
    check(
      "a native client's POST reaches the API",
      response.status === 401 &&
        isJson(response) &&
        json(body)?.error === "unauthorized",
      `status ${response.status}, body ${body.slice(0, 200)}`,
    );
  }

  // 4. The game page keeps the isolation headers Unity's WebGL build needs.
  {
    const { response } = await text(fetchImpl, url("/game/index.html"));
    check(
      "game page sends cross-origin isolation headers",
      response.headers.get("cross-origin-embedder-policy") ===
        "credentialless" &&
        response.headers.get("cross-origin-opener-policy") === "same-origin",
      `COEP ${response.headers.get("cross-origin-embedder-policy")}, COOP ${response.headers.get("cross-origin-opener-policy")}`,
    );
  }

  // 5. Search visibility matches the environment.
  const robotsHeader = home.response.headers.get("x-robots-tag") ?? "";
  const robots = await text(fetchImpl, url("/robots.txt"));
  if (target.env === "production") {
    check(
      "live is indexable",
      !robotsHeader.includes("noindex") &&
        !home.body.includes('name="robots" content="noindex') &&
        robots.body.includes("Sitemap:"),
      `X-Robots-Tag "${robotsHeader}", robots.txt ${robots.body.slice(0, 80)}`,
    );
  } else {
    check(
      "staging is hidden from search engines",
      robotsHeader.includes("noindex") &&
        home.body.includes('name="robots" content="noindex') &&
        robots.body.includes("Disallow: /"),
      `X-Robots-Tag "${robotsHeader}", robots.txt ${robots.body.slice(0, 80)}`,
    );
  }

  // 6. Security headers on a file served as it is (the home page) and on a
  //    response the Worker makes (the /v1 404). They come from different
  //    places, _headers and middleware, so each is checked.
  for (const [label, response] of [
    ["home page", home.response],
    ["Worker response", unknownApi.response],
  ] as const) {
    const missing = Object.entries(SECURITY_HEADERS)
      .filter(([name, value]) => response.headers.get(name) !== value)
      .map(([name]) => name);
    check(
      `${label} sends the security headers`,
      missing.length === 0,
      `missing or different: ${missing.join(", ") || "none"}`,
    );
  }

  // 7. security.txt is there and hasn't expired.
  {
    const { response, body } = await text(
      fetchImpl,
      url("/.well-known/security.txt"),
    );
    const expires = Date.parse(/^Expires: (.+)$/m.exec(body)?.[1] ?? "");
    check(
      "security.txt names a contact and hasn't expired",
      response.status === 200 &&
        /^Contact: \S+/m.test(body) &&
        expires > Date.now(),
      `status ${response.status}, body ${body.slice(0, 120)}`,
    );
  }

  // 8. No analytics until it is deliberately turned on.
  if (!target.analytics) {
    check(
      "no analytics code is served",
      !home.body.includes("googletagmanager.com"),
      "home page references googletagmanager.com",
    );
  }

  return results;
}

/**
 * Runs the checks until they all pass or the attempts run out. A fresh deploy
 * can take a few seconds to reach every edge location, during which the old
 * build still answers.
 */
export async function smokeTest(
  target: SmokeTarget,
  { attempts = 12, delayMs = 10_000, fetchImpl = fetch as Fetch } = {},
): Promise<CheckResult[]> {
  let results: CheckResult[] = [];
  for (let attempt = 1; attempt <= attempts; attempt++) {
    results = await runSmokeChecks(target, fetchImpl);
    if (results.every((result) => result.ok)) return results;
    if (attempt < attempts) {
      console.log(`Attempt ${attempt}: not ready yet, retrying.`);
      await new Promise((resolve) => setTimeout(resolve, delayMs));
    }
  }
  return results;
}

async function main() {
  const { values } = parseArgs({
    options: {
      base: { type: "string" },
      env: { type: "string" },
      commit: { type: "string" },
      analytics: { type: "boolean", default: false },
    },
  });
  if (
    !values.base ||
    !values.commit ||
    (values.env !== "staging" && values.env !== "production")
  ) {
    console.error(
      "Usage: node scripts/smoke-test.ts --base <origin> --env staging|production --commit <sha>",
    );
    process.exit(2);
  }

  const results = await smokeTest({
    base: values.base,
    env: values.env,
    commit: values.commit,
    analytics: values.analytics,
  });
  for (const result of results) {
    console.log(`${result.ok ? "PASS" : "FAIL"}  ${result.name}`);
    if (!result.ok) console.log(`      ${result.detail}`);
  }
  if (!results.every((result) => result.ok)) {
    console.error(
      "\nSmoke test failed. Roll back in the Cloudflare dashboard (Worker → Deployments) if the site is broken.",
    );
    process.exit(1);
  }
}

if (
  process.argv[1] &&
  import.meta.url.endsWith(process.argv[1].replace(/\\/g, "/"))
) {
  await main();
}
