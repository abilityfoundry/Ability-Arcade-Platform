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
import { SIGNED_IN_ROLE_KEY } from "../../src/config/signed-in-role";
import * as fx from "../fixtures/api";
import { fakeFirebase, offline, signIn } from "./harness";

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

/** Stores a signed-in role before any page script runs, as a return visit would. */
const rememberRole = (page: Page, role: string) =>
  page.addInitScript(
    ([key, value]) => localStorage.setItem(key, value),
    [SIGNED_IN_ROLE_KEY, role],
  );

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

  test("signed-in pages show their role's account links", async ({ page }) => {
    await offline(page);
    await page.goto("/dashboard");
    expect(labels(await linksIn(page, "Account"))).toEqual(
      labels(ACCOUNT_LINKS.player),
    );
    await page.goto("/caretaker-players");
    expect(labels(await linksIn(page, "Account"))).toEqual(
      labels(ACCOUNT_LINKS.caretaker),
    );
  });

  test("public pages show Sign in without scripts", async ({ page }) => {
    await offline(page);
    await page.goto("/games");
    expect(labels(await linksIn(page, "Account"))).toEqual(["Sign in"]);
  });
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
