/*
  "Requests from Caretakers" on the signed-in Player account page: every
  state in both themes, and approving or declining with a switch or keyboard
  in mind (the result is announced and takes focus, because the row that had
  focus is removed).
*/
import { expect, test, type Page } from "@playwright/test";
import * as fx from "../fixtures/api";
import {
  expectNoAxeViolations,
  expectNoHorizontalScroll,
  fakeFirebase,
  offline,
  REFLOW_VIEWPORT,
  signIn,
  useTheme,
  type ApiFixtures,
  type Theme,
} from "./harness";

const REQUESTS = "GET /v1/me/caretaker-requests";
const APPROVE = "POST /v1/me/caretaker-requests/r_test_0001/approve";
const DECLINE = "POST /v1/me/caretaker-requests/r_test_0002/reject";

async function signInAsPlayer(page: Page, api: ApiFixtures) {
  const result = await offline(page, {
    "POST /v1/auth/session": { json: fx.playerSession },
    "GET /v1/me/save": { json: fx.saveWithProgress },
    "GET /v1/me/devices": { json: fx.devicesEmpty },
    "GET /v1/account": { json: fx.playerAccount },
    // Alex's photo, from caretakerRequestsPopulated.
    "GET /v1/avatars/6f1c2d3e-4a5b-4c6d-8e7f-8091a2b3c4d5": fx.avatarPhoto,
    ...api,
  });
  await fakeFirebase(page, { email: fx.PLAYER_EMAIL });
  await signIn(page, "/account", fx.PLAYER_EMAIL);
  await expect(page.locator("#caretaker-requests")).toBeVisible();
  return result;
}

const section = (page: Page) => page.locator("#caretaker-requests");
const rows = (page: Page) => page.locator("#requests-list li");

const STATES = [
  {
    name: "with requests",
    reply: { json: fx.caretakerRequestsPopulated },
    ready: async (page: Page) => {
      await expect(rows(page)).toHaveCount(2);
    },
  },
  {
    name: "with no requests",
    reply: { json: fx.caretakerRequestsEmpty },
    ready: async (page: Page) => {
      await expect(section(page).getByText("No one has asked")).toBeVisible();
    },
  },
  {
    name: "when the API fails",
    reply: { status: 500, json: fx.apiError("internal", "x") },
    ready: async (page: Page) => {
      await expect(page.locator("#requests-status")).toHaveText(
        "Requests from Caretakers couldn't be loaded. Reload the page to try again.",
      );
    },
  },
];

for (const state of STATES) {
  for (const theme of ["light", "dark"] as Theme[]) {
    test(`${state.name} has no WCAG violations in ${theme} theme`, async ({
      page,
    }) => {
      const { unplanned } = await signInAsPlayer(page, {
        [REQUESTS]: state.reply,
      });
      await state.ready(page);
      await useTheme(page, theme);
      await expectNoAxeViolations(page);
      expect(unplanned).toEqual([]);
    });
  }
}

test("reflows at 320px with requests listed", async ({ page }) => {
  await page.setViewportSize(REFLOW_VIEWPORT);
  await signInAsPlayer(page, {
    [REQUESTS]: { json: fx.caretakerRequestsPopulated },
  });
  await expect(rows(page)).toHaveCount(2);
  await expectNoHorizontalScroll(page);
});

test("each button says whose request it answers", async ({ page }) => {
  await signInAsPlayer(page, {
    [REQUESTS]: { json: fx.caretakerRequestsPopulated },
  });
  // A named Caretaker by name; one with no name by their email.
  await expect(
    page.getByRole("button", { name: "Approve Alex" }),
  ).toBeVisible();
  await expect(
    page.getByRole("button", {
      name: "Decline robin.caretaker@example.com",
    }),
  ).toBeVisible();
});

test("approving connects, removes the request and announces it", async ({
  page,
}) => {
  const { unplanned } = await signInAsPlayer(page, {
    [REQUESTS]: { json: fx.caretakerRequestsPopulated },
    [APPROVE]: { json: fx.requestApproved },
  });
  await page.getByRole("button", { name: "Approve Alex" }).click();

  const status = page.locator("#requests-status");
  await expect(status).toHaveText(
    "You're connected with Alex. They can now see your progress.",
  );
  await expect(status).toBeFocused();
  await expect(rows(page)).toHaveCount(1);
  await expectNoAxeViolations(page);
  expect(unplanned).toEqual([]);
});

test("declining the last request leaves the empty message", async ({
  page,
}) => {
  await signInAsPlayer(page, {
    [REQUESTS]: {
      json: { requests: [fx.caretakerRequestsPopulated.requests[1]] },
    },
    [DECLINE]: { json: fx.requestRejected },
  });
  await page
    .getByRole("button", { name: "Decline robin.caretaker@example.com" })
    .click();

  await expect(page.locator("#requests-status")).toHaveText(
    "You declined robin.caretaker@example.com's request. They can't see your progress.",
  );
  await expect(rows(page)).toHaveCount(0);
  await expect(section(page).getByText("No one has asked")).toBeVisible();
});

test("a request answered elsewhere is explained, and the list refreshed", async ({
  page,
}) => {
  await signInAsPlayer(page, {
    [REQUESTS]: { json: fx.caretakerRequestsPopulated },
    [APPROVE]: {
      status: 400,
      json: fx.apiError("invalid_request", "Request is no longer pending."),
    },
  });
  await page.getByRole("button", { name: "Approve Alex" }).click();

  const status = page.locator("#requests-status");
  await expect(status).toHaveText(
    "That request was already answered or withdrawn, so the list has been updated.",
  );
  await expect(status).toBeFocused();
});

test("a failed answer can be tried again", async ({ page }) => {
  await signInAsPlayer(page, {
    [REQUESTS]: { json: fx.caretakerRequestsPopulated },
    [APPROVE]: { status: 500, json: fx.apiError("internal", "x") },
  });
  const approve = page.getByRole("button", { name: "Approve Alex" });
  await approve.click();

  await expect(page.locator("#requests-status")).toHaveText(
    "That didn't go through. Check your internet connection and try again.",
  );
  await expect(approve).toBeEnabled();
  await expect(rows(page)).toHaveCount(2);
});
