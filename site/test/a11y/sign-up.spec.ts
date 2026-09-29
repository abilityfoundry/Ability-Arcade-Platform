/*
  Sign-up, offline: every step and error of the Player and Caretaker sign-up
  pages, with Firebase and the API faked. Each step gets the full WCAG audit,
  since only the first step is visible when the public-page audits load the
  page.
*/
import { expect, test, type Page } from "@playwright/test";
import * as fx from "../fixtures/api";
import {
  REFLOW_VIEWPORT,
  expectNoAxeViolations,
  expectNoHorizontalScroll,
  fakeFirebase,
  offline,
  useTheme,
} from "./harness";

const PASSWORD = "a long enough phrase";

const ROLES = [
  {
    role: "player",
    path: "/player-sign-up",
    button: "Create Player account",
    session: "POST /v1/auth/session",
    sessionJson: fx.playerSession,
    email: fx.PLAYER_EMAIL,
    destination: "/dashboard",
    otherSignIn: {
      href: "/caretaker-account",
      label: "Go to Caretaker sign-in",
    },
  },
  {
    role: "caretaker",
    path: "/caretaker-sign-up",
    button: "Create Caretaker account",
    session: "POST /v1/caretaker/auth/session",
    sessionJson: fx.caretakerSession,
    email: fx.CARETAKER_EMAIL,
    destination: "/caretaker-dashboard",
    otherSignIn: { href: "/account", label: "Go to Player sign-in" },
  },
] as const;

/** Replaces the page sign-up moves on to, so the test ends at the hand-off. */
async function stubDestination(page: Page, path: string) {
  await page.route(`**${path}*`, (route) =>
    route.fulfill({
      status: 200,
      contentType: "text/html",
      body: `<!doctype html><html lang="en"><title>Next</title><main><h1>Signed in</h1></main></html>`,
    }),
  );
}

async function fillDetails(page: Page, email: string, password = PASSWORD) {
  await page.getByLabel("Email", { exact: true }).fill(email);
  await page.getByLabel("Password", { exact: true }).fill(password);
}

for (const r of ROLES) {
  test.describe(r.path, () => {
    test("creates the account: details, check your email, verified, signed in", async ({
      page,
    }) => {
      const { unplanned } = await offline(page, {
        "POST /v1/accounts": {
          status: 201,
          json: { accountId: "account-1", role: r.role },
        },
        [r.session]: { json: r.sessionJson },
      });
      const firebase = await fakeFirebase(page, {
        email: r.email,
        existing: false,
        verified: false,
      });
      await stubDestination(page, r.destination);
      await page.goto(r.path);

      await fillDetails(page, r.email);
      await page.getByRole("button", { name: r.button }).click();

      const heading = page.getByRole("heading", { name: "Check your email" });
      await expect(heading).toBeVisible();
      await expect(heading).toBeFocused();
      await expect(page.locator("#verify-email")).toHaveText(r.email);
      expect(firebase.verificationEmails()).toBe(1);
      await expectNoAxeViolations(page);

      // Not verified yet: says so, and stays on this step.
      await page.getByRole("button", { name: "I've opened the link" }).click();
      const status = page.locator("#sign-up-status");
      await expect(status).toContainText("isn't verified yet");
      await expect(status).toBeFocused();
      await expect(heading).toBeVisible();

      firebase.verify();
      await page.getByRole("button", { name: "I've opened the link" }).click();
      await page.waitForURL(`**${r.destination}*`);
      expect(unplanned).toEqual([]);
    });

    test("picks up where it left off for a signed-in, verified email", async ({
      page,
    }) => {
      const { unplanned } = await offline(page, {
        "POST /v1/accounts": {
          status: 200,
          json: { accountId: "account-1", role: r.role },
        },
        [r.session]: { json: r.sessionJson },
      });
      await fakeFirebase(page, { email: r.email, existing: true });
      await stubDestination(page, r.destination);
      await page.goto(r.path);

      // An email that already has a sign-in, with its password: signs in
      // and finishes setting up rather than refusing.
      await fillDetails(page, r.email);
      await page.getByRole("button", { name: r.button }).click();
      await page.waitForURL(`**${r.destination}*`);
      expect(unplanned).toEqual([]);
    });

    test("says when the email already has an account with another password", async ({
      page,
    }) => {
      await offline(page);
      await fakeFirebase(page, {
        email: r.email,
        existing: true,
        accept: false,
      });
      await page.goto(r.path);
      await fillDetails(page, r.email);
      await page.getByRole("button", { name: r.button }).click();

      const status = page.locator("#sign-up-status");
      await expect(status).toHaveText(
        "This email already has an account, and that password doesn't match it. Sign in instead, or use a different email.",
      );
      await expect(status).toBeFocused();
      await expectNoAxeViolations(page);
    });

    test("explains a short password before sending anything", async ({
      page,
    }) => {
      await offline(page);
      const firebase = await fakeFirebase(page, {
        email: r.email,
        existing: false,
      });
      await page.goto(r.path);
      await fillDetails(page, r.email, "short");
      await page.getByRole("button", { name: r.button }).click();

      await expect(page.locator("#sign-up-status")).toContainText(
        "at least 8 characters",
      );
      await expect(page.getByLabel("Password", { exact: true })).toBeFocused();
      expect(firebase.calls()).toBe(0);
    });

    test("states the password rule before it's typed", async ({ page }) => {
      await offline(page);
      await page.goto(r.path);
      const password = page.getByLabel("Password", { exact: true });
      await expect(password).toHaveAttribute("autocomplete", "new-password");
      await expect(password).toHaveAccessibleDescription(
        "At least 8 characters. A short phrase is easy to remember.",
      );
      await expect(page.getByLabel("Email", { exact: true })).toHaveAttribute(
        "autocomplete",
        "email",
      );
    });

    test("shows the password on request", async ({ page }) => {
      await offline(page);
      await page.goto(r.path);
      const password = page.getByLabel("Password", { exact: true });
      await password.fill(PASSWORD);
      await page.getByLabel("Show password").check();
      await expect(password).toHaveAttribute("type", "text");
    });

    test("an email that's the other account type: says so and links to its sign-in", async ({
      page,
    }) => {
      const { unplanned } = await offline(page, {
        "POST /v1/accounts": {
          status: 409,
          json: fx.apiError("role_conflict", "This is the other account type."),
        },
      });
      await fakeFirebase(page, { email: r.email, existing: true });
      await page.goto(r.path);
      await fillDetails(page, r.email);
      await page.getByRole("button", { name: r.button }).click();

      const link = page.getByRole("link", { name: r.otherSignIn.label });
      await expect(link).toBeVisible();
      await expect(link).toHaveAttribute("href", r.otherSignIn.href);
      await expect(page.locator("#sign-up-status")).toBeFocused();
      await expectNoAxeViolations(page);
      expect(unplanned).toEqual([]);
    });

    test("a failed setup offers Try again", async ({ page }) => {
      await offline(page, {
        "POST /v1/accounts": {
          status: 500,
          json: fx.apiError("internal_error", "x"),
        },
      });
      await fakeFirebase(page, { email: r.email, existing: true });
      await page.goto(r.path);
      await fillDetails(page, r.email);
      await page.getByRole("button", { name: r.button }).click();

      await expect(
        page.getByRole("button", { name: "Try again" }),
      ).toBeVisible();
      await expect(page.locator("#sign-up-status")).toContainText(
        "couldn't be set up",
      );
      await expectNoAxeViolations(page);
    });

    test("check-your-email step: both themes, and no sideways scroll at 320px", async ({
      page,
    }) => {
      await offline(page);
      await fakeFirebase(page, {
        email: r.email,
        existing: false,
        verified: false,
      });
      await page.setViewportSize(REFLOW_VIEWPORT);
      await page.goto(r.path);
      await fillDetails(page, r.email);
      await page.getByRole("button", { name: r.button }).click();
      await expect(
        page.getByRole("heading", { name: "Check your email" }),
      ).toBeVisible();
      await expectNoHorizontalScroll(page);
      for (const theme of ["light", "dark"] as const) {
        await useTheme(page, theme);
        await expectNoAxeViolations(page);
      }
    });
  });
}

test("/sign-up leads to each account type's sign-up", async ({ page }) => {
  await offline(page);
  await page.goto("/sign-up");
  await expect(
    page.getByRole("link", { name: /Create a Player account/ }),
  ).toHaveAttribute("href", "/player-sign-up");
  await expect(
    page.getByRole("link", { name: /Create a Caretaker account/ }),
  ).toHaveAttribute("href", "/caretaker-sign-up");
});
