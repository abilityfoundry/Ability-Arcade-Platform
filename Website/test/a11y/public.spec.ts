/*
  Public pages, signed out, in both themes: every WCAG 2.x A/AA axe rule
  (including 2.2, which pa11y can't run) and reflow at 320px.

  The account pages call the API to check for a session, so they get a 401 -
  the signed-out state a first-time visitor sees.
*/
import { expect, test } from "@playwright/test";
import {
  PUBLIC_ROUTES,
  SEPARATELY_AUDITED_ROUTES,
} from "../../src/config/routes";
import * as fx from "../fixtures/api";
import {
  expectNoAxeViolations,
  expectNoHorizontalScroll,
  offline,
  REFLOW_VIEWPORT,
  useTheme,
  type Theme,
} from "./harness";

const signedOut = {
  "GET /v1/me/save": { status: 401, json: fx.apiError("unauthorized", "x") },
};

const PAGES = [...PUBLIC_ROUTES, ...SEPARATELY_AUDITED_ROUTES].map((route) =>
  route === "/404" ? "/404.html" : route,
);

for (const path of PAGES) {
  for (const theme of ["light", "dark"] as Theme[]) {
    test(`${path} has no WCAG violations in ${theme} theme`, async ({
      page,
    }) => {
      const { unplanned } = await offline(page, signedOut);
      await page.goto(path);
      await useTheme(page, theme);
      await expect(page.locator("h1")).toHaveCount(1);
      await expectNoAxeViolations(page);
      expect(unplanned).toEqual([]);
    });
  }

  test(`${path} reflows at 320px without sideways scrolling`, async ({
    page,
  }) => {
    await page.setViewportSize(REFLOW_VIEWPORT);
    await offline(page, signedOut);
    await page.goto(path);
    await expectNoHorizontalScroll(page);
  });
}
