// Public-page accessibility audit. See documentation/README-Accessibility.md, "Verifying your work".
//
// CommonJS, not TypeScript: pa11y-ci `require`s its config file and cannot
// load TypeScript, and this package is ESM, so the file needs the .cjs
// extension.
//
// Targets are read from the build's sitemap, which lists public pages only
// (src/config/routes.ts). Signed-in pages redirect when audited signed out, so
// they are covered by the Playwright suite (`npm run test:app`) instead.
//
// pa11y's axe runner selects only the WCAG 2.0 and 2.1 rule tags, so no WCAG
// 2.2 rule runs here. The Playwright suite runs axe with `wcag22aa` over these
// same pages.

const fs = require("fs");
const path = require("path");

/*
  Deliberately not 4321. `astro dev` binds that port, and when it is already
  running the audit's own server cannot take it: the readiness check sees the
  dev server answering, and the audit then runs against the wrong build. Must
  match `serve:dist` in package.json and playwright.config.ts.
*/
const ORIGIN = "http://localhost:8099";
const SITEMAP = path.join(__dirname, "dist", "client", "sitemap-0.xml");

if (!fs.existsSync(SITEMAP)) {
  throw new Error(
    `No sitemap at ${SITEMAP}. Run \`npm run build\` before \`npm run test:a11y\`.`,
  );
}

const sitemapUrls = [
  ...fs.readFileSync(SITEMAP, "utf8").matchAll(/<loc>([^<]+)<\/loc>/g),
].map((match) => ORIGIN + new URL(match[1]).pathname);

/*
  Every page is audited twice, once per theme.

  Dark mode is reached by clicking the real Dark control in the footer rather
  than by seeding localStorage or spoofing prefers-color-scheme, so the run
  exercises the same path a visitor does: the toggle's change handler, the
  init script's apply(), and the data-theme attribute all have to work for the
  dark pass to mean anything.

  A page that loses the footer fails these with "no element matching", which
  is the right outcome - it would also have lost the only way to change theme.
*/
const DARK_ACTIONS = [
  "click element [data-theme-toggle] input[value=dark]",
  // Waits for the attribute the init script sets, so the audit measures a
  // repainted page rather than racing the click.
  "wait for element html[data-theme=dark] to be added",
];

const bothThemes = (url) => [url, { url, actions: DARK_ACTIONS }];

module.exports = {
  defaults: {
    standard: "WCAG2AA",
    runners: ["axe", "htmlcs"],
    timeout: 30000,

    // Drives the Chrome already installed on the machine. puppeteer's own
    // browser download is blocked by the allowScripts allowlist in
    // package.json, so this must stay set or every run fails to launch.
    chromeLaunchConfig: { channel: "chrome" },
  },

  /*
    Pages are tested in parallel, each in its own Chrome renderer. An
    intermittent timeout is the signal that this is set too high: lower it
    rather than raising the timeout above, because a suite that fails at
    random gets ignored rather than fixed.
  */
  concurrency: 4,

  // 404 is deliberately absent from the sitemap, so it is named explicitly.
  urls: [...sitemapUrls, `${ORIGIN}/404.html`].flatMap(bothThemes),
};
