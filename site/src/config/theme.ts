/**
 * Theme behavior configuration.
 *
 * Color values live in src/styles/theme.css - this file owns only how the
 * theme is chosen, stored, and applied. Both are consumed by the no-flash
 * script in BaseLayout, so keep the constants below in sync with the selectors
 * theme.css uses.
 */

/** What the user picked. "system" defers to the OS setting. */
export type ThemeChoice = "light" | "dark" | "system";

/** What is actually painted. "system" always resolves to one of these. */
export type ResolvedTheme = "light" | "dark";

export const THEME_CHOICES = ["light", "dark", "system"] as const;

/** localStorage key. Changing this resets everyone to the default. */
export const THEME_STORAGE_KEY = "abilityarcade-theme";

/**
 * Used when nothing is stored.
 *
 * ACCESSIBILITY: this defers to the OS rather than forcing a look. People who
 * set their system to dark have usually done so for a reason - light
 * sensitivity, migraine, or simply playing at night - and a site that ignores
 * that is choosing its own aesthetics over their stated need.
 */
export const DEFAULT_THEME: ThemeChoice = "system";

/**
 * Browser chrome color per theme, mirrored into <meta name="theme-color">.
 * Matches --aa-canvas in theme.css so the URL bar blends into the page;
 * test/theme.test.ts asserts the two agree.
 */
export const THEME_COLOR: Record<ResolvedTheme, string> = {
  light: "#f3f6fa",
  dark: "#0b131c",
};

/**
 * Attribute set on <html>. theme.css keys every dark rule off this, as do the
 * `[data-theme="dark"]` selectors in ThemedImage.
 */
const THEME_ATTRIBUTE = "data-theme";

/**
 * The page background, per theme, as a tiny inline stylesheet.
 *
 * The full token layer lives in the external, render-blocking stylesheet. In a
 * production build that blocks the first paint, so the background is already
 * correct - but the dev server injects CSS with JavaScript after the HTML
 * paints, and a page heavy enough to delay that injection shows the unstyled
 * background first. Inlining just the canvas color (keyed on the same
 * data-theme the init script sets before paint) removes that window, so dev
 * matches production.
 */
export const CRITICAL_THEME_CSS = `
html { background-color: ${THEME_COLOR.light}; }
html[data-theme="dark"] { background-color: ${THEME_COLOR.dark}; }
@media (prefers-color-scheme: dark) {
  html:not([data-theme]) { background-color: ${THEME_COLOR.dark}; }
}
`.trim();

/**
 * Runs before first paint, so it must stay dependency-free and synchronous.
 * Inlined into <head> by BaseLayout; anything async here causes a flash of the
 * wrong theme.
 *
 * ACCESSIBILITY: that flash is not only a polish issue. A full-screen white
 * frame served to someone who asked for dark is exactly the light burst that
 * triggers discomfort for people with photophobia or migraine.
 *
 * Kept as a string because it has to execute ahead of the module graph - a
 * bundled script loads too late, no matter how early the tag appears.
 */
export const THEME_INIT_SCRIPT = `
(function () {
  var STORAGE_KEY = ${JSON.stringify(THEME_STORAGE_KEY)};
  var ATTR = ${JSON.stringify(THEME_ATTRIBUTE)};
  var COLORS = ${JSON.stringify(THEME_COLOR)};
  var root = document.documentElement;

  function resolve(choice) {
    if (choice === "light" || choice === "dark") return choice;
    return window.matchMedia("(prefers-color-scheme: dark)").matches
      ? "dark"
      : "light";
  }

  function apply(choice) {
    var theme = resolve(choice);
    root.setAttribute(ATTR, theme);
    // Native scrollbars, form controls and spellcheck underlines follow this.
    root.style.colorScheme = theme;

    var meta = document.querySelector('meta[name="theme-color"]');
    if (meta) meta.setAttribute("content", COLORS[theme]);

    root.dataset.themeChoice = choice;
  }

  var stored = null;
  try {
    stored = localStorage.getItem(STORAGE_KEY);
  } catch (e) {
    // Private mode or blocked storage: fall through to the system setting.
  }

  var choice =
    stored === "light" || stored === "dark" || stored === "system"
      ? stored
      : ${JSON.stringify(DEFAULT_THEME)};

  apply(choice);

  // Track the OS while the user is on "system".
  var query = window.matchMedia("(prefers-color-scheme: dark)");
  query.addEventListener("change", function () {
    if (root.dataset.themeChoice === "system") apply("system");
  });

  // Keep other tabs in step.
  window.addEventListener("storage", function (event) {
    if (event.key === STORAGE_KEY) apply(event.newValue || "system");
  });

  // Exposed so the toggle can reuse the same code path.
  window.__setTheme = function (choice) {
    try {
      localStorage.setItem(STORAGE_KEY, choice);
    } catch (e) {
      // Not persisting is acceptable; applying it still is not optional.
    }
    apply(choice);
  };
})();
`.trim();
