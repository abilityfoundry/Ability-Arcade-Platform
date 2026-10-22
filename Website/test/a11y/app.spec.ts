/*
  Signed-in pages, in every state listed in routes.ts, in both themes.

  Each test proves the intended state rendered (state.ready) before the audit
  runs. Without that, a page that redirects when signed out would be audited
  as whatever page it redirected to, and pass.
*/
import { expect, test } from "@playwright/test";
import { APP_ROUTES } from "../../src/config/routes";
import * as fx from "../fixtures/api";
import {
  expectNoAxeViolations,
  expectNoHorizontalScroll,
  fakeFirebase,
  markSignedIn,
  offline,
  REFLOW_VIEWPORT,
  signIn,
  useTheme,
  type Theme,
} from "./harness";
import { APP_STATES, type AppState } from "./routes";

test("every signed-in page has at least one audited state", () => {
  const covered = new Set(APP_STATES.map((state) => state.route));
  expect(APP_ROUTES.filter((route) => !covered.has(route))).toEqual([]);
});

async function open(page: import("@playwright/test").Page, state: AppState) {
  const offlineResult = await offline(page, state.api);
  await state.setup?.(page);
  if (state.caretaker) {
    await fakeFirebase(page, { email: fx.CARETAKER_EMAIL });
    await signIn(page, "/caretaker-account", fx.CARETAKER_EMAIL);
  } else {
    await markSignedIn(page, "player");
  }
  await page.goto(state.route);
  await state.ready(page);
  await expect(page).toHaveURL(new RegExp(`${state.route}$`));
  return offlineResult;
}

for (const state of APP_STATES) {
  for (const theme of ["light", "dark"] as Theme[]) {
    test(`${state.route} ${state.name} has no WCAG violations in ${theme} theme`, async ({
      page,
    }) => {
      const { unplanned } = await open(page, state);
      await useTheme(page, theme);
      await expect(page.locator("h1")).toHaveCount(1);
      await expectNoAxeViolations(page);
      expect(unplanned).toEqual([]);
    });
  }

  test(`${state.route} ${state.name} reflows at 320px`, async ({ page }) => {
    await page.setViewportSize(REFLOW_VIEWPORT);
    await open(page, state);
    await expectNoHorizontalScroll(page);
  });
}

test("a signed-out visit to a Player page goes to sign-in, not the page", async ({
  page,
}) => {
  await offline(page, {
    "GET /v1/me/summary": {
      status: 401,
      json: fx.apiError("unauthorized", "x"),
    },
    "GET /v1/me/save": { status: 401, json: fx.apiError("unauthorized", "x") },
  });
  await page.goto("/dashboard");
  await expect(page).toHaveURL(/\/account\?next=dashboard$/);
});
