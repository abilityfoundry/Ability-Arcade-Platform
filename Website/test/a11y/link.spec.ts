/*
  Linking a headset and the Headsets list, offline: every step of the link
  pages for both account types, the way back from sign-in with the code kept,
  and removing a headset. Each state gets the full WCAG audit.
*/
import { expect, test, type Page } from "@playwright/test";
import * as fx from "../fixtures/api";
import {
  REFLOW_VIEWPORT,
  expectNoAxeViolations,
  expectNoHorizontalScroll,
  fakeFirebase,
  offline,
  signIn,
  useTheme,
} from "./harness";

const CODE = fx.HEADSET_CODE;

const ROLES = [
  {
    role: "player",
    path: "/player-link",
    base: "/v1/me",
    signIn: "/account",
    grants: /play as you/,
  },
  {
    role: "caretaker",
    path: "/caretaker-link",
    base: "/v1/caretaker",
    signIn: "/caretaker-account",
    grants: /now or later/,
  },
] as const;

for (const r of ROLES) {
  test.describe(r.path, () => {
    const preview = `GET ${r.base}/device-authorizations/${CODE}`;
    const approve = `POST ${r.base}/device-authorizations/${CODE}/approve`;
    const deny = `POST ${r.base}/device-authorizations/${CODE}/deny`;

    test("with a code from the QR: shows the code, the headset and what it grants; approving links it", async ({
      page,
    }) => {
      const { unplanned } = await offline(page, {
        [preview]: { json: fx.devicePreview },
        [approve]: { json: fx.deviceApproved },
      });
      await page.goto(`${r.path}?code=${CODE.toLowerCase()}`);

      const heading = page.getByRole("heading", { name: "Link this headset?" });
      await expect(heading).toBeVisible();
      await expect(page.locator("#confirm-code")).toHaveText(CODE);
      await expect(page.locator("#confirm-name")).toHaveText("Quest 3");
      await expect(
        page.locator("#link-confirm").getByText(r.grants),
      ).toBeVisible();
      await expectNoAxeViolations(page);

      await page.getByRole("button", { name: "Link this headset" }).click();
      const done = page.getByRole("heading", { name: "Headset linked" });
      await expect(done).toBeVisible();
      await expect(done).toBeFocused();
      await expect(page).toHaveURL(new RegExp(`${r.path}$`));
      await expectNoAxeViolations(page);
      expect(unplanned).toEqual([]);
    });

    test("a typed code, in any case and spacing, is looked up", async ({
      page,
    }) => {
      const { unplanned } = await offline(page, {
        [preview]: { json: fx.devicePreview },
      });
      await page.goto(r.path);
      const field = page.getByLabel("Code shown on the headset");
      await expect(field).toHaveAttribute("autocomplete", "one-time-code");
      await expect(field).toHaveAccessibleDescription(
        "8 letters, like BCDF-GHJK.",
      );
      await field.fill("bcdf ghjk");
      await page.getByRole("button", { name: "Continue" }).click();
      await expect(page.locator("#confirm-code")).toHaveText(CODE);
      expect(unplanned).toEqual([]);
    });

    test("a code that can't be one is explained before any request", async ({
      page,
    }) => {
      const { unplanned } = await offline(page);
      await page.goto(r.path);
      await page.getByLabel("Code shown on the headset").fill("ABC");
      await page.getByRole("button", { name: "Continue" }).click();
      const status = page.locator("#link-status");
      await expect(status).toContainText("8 letters");
      await expect(page.getByLabel("Code shown on the headset")).toBeFocused();
      expect(unplanned).toEqual([]);
    });

    test("declining says the headset won't be linked", async ({ page }) => {
      await offline(page, {
        [preview]: { json: fx.devicePreview },
        [deny]: { json: fx.deviceDenied },
      });
      await page.goto(`${r.path}?code=${CODE}`);
      await page.getByRole("button", { name: "Don't link it" }).click();
      await expect(
        page.getByRole("heading", { name: "Headset not linked" }),
      ).toBeVisible();
    });

    test("an unknown or expired code is explained and focused", async ({
      page,
    }) => {
      await offline(page, {
        [preview]: {
          status: 404,
          json: fx.apiError(
            "not_found",
            "That code doesn’t match a headset waiting to be linked. Check it, or get a new code on the headset.",
          ),
        },
      });
      await page.goto(`${r.path}?code=${CODE}`);
      const status = page.locator("#link-status");
      await expect(status).toContainText("doesn’t match");
      await expect(status).toBeFocused();
      await expect(page.getByLabel("Code shown on the headset")).toHaveValue(
        CODE,
      );
      await expectNoAxeViolations(page);
    });

    test("too many wrong codes: says how long to wait", async ({ page }) => {
      // Registered after offline(), so it takes precedence over its /v1 handler.
      await offline(page);
      await page.route(`**${preview.split(" ")[1]}`, (route) =>
        route.fulfill({
          status: 429,
          contentType: "application/json",
          headers: { "Retry-After": "420" },
          body: JSON.stringify(fx.apiError("rate_limited", "x")),
        }),
      );
      await page.goto(`${r.path}?code=${CODE}`);
      await expect(page.locator("#link-status")).toContainText(
        "Wait 7 minutes",
      );
    });

    test("signed out: offers sign-in and sign-up that come back here with the code", async ({
      page,
    }) => {
      await offline(page, {
        [preview]: {
          status: 401,
          json: fx.apiError("unauthorized", "x"),
        },
      });
      await page.goto(`${r.path}?code=${CODE}`);
      await expect(
        page.getByRole("heading", { name: "Sign in to link a headset" }),
      ).toBeVisible();
      const signInLink = page.locator("#link-sign-in-link");
      await expect(signInLink).toHaveAttribute(
        "href",
        `${r.signIn}?next=${r.path.slice(1)}&code=${CODE}`,
      );
      await expect(page.locator("#link-sign-up-link")).toHaveAttribute(
        "href",
        new RegExp(`\\?next=${r.path.slice(1)}&code=${CODE}$`),
      );
      await expectNoAxeViolations(page);
    });

    test("confirm step: both themes, and no sideways scroll at 320px", async ({
      page,
    }) => {
      await offline(page, { [preview]: { json: fx.devicePreview } });
      await page.setViewportSize(REFLOW_VIEWPORT);
      await page.goto(`${r.path}?code=${CODE}`);
      await expect(page.locator("#confirm-code")).toHaveText(CODE);
      await expectNoHorizontalScroll(page);
      for (const theme of ["light", "dark"] as const) {
        await useTheme(page, theme);
        await expectNoAxeViolations(page);
      }
    });
  });
}

test("/link keeps the QR code's code on both choices", async ({ page }) => {
  await offline(page);
  await page.goto(`/link?code=${CODE.toLowerCase()}`);
  await expect(
    page.getByRole("link", { name: /Link my headset/ }),
  ).toHaveAttribute("href", `/player-link?code=${CODE}`);
  await expect(
    page.getByRole("link", { name: /Link a shared headset/ }),
  ).toHaveAttribute("href", `/caretaker-link?code=${CODE}`);
});

test("signing in from a link page goes straight back to it, with the code", async ({
  page,
}) => {
  await offline(page, {
    "POST /v1/auth/session": { json: fx.playerSession },
    "GET /v1/me/device-authorizations/BCDF-GHJK": { json: fx.devicePreview },
  });
  await fakeFirebase(page, { email: fx.PLAYER_EMAIL });
  await page.goto(`/account?next=player-link&code=${CODE}`);
  await page.getByLabel("Email").fill(fx.PLAYER_EMAIL);
  await page
    .getByLabel("Password", { exact: true })
    .fill("not-a-real-password");
  await page.getByRole("button", { name: "Sign in" }).click();
  await page.waitForURL(`**/player-link?code=${CODE}`);
  await expect(page.locator("#confirm-code")).toHaveText(CODE);
});

/* --- The Headsets list --------------------------------------------------- */

async function playerAccount(page: Page, devices: unknown, extra = {}) {
  const result = await offline(page, {
    "POST /v1/auth/session": { json: fx.playerSession },
    "GET /v1/me/save": { json: fx.saveWithProgress },
    "GET /v1/me/caretaker-requests": { json: fx.caretakerRequestsEmpty },
    "GET /v1/me/devices": { json: devices },
    "GET /v1/account": { json: fx.playerAccount },
    ...extra,
  });
  await fakeFirebase(page, { email: fx.PLAYER_EMAIL });
  await signIn(page, "/account", fx.PLAYER_EMAIL);
  await expect(page.locator("#headsets")).toBeVisible();
  return result;
}

test("Headsets lists each headset with when it was last used", async ({
  page,
}) => {
  const { unplanned } = await playerAccount(page, fx.devicesPopulated);
  const rows = page.locator("#headsets-list li");
  await expect(rows).toHaveCount(2);
  await expect(rows.first()).toContainText("Living room Quest");
  await expect(rows.first()).toContainText("Last used");
  for (const theme of ["light", "dark"] as const) {
    await useTheme(page, theme);
    await expectNoAxeViolations(page);
  }
  expect(unplanned).toEqual([]);
});

test("Headsets with none says how to link one", async ({ page }) => {
  await playerAccount(page, fx.devicesEmpty);
  const empty = page.locator("#headsets-empty");
  await expect(empty).toBeVisible();
  await expect(
    empty.getByRole("link", { name: "abilityarcade.com/link" }),
  ).toHaveAttribute("href", "/player-link");
  await expectNoAxeViolations(page);
});

test("removing a headset asks first, then removes it and says so", async ({
  page,
}) => {
  const { unplanned } = await playerAccount(page, fx.devicesPopulated, {
    "DELETE /v1/me/devices/device-1": { json: { ok: true } },
  });
  await page
    .getByRole("button", { name: "Remove Living room Quest", exact: true })
    .click();

  // Asks in place, with focus on the confirming button.
  const confirm = page.getByRole("button", {
    name: "Remove Living room Quest, confirm",
  });
  await expect(confirm).toBeFocused();
  await expect(
    page.getByText("Remove Living room Quest? It will be signed out."),
  ).toBeVisible();
  await expectNoAxeViolations(page);

  // Keep puts it back.
  await page.getByRole("button", { name: "Keep Living room Quest" }).click();
  const remove = page.getByRole("button", {
    name: "Remove Living room Quest",
    exact: true,
  });
  await expect(remove).toBeFocused();

  await remove.click();
  await page
    .getByRole("button", { name: "Remove Living room Quest, confirm" })
    .click();
  const status = page.locator("#headsets-status");
  await expect(status).toHaveText(
    "Living room Quest was removed and signed out.",
  );
  await expect(status).toBeFocused();
  await expect(page.locator("#headsets-list li")).toHaveCount(1);
  expect(unplanned).toEqual([]);
});
