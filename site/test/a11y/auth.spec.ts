/*
  Sign-in forms: WCAG 3.3.8 Accessible Authentication and 3.3.1 Error
  Identification, which axe can't judge on its own.
*/
import { expect, test } from "@playwright/test";
import * as fx from "../fixtures/api";
import { expectNoAxeViolations, fakeFirebase, offline } from "./harness";

const signedOut = {
  "GET /v1/me/save": { status: 401, json: fx.apiError("unauthorized", "x") },
};

for (const path of ["/account", "/caretaker-account"]) {
  test.describe(path, () => {
    test("lets password managers and autofill complete the form", async ({
      page,
    }) => {
      await offline(page, signedOut);
      await page.goto(path);
      await expect(page.getByLabel("Email")).toHaveAttribute(
        "autocomplete",
        "email",
      );
      await expect(page.getByLabel("Password")).toHaveAttribute(
        "autocomplete",
        "current-password",
      );
    });

    test("allows pasting into both fields", async ({ page }) => {
      await offline(page, signedOut);
      await page.goto(path);
      for (const label of ["Email", "Password"]) {
        const field = page.getByLabel(label);
        const accepted = await field.evaluate((input: HTMLInputElement) => {
          const data = new DataTransfer();
          data.setData("text/plain", "pasted@example.com");
          const event = new ClipboardEvent("paste", {
            clipboardData: data,
            cancelable: true,
          });
          return input.dispatchEvent(event);
        });
        expect(accepted, `${label} blocks paste`).toBe(true);
      }
    });

    test("announces a wrong password in plain words and focuses it", async ({
      page,
    }) => {
      await offline(page, signedOut);
      await fakeFirebase(page, { email: fx.PLAYER_EMAIL, accept: false });
      await page.goto(path);
      await page.getByLabel("Email").fill(fx.PLAYER_EMAIL);
      await page.getByLabel("Password").fill("wrong-password");
      await page.getByRole("button", { name: "Sign in" }).click();

      const status = page.locator("#auth-status");
      await expect(status).toHaveText(
        "That email and password don't match an account. Check them and try again.",
      );
      await expect(status).toBeFocused();
      await expect(status).toHaveAttribute("role", "status");
      await expectNoAxeViolations(page);
    });
  });
}

test("a Player who signs in is shown their signed-in account", async ({
  page,
}) => {
  const { unplanned } = await offline(page, {
    "POST /v1/auth/session": { json: fx.playerSession },
    "GET /v1/me/save": { json: fx.saveWithProgress },
    "GET /v1/me/caretaker-requests": { json: fx.caretakerRequestsEmpty },
  });
  await fakeFirebase(page, { email: fx.PLAYER_EMAIL });
  await page.goto("/account");
  await page.getByLabel("Email").fill(fx.PLAYER_EMAIL);
  await page.getByLabel("Password").fill("not-a-real-password");
  await page.getByRole("button", { name: "Sign in" }).click();

  await expect(page.locator("#auth-user")).toHaveText(
    `You're signed in as ${fx.PLAYER_EMAIL}.`,
  );
  await expect(page.locator("#save-status")).toHaveText(
    "Your game progress is saved to your account.",
  );
  await expectNoAxeViolations(page);
  expect(unplanned).toEqual([]);
});
