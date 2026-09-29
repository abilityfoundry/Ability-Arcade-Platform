/*
  The site header: the same primary links on every page, and account links
  that follow who is signed in rather than which page is open. See
  src/config/navigation.ts and src/config/signed-in-role.ts.
*/
import { expect, test, type Page } from "@playwright/test";
import { ACCOUNT_LINKS, PRIMARY_LINKS } from "../../src/config/navigation";
import {
  APP_ROUTES,
  PUBLIC_ROUTES,
  SEPARATELY_AUDITED_ROUTES,
} from "../../src/config/routes";
import {
  SIGNED_IN_ROLE_KEY,
  signedInFlagKey,
} from "../../src/config/signed-in-role";
import * as fx from "../fixtures/api";
import { fakeFirebase, markSignedIn, offline, signIn } from "./harness";

const unauthorized = { status: 401, json: fx.apiError("unauthorized", "x") };

const linksIn = (page: Page, label: string) =>
  page
    .locator(`nav[aria-label="${label}"] a:visible`)
    .evaluateAll((links: HTMLAnchorElement[]) =>
      links.map((a) => ({
        href: a.getAttribute("href"),
        label: a.textContent?.trim(),
      })),
    );

const labels = (links: readonly { label: string }[]) =>
  links.map((link) => link.label);

/** Marks a role signed in before any page script runs, as a return visit would. */
const rememberRole = (page: Page, role: "player" | "caretaker") =>
  markSignedIn(page, role);

test.describe("in the built HTML", () => {
  // Scripts off: this is the header exactly as built, before any redirect.
  test.use({ javaScriptEnabled: false });

  const pages = [
    ...PUBLIC_ROUTES,
    ...APP_ROUTES,
    ...SEPARATELY_AUDITED_ROUTES,
  ].map((route) => (route === "/404" ? "/404.html" : route));

  for (const path of pages) {
    test(`${path} has the same primary links as every page`, async ({
      page,
    }) => {
      await offline(page);
      await page.goto(path);
      expect(await linksIn(page, "Primary")).toEqual(
        PRIMARY_LINKS.map(({ href, label }) => ({ href, label })),
      );
    });
  }

  // No page knows at build time who is signed in, signed-in pages included:
  // a signed-out visitor can be looking at one.
  for (const path of ["/games", "/play", "/dashboard", "/caretaker-players"]) {
    test(`${path} shows only Sign in until someone is known to be signed in`, async ({
      page,
    }) => {
      await offline(page);
      await page.goto(path);
      expect(labels(await linksIn(page, "Account"))).toEqual(["Sign in"]);
    });
  }
});

test("a signed-out visitor sees Sign in and the API isn't asked", async ({
  page,
}) => {
  const { unplanned } = await offline(page);
  await page.goto("/games");
  expect(labels(await linksIn(page, "Account"))).toEqual(["Sign in"]);
  expect(unplanned).toEqual([]);
});

test("a returning Player sees their links while the session holds", async ({
  page,
}) => {
  await rememberRole(page, "player");
  await offline(page, { "GET /v1/me/summary": { json: fx.summaryPopulated } });
  await page.goto("/games");
  expect(labels(await linksIn(page, "Account"))).toEqual(
    labels(ACCOUNT_LINKS.player),
  );
});

test("an ended session falls back to Sign in", async ({ page }) => {
  await rememberRole(page, "player");
  await offline(page, { "GET /v1/me/summary": unauthorized });
  await page.goto("/games");
  await expect(page.locator('nav[aria-label="Account"] a:visible')).toHaveText([
    "Sign in",
  ]);
  expect(
    await page.evaluate((key) => localStorage.getItem(key), SIGNED_IN_ROLE_KEY),
  ).toBeNull();
});

test("a server error keeps the last known links", async ({ page }) => {
  await rememberRole(page, "caretaker");
  const response = page.waitForResponse("**/v1/caretaker/players");
  await offline(page, {
    "GET /v1/caretaker/players": {
      status: 500,
      json: fx.apiError("internal", "x"),
    },
  });
  await page.goto("/games");
  await response;
  expect(labels(await linksIn(page, "Account"))).toEqual(
    labels(ACCOUNT_LINKS.caretaker),
  );
});

test("signing in updates the header without a reload", async ({ page }) => {
  await offline(page, {
    "POST /v1/caretaker/auth/session": { json: fx.caretakerSession },
  });
  await fakeFirebase(page, { email: fx.CARETAKER_EMAIL });
  await page.goto("/caretaker-account");
  expect(labels(await linksIn(page, "Account"))).toEqual(["Sign in"]);
  await signIn(page, "/caretaker-account", fx.CARETAKER_EMAIL);
  await expect(page.locator('nav[aria-label="Account"] a:visible')).toHaveText(
    labels(ACCOUNT_LINKS.caretaker),
  );
});

test("Sign in is marked current on a sign-in page", async ({ page }) => {
  await offline(page, { "GET /v1/me/save": unauthorized });
  await page.goto("/account");
  await expect(
    page.locator('nav[aria-label="Account"] a:visible'),
  ).toHaveAttribute("aria-current", "true");
});

test("header links keep their size when they become the current page", async ({
  page,
}) => {
  // The current link is bold. If bold text resized it, the header would
  // shift on every page change.
  await offline(page);
  const widths = new Map<string, Set<number>>();
  for (const path of ["/", "/games", "/sign-in"]) {
    await page.goto(path);
    const measured = await page
      .locator("header nav a:visible")
      .evaluateAll((links) =>
        links.map((a) => [
          a.textContent?.trim() ?? "",
          a.getBoundingClientRect().width,
        ]),
      );
    for (const [label, width] of measured as [string, number][]) {
      if (!widths.has(label)) widths.set(label, new Set());
      widths.get(label)?.add(Math.round(width * 10) / 10);
    }
  }
  for (const [label, sizes] of widths) {
    expect([...sizes], `${label} changes width`).toHaveLength(1);
  }
});

test("the current page is marked by more than color, without changing weight", async ({
  page,
}) => {
  await offline(page);
  await page.goto("/games");
  const style = (name: string) =>
    page
      .locator('nav[aria-label="Primary"]')
      .getByRole("link", { name })
      .evaluate((a) => {
        const s = getComputedStyle(a);
        return {
          weight: s.fontWeight,
          bar: s.boxShadow,
          underline: s.textDecorationLine,
        };
      });
  const current = await style("Games");
  const other = await style("Play");
  expect(current.weight).toBe(other.weight);
  expect(current.bar).toMatch(/inset/);
  expect(other.bar).toBe("none");

  // Windows High Contrast drops fills and shadows: an underline stands in.
  await page.emulateMedia({ forcedColors: "active" });
  expect((await style("Games")).underline).toBe("underline");
  expect((await style("Play")).underline).toBe("none");
});

test.describe("on a signed-in page", () => {
  test("a signed-out visitor sees Sign in, then goes to sign in", async ({
    page,
  }) => {
    await offline(page, { "GET /v1/me/save": unauthorized });
    await page.goto("/play");
    await expect(page).toHaveURL(/\/account\?next=play$/);
    await expect(
      page.locator('nav[aria-label="Account"] a:visible'),
    ).toHaveText(["Sign in"]);
  });

  test("a signed-out visitor is sent to sign in before the page draws or calls the API", async ({
    page,
  }) => {
    const apiCalls: string[] = [];
    page.on("request", (request) => {
      if (new URL(request.url()).pathname.startsWith("/v1/")) {
        apiCalls.push(request.url());
      }
    });
    const { unplanned } = await offline(page);
    await page.goto("/play");
    await expect(page).toHaveURL(/\/account\?next=play$/);
    expect(apiCalls).toEqual([]);
    expect(unplanned).toEqual([]);
  });

  test("a Caretaker who isn't also a Player is sent to Player sign-in", async ({
    page,
  }) => {
    await markSignedIn(page, "caretaker");
    await offline(page);
    await page.goto("/play");
    await expect(page).toHaveURL(/\/account\?next=play$/);
  });

  test("a stale signed-in role is forgotten on a 401", async ({ page }) => {
    await rememberRole(page, "player");
    await offline(page, { "GET /v1/me/summary": unauthorized });
    await page.goto("/dashboard");
    await expect(page).toHaveURL(/\/account\?next=dashboard$/);
    for (const key of [SIGNED_IN_ROLE_KEY, signedInFlagKey("player")]) {
      await expect
        .poll(() => page.evaluate((k) => localStorage.getItem(k), key), {
          message: key,
        })
        .toBeNull();
    }
  });

  test("a signed-out visitor is sent to sign in every time, not told cookies are blocked", async ({
    page,
  }) => {
    await offline(page, { "GET /v1/me/save": unauthorized });
    for (let visit = 0; visit < 3; visit++) {
      await page.goto("/play");
      await expect(page).toHaveURL(/\/account\?next=play$/);
    }
  });

  test("a sign-in that doesn't stick explains itself instead of looping", async ({
    page,
  }) => {
    await markSignedIn(page, "player");
    await offline(page, { "GET /v1/me/save": unauthorized });
    // What /account does after a successful sign-in, just before returning.
    // Set from a page with no sign-in script, which would otherwise react to
    // there being no Firebase user here.
    await page.goto("/games");
    await page.evaluate(() =>
      sessionStorage.setItem("xogo-returning-from-sign-in", "play"),
    );
    await page.goto("/play");
    await expect(page).toHaveURL(/\/play$/);
    await expect(page.locator("#play-status")).toContainText(
      "this browser isn't keeping you signed in",
    );
  });
});
