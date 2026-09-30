# Testing

Several layers of checks, each catching a different class of problem.
Accessibility checking is described in `README-Accessibility.md`, section 2;
this document covers how the checks work and how to extend them.

---

## 1. The layers

| Command             | Catches                                                                                        | Can't see                                | Runs in           |
| ------------------- | ---------------------------------------------------------------------------------------------- | ---------------------------------------- | ----------------- |
| `npm run lint`      | Markup accessibility (jsx-a11y), unused code, bad imports                                      | Anything that depends on rendering       | `build`           |
| `npm run typecheck` | Type errors in pages, components, scripts, tests                                               | Behavior                                 | `build`           |
| `npm test`          | Color contrast, route coverage, API validation, sign-in errors, SEO titles, fixtures           | Anything rendered                        | `build`           |
| `npm run test:app`  | Every page and state in a real browser: axe with WCAG 2.2, reflow, sign-in rules, theme toggle | Focus appearance, the game's own screens | By hand and in CI |
| `npm run test:a11y` | Public pages with pa11y (axe + HTML CodeSniffer), both themes                                  | Signed-in pages, WCAG 2.2 rules          | By hand and in CI |
| `npm run knip`      | Unused files, exports and dependencies                                                         | Whether reachable code works             | By hand           |

**The everyday loop:** `npm run build` (it runs the first three), then
`npm run test:app`. Before review, also `npm run test:a11y`.

Both browser suites serve the **built** site on port 8099, not the dev
server, so they test what deploys. Build first (the `test:app` and `test:a11y`
scripts do), and run only one browser suite at a time: each rebuild empties
`dist/`.

Both drive the Chrome already installed on the machine
(`channel: "chrome"`), so neither downloads a browser.

---

## 2. Unit tests (Vitest)

`test/*.test.ts`, run by `npm test`.

| File                                                 | Protects                                                                                                                                                                                 |
| ---------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `contrast.test.ts`                                   | Every color pair the site renders, in both themes, parsed from `theme.css`. Also that the two dark blocks match, that tints sit on the visible side of cards, and that panels stay dark. |
| `theme.test.ts`                                      | The before-paint colors in `src/config/theme.ts` match the canvas tokens.                                                                                                                |
| `icons.test.ts`                                      | Every icon file and the share image exist at their stated sizes, `icon.svg` matches the mark, and every icon link and manifest entry points at a real file.                              |
| `navigation.test.ts`                                 | Header links point at real pages, each role's links are its own pages, and the before-paint script applies only a valid stored role.                                                     |
| `routes.test.ts`                                     | Every page in `src/pages/` is listed for an audit in `src/config/routes.ts`, and every listed page exists.                                                                               |
| `seo.test.ts`                                        | Page titles and canonical URLs; every page title fits a search result.                                                                                                                   |
| `security.test.ts`                                   | Security headers keep embedding to this site and never block gamepads; they go into `_headers` as one rule; `security.txt` has a contact and an expiry under a year.                     |
| `api-validation.test.ts`, `session-exchange.test.ts` | API responses are validated before use; errors and odd bodies are never treated as success.                                                                                              |
| `auth-errors.test.ts`                                | Sign-in errors are specific, actionable, and free of system vocabulary.                                                                                                                  |
| `fixtures.test.ts`                                   | The browser suite's fake API responses pass the same validators the page scripts use.                                                                                                    |

---

## 3. The browser suite (Playwright + axe)

`test/a11y/*.spec.ts`, run by `npm run test:app`.

| File                         | Covers                                                                                                                                                                                                                                                                                                                                   |
| ---------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `public.spec.ts`             | Public pages and `/404`, both themes, all WCAG A/AA axe rules including 2.2; 320px reflow                                                                                                                                                                                                                                                |
| `app.spec.ts`                | Every state in `routes.ts`, both themes, same rules; reflow; that signed-out visits redirect                                                                                                                                                                                                                                             |
| `auth.spec.ts`               | `autocomplete`, paste allowed, wrong password announced and focused, signed-in account view; an unfinished sign-up and the other account type each explained, with the link that fixes it                                                                                                                                                |
| `sign-up.spec.ts`            | Both sign-up pages: details, check-your-email and verified steps; resuming a signed-in sign-up; email already taken; short password caught before any request; the other account type; a failed setup offers Try again; every step audited, both themes and 320 px                                                                       |
| `link.spec.ts`               | Both headset link pages: the QR code's code, typed codes in any form, confirm (code, headset, what it grants), approve and decline, unknown code, rate limit, signed out with the code kept through sign-in; `/link` keeping the code; the Headsets list, empty state and remove-with-confirmation; audited in both themes and at 320 px |
| `tasks.spec.ts`              | The Caretaker's "What your players need": each request's wording (never "seen"), Done removes it and moves focus to the result, a request changed elsewhere is explained and the list reloaded                                                                                                                                           |
| `caretaker-requests.spec.ts` | The Player's Caretaker requests: listed, empty and failed states in both themes; approving and declining remove the row, announce the result and move focus to it; an already-answered request is explained; a failed answer can be retried                                                                                              |
| `header.spec.ts`             | Same primary links on every built page; account links follow sign-in, an ended session and server errors; no API call when signed out                                                                                                                                                                                                    |
| `theme.spec.ts`              | Default follows the system; a choice persists; Auto follows live changes; theme is set before first paint; keyboard operation                                                                                                                                                                                                            |

### Offline by design

`harness.ts` blocks every request except the local build. The suite never
reaches the real API, a real Firebase account, or real player data.

- **The API** is answered from `test/fixtures/api.ts`, per test. A `/v1` call
  with no fixture gets a 501 and is recorded; tests assert there were none, so
  a page can't quietly depend on a response the test didn't plan for.
- **Firebase** sign-in and sign-up are answered by `fakeFirebase()`, which
  returns unsigned test tokens. Its options set whether the email already has
  a sign-in (`existing`), whether the password is accepted (`accept`) and
  whether the email starts verified (`verified`); the object it returns can
  `verify()` the email mid-test and count verification emails. `signIn()`
  signs in through the real form, so the page stores the user exactly as it
  would for a visitor.
- **The game frame** is replaced with a minimal page, so audits of `/play`
  cover the page around the game and never need a Unity build.

### Adding a signed-in page or state

1. Add the route to `APP_ROUTES` in `src/config/routes.ts` (the route
   coverage test fails until you do).
2. Add a state to `APP_STATES` in `test/a11y/routes.ts`: the API responses it
   needs, whether a Caretaker signs in first, and a `ready()` check that
   proves the intended content rendered.
3. Add any new response shape to `test/fixtures/api.ts` and to
   `fixtures.test.ts`.

`ready()` matters: without it, a page that redirected or was still loading
would be audited instead of the state you meant.

### Adding a public page

Add it to `PUBLIC_ROUTES`. It then appears in the sitemap, and both
`public.spec.ts` and pa11y pick it up automatically.

---

## 4. What none of this covers

- **Focus appearance.** No audit puts an element into `:focus-visible`, so a
  focus ring the same color as what's behind it can only be caught by the
  token assertions in `contrast.test.ts` or by hand.
- **The game.** Nothing here checks the Unity game's own screens.
- **Real sign-in and real data.** The suite fakes both. Staging, with test
  accounts, is where the real services are exercised.
- **A person using assistive technology.** See the manual checks in
  `README-Accessibility.md`.
