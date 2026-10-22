import { defineConfig } from "@playwright/test";

/*
  Browser suite: signed-in pages with the API intercepted, WCAG 2.2 axe rules,
  and reflow. Public pages are also covered by pa11y (.pa11yci.cjs).

  Serves the last build rather than `astro dev`, so what is audited is what
  deploys. Port 8099 must match `serve:dist` in package.json and .pa11yci.cjs.
*/
const ORIGIN = "http://localhost:8099";

export default defineConfig({
  testDir: "test/a11y",
  testMatch: "**/*.spec.ts",
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: 0,
  reporter: process.env.CI ? [["list"], ["html", { open: "never" }]] : "list",
  use: {
    baseURL: ORIGIN,
    // The Chrome already installed on the machine (and on GitHub's runners),
    // matching pa11y, so no browser download is needed.
    channel: "chrome",
    trace: "retain-on-failure",
  },
  webServer: {
    command: "npm run serve:dist",
    url: ORIGIN,
    reuseExistingServer: false,
  },
});
