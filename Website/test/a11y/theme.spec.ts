/*
  The theme toggle's behavior: that a choice sticks, that "Auto" really
  follows the system, and that the theme is set before the page paints.
*/
import { expect, test } from "@playwright/test";
import { offline } from "./harness";

const html = (page: import("@playwright/test").Page) => page.locator("html");

test("defaults to the system setting", async ({ page }) => {
  await page.emulateMedia({ colorScheme: "dark" });
  await offline(page);
  await page.goto("/games");
  await expect(html(page)).toHaveAttribute("data-theme", "dark");
  await expect(page.getByLabel("Use system setting")).toBeChecked();
});

test("keeps an explicit choice across pages and reloads", async ({ page }) => {
  await page.emulateMedia({ colorScheme: "light" });
  await offline(page);
  await page.goto("/games");
  await page.getByText("Dark", { exact: true }).click();
  await expect(html(page)).toHaveAttribute("data-theme", "dark");

  await page.goto("/");
  await expect(html(page)).toHaveAttribute("data-theme", "dark");
  await expect(page.getByLabel("Dark theme")).toBeChecked();
});

test("follows the system live while on Auto", async ({ page }) => {
  await page.emulateMedia({ colorScheme: "light" });
  await offline(page);
  await page.goto("/games");
  await expect(html(page)).toHaveAttribute("data-theme", "light");
  await page.emulateMedia({ colorScheme: "dark" });
  await expect(html(page)).toHaveAttribute("data-theme", "dark");
});

test("sets the theme before first paint", async ({ page }) => {
  await page.emulateMedia({ colorScheme: "dark" });
  await offline(page);
  // Recorded at the first moment script can observe the document, before the
  // stylesheet or any module has run.
  await page.addInitScript(() => {
    document.addEventListener(
      "readystatechange",
      () => {
        (window as unknown as { themeAtParse: string | null }).themeAtParse =
          document.documentElement.getAttribute("data-theme");
      },
      { once: true },
    );
  });
  await page.goto("/games");
  const atParse = await page.evaluate(
    () => (window as unknown as { themeAtParse: string | null }).themeAtParse,
  );
  expect(atParse).toBe("dark");
});

test("can be operated with the keyboard alone", async ({ page }) => {
  await page.emulateMedia({ colorScheme: "light" });
  await offline(page);
  await page.goto("/games");
  await page.getByLabel("Use system setting").focus();
  await page.keyboard.press("ArrowLeft");
  await expect(page.getByLabel("Dark theme")).toBeChecked();
  await expect(html(page)).toHaveAttribute("data-theme", "dark");
});
