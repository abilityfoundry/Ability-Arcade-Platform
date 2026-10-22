/*
  "What your players need" on the Caretaker's Your players page: marking a
  request done, a request that changed elsewhere, and what each row says.
  The page's audited states are in routes.ts.
*/
import { expect, test, type Page } from "@playwright/test";
import * as fx from "../fixtures/api";
import {
  expectNoAxeViolations,
  fakeFirebase,
  offline,
  signIn,
} from "./harness";

const FIRST = fx.caretakerTasksPopulated.tasks[0];
const DONE = `POST /v1/caretaker/players/${FIRST.playerId}/tasks/${FIRST.taskId}/done`;

async function openPage(
  page: Page,
  api: Record<string, { status?: number; json: unknown }>,
) {
  const result = await offline(page, {
    "POST /v1/caretaker/auth/session": { json: fx.caretakerSession },
    "GET /v1/caretaker/devices": { json: fx.devicesEmpty },
    "GET /v1/account": { json: fx.caretakerAccount },
    "GET /v1/caretaker/players": { json: fx.playersPopulated },
    "GET /v1/caretaker/tasks": { json: fx.caretakerTasksPopulated },
    ...api,
  });
  await fakeFirebase(page, { email: fx.CARETAKER_EMAIL });
  await signIn(page, "/caretaker-account", fx.CARETAKER_EMAIL);
  await page.goto("/caretaker-players");
  await expect(page.locator("#tasks-list li")).toHaveCount(2);
  return result;
}

test("each request says who, what, where it came from and when, and never that it was seen", async ({
  page,
}) => {
  await openPage(page, {});
  const first = page.locator("#tasks-list li").first();
  await expect(first).toContainText("Sam: I'm thirsty");
  await expect(first).toContainText("Food and drink · Sent from the headset");
  await expect(first).toContainText("Cold water, please");
  await expect(page.locator("#tasks-list li").nth(1)).toContainText(
    "Set by you",
  );
  await expect(page.locator("#tasks")).not.toContainText(/seen|read/i);
});

test("Done removes the request, says so, and moves focus to the result", async ({
  page,
}) => {
  const { unplanned } = await openPage(page, { [DONE]: { json: fx.taskDone } });
  await page.getByRole("button", { name: "Done: Sam, I'm thirsty" }).click();
  const status = page.locator("#tasks-status");
  await expect(status).toHaveText("Marked done: Sam, I'm thirsty.");
  await expect(status).toBeFocused();
  await expect(page.locator("#tasks-list li")).toHaveCount(1);
  await expectNoAxeViolations(page);
  expect(unplanned).toEqual([]);
});

test("a request that changed elsewhere is explained, and the list is reloaded", async ({
  page,
}) => {
  let listCalls = 0;
  await openPage(page, {
    [DONE]: { status: 409, json: fx.apiError("stale", "x") },
  });
  page.on("request", (r) => {
    if (r.url().includes("/v1/caretaker/tasks")) listCalls++;
  });
  await page.getByRole("button", { name: "Done: Sam, I'm thirsty" }).click();
  await expect(page.locator("#tasks-status")).toContainText(
    "changed while you were looking",
  );
  await expect(page.locator("#tasks-status")).toBeFocused();
  expect(listCalls).toBeGreaterThan(0);
});
