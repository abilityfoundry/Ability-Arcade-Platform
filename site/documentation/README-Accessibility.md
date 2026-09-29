# Accessibility

Ability Arcade is for people with limited mobility, and the people who
support them. Many visitors use an adaptive switch, a keyboard, a screen
reader, screen magnification, or several at once. An inaccessible page here
isn't a cosmetic bug: it locks out the people the site exists for.

**Target: WCAG 2.2 Level AA**, with AAA where it costs little (most text
contrast, and 48px targets).

**Passing every automated check is not conformance.** Automated tools find a
minority of real problems. The manual checks in section 2 are part of the
release, not optional extras.

---

## 1. The rules

### Contrast

| What                                                  | Minimum |
| ----------------------------------------------------- | ------- |
| Body text                                             | 4.5:1   |
| Large text (24px+, or 18.66px+ bold)                  | 3:1     |
| Focus rings, input and button edges, meaningful icons | 3:1     |

Every color pairing the site renders is asserted in `test/contrast.test.ts`,
in **both** themes, by parsing `src/styles/theme.css`. `npm run build` runs it,
so a token change that drops a pair below its minimum fails the build. Run
`npm test` for the current ratios rather than trusting a number in a document.

**Brand colors have limits.** The brand orange `#ff6b00`, green `#00cc99` and
gold `#fdc217` are too light to carry text on a light background. They are
fills only. Text in those hues uses the darker `-ink` tokens. See
`README-StyleGuide.md`.

**Dark mode is not the same colors on a dark background.** Every hue that
carries meaning has a second value for dark mode, because the light-mode inks
are under 3:1 on the dark page. The role panels on the home page are the
exception: they are dark in both themes, so the white text on them never
moves.

**Tailwind's built-in palette is switched off.** A utility like
`text-orange-500` doesn't exist. Every color goes through a token in
`theme.css`, which is what lets the contrast test see it.

### Focus

Every interactive element shows a visible focus ring. There is one global
rule in `src/styles/global.css`, drawn with `--color-focus`.

The ring is drawn _outside_ the element (`outline-offset`), so it lands on
whatever is behind it. On a surface filled with the ring's own color it would
vanish, so such a surface re-points `--aa-focus` locally (the role panels
re-point it to white). `test/contrast.test.ts` checks the ring against every
ground and tint it can land on.

- **Never** write `outline: none` or `outline-hidden` without an equally
  visible replacement.
- **Never** make the header, or anything else, sticky without keeping focused
  elements clear of it (WCAG 2.4.11 Focus Not Obscured). The header is
  deliberately not sticky.
- When a sign-in fails, focus moves to the error message, so a screen reader
  reads it at once and a keyboard user lands next to the form.

### Theme

The site has a light and a dark theme, and three things about it are
accessibility requirements:

- **The default is the system setting.** Someone who set their device to dark
  usually did it for a reason, such as light sensitivity.
- **There are three choices, not two.** Light, Dark, and Auto. A two-way toggle
  would permanently override the device setting with no way back.
- **The theme is set before the first paint.** An inline script in `<head>`
  sets `data-theme` before the stylesheet loads. Deferred, a visitor who asked
  for dark would see a full white screen first. Never move, bundle, or defer
  it. See `src/config/theme.ts`.

The toggle is in every page's footer, built on real radio buttons, with a
visible text label for each option. "Auto" is announced as "Use system
setting", because on its own, out of context, "Auto" says little.

### Motion

`prefers-reduced-motion: reduce` is honored globally in `global.css`. The site
has one deliberate animation (the switch on the home page presses once), and
it doesn't run when reduced motion is on. Never use motion to carry meaning.

### Structure

- Exactly **one `<h1>`** per page. `PageHeader` holds it; pages don't add
  another. Headings never skip a level.
- Exactly **one `<main>`**, supplied by `BaseLayout`. Pages must not add one.
- The skip link is the first focusable element and moves focus to `#main`.
- Every `<img>` has `alt`, `width` and `height`. Decorative art is
  `aria-hidden`.
- A landmark's name must be unique. If a section and a region inside it would
  share a name, only one of them gets it.
- A wide table sits in a labelled, focusable `role="region"` so a keyboard
  user can scroll it sideways. It is the only non-interactive element allowed
  to take focus.

### Header and navigation

The header is the same on every page (WCAG 3.2.3 Consistent Navigation).
Someone scanning with a switch learns where things are once, and a header
that changes shape from page to page makes them learn it again.

- **Primary links** (Games, Play) never change: same links, same order, on
  every page, whoever is signed in. The logo links home.
- **Account links** depend on who is signed in, never on which page is open:
  "Sign in" when nobody is, otherwise that role's pages and Account.
- **Signing out** happens on each role's Account page, where the result is
  confirmed and announced, not from the header.
- The account links are chosen **before the first paint**, the same way as the
  theme, so a signed-in visitor never sees "Sign in" flash and swap. See
  `src/config/signed-in-role.ts`. Never move, bundle, or defer that script.
- Never add a link to one page's header only. Add it to
  `src/config/navigation.ts`, which every page shares.

`test/a11y/header.spec.ts` checks that the built header has the same primary
links on every page, and that the account links follow sign-in, sign-out, an
ended session, and other tabs.

### Forms and sign-in

- Every field has a visible `<label>`. No placeholder-only fields.
- Sign-in fields carry `autocomplete` (`email`, `current-password`) so
  password managers and autofill work (WCAG 1.3.5), and **nothing blocks
  paste** (WCAG 3.3.8 Accessible Authentication).
- When an action removes the control that had focus (approving a Caretaker
  request removes its row), focus moves to the message saying what happened.
  Otherwise it drops to the top of the page and a switch user starts over.
- Errors say what went wrong and how to fix it, in plain words
  (`src/scripts/auth-errors.ts`). Never show a raw system message.

### Links, buttons and targets

- **Link text must make sense out of context.** Screen reader users list the
  links on a page. "Sign in as a Caretaker" works; "Click here" doesn't.
- **Color is never the only signal.** Links in text are always underlined. The
  current nav item has a fill _and_ a bar along its bottom edge,
  never a bolder weight, because bold text is wider and would shift the header.
- A button repeated in a list carries whose row it acts on in its accessible
  name ("Remove Sam"), and that name starts with its visible text (WCAG 2.5.3).
- Targets are at least **44×44px**, and buttons are 48px tall.

### Text and language

- Body text is **18px** minimum. Line length is capped near 60 characters.
- **Left-align running text.** Centered paragraphs make every line start in a
  different place, which is harder for readers with dyslexia or low vision.
- **No uppercase labels.** Capitals remove the word shapes many readers rely
  on.
- **Plain words.** Say "You're signed in", not "Worker session created".
  System detail lives behind the "Technical details" disclosure.

---

## 2. Verifying your work

### Automated

| Command             | What it checks                                                                                                                      |
| ------------------- | ----------------------------------------------------------------------------------------------------------------------------------- |
| `npm run lint`      | Markup: `alt`, labels, ARIA validity, focusable elements (jsx-a11y rules)                                                           |
| `npm test`          | Every color pair in both themes; before-paint theme colors; sign-in error wording                                                   |
| `npm run test:app`  | Every page and page state in both themes with axe (**including WCAG 2.2**), 320px reflow, sign-in form rules, theme toggle behavior |
| `npm run test:a11y` | Public pages in both themes with pa11y (axe **and** HTML CodeSniffer)                                                               |

Both browser suites reach dark mode by clicking the real toggle, not by
seeding storage, so the toggle itself is tested every run.

**Why two browser suites.** pa11y's axe runner only selects the WCAG 2.0 and
2.1 rules, so no WCAG 2.2 rule runs under it; the Playwright suite runs them.
pa11y's second engine, HTML CodeSniffer, catches things axe doesn't (it caught
an invalid `autocomplete` value that axe passed). Each covers a gap in the
other.

**Signed-in pages are audited signed in.** They redirect to sign-in when
signed out, so a signed-out audit would check the sign-in page and report the
dashboard as passing. The Playwright suite fakes the API and Firebase (see
`README-Testing.md`) and proves the intended page and state rendered before it
audits.

### By hand, before every release to live

Do these on staging, in **both themes**, and record them in the pull request
that promotes to `main`:

1. **Keyboard only.** Tab through every page. Focus is always visible, never
   hidden behind anything, follows the visual order, and never gets stuck.
2. **Reflow.** Set the window to 320 CSS pixels wide (or 1280px at 400% zoom).
   Nothing scrolls sideways, overlaps, or is cut off. Then check 200% text
   zoom.
3. **Sign in two ways.** Once with a password manager, once by pasting. Enter
   a wrong password: the error is announced and focused, and says what to do.
4. **Screen reader.** A VoiceOver pass on Player sign-in → progress, and
   Caretaker sign-in → your players. Listen for anything announced twice,
   announced wrong, or not at all.
5. **Targets and dragging.** Check dense controls (the player list, the nav)
   are easy to hit. Nothing requires dragging.
6. **Reduced motion.** Turn it on and reload the home page: the switch doesn't
   move. Switching theme repaints in one step.
7. **The game.** On `/play`, the game frame is announced as "Ability Arcade
   game", and keyboard focus can leave it. The game's own screens are not
   covered by any automated check here.

---

## 3. Failures this site has hit

Each was caught before release. They are recorded because they rhyme; read
them before adding UI.

### A theme-swapped logo lost its name in dark mode

`ThemedImage` showed one copy of the logo per theme and put `aria-hidden` on
the dark copy, to avoid a duplicate. But in dark mode the dark copy is the
_visible_ one: the logo, and the home link wrapping it, had no accessible name
at all. Light-mode audits passed.

> **Lesson:** `display: none` already removes a hidden copy from the
> accessibility tree. Don't add `aria-hidden` to something that is sometimes
> the visible version. Audit dark mode, not just light.

### Link color bled onto the role panels

The home page's Player and Caretaker panels are links. When links gained the
site's blue color, the panel text became blue on the blue Player panel.

> **Lesson:** a large block that is a link must set its own color. Check
> every themed rule against the surfaces it can reach.

### `autocomplete="username"` on an email field

Valid-looking and passed by axe, but `username` is only allowed on a text
field. HTML CodeSniffer flagged it; the field now uses `email`.

> **Lesson:** run both engines.

### Two landmarks with the same name

A dashboard section and the scrollable table inside it were both labelled
"Sessions", giving a screen reader two identical landmarks.

> **Lesson:** only one element per name. Name the thing a user needs to find.

### A gradient read as low contrast by one checker

White text on the role panels passed at 5:1 and above, but an older axe
version measured it against the page behind the panel's gradient. The panels
are now flat colors, which every tool measures correctly and which is simpler.

> **Lesson:** a contrast checker can't read a gradient. Give text a solid
> ground, or at least declare one.

---

## 4. Known gaps

- **Not yet tested with a screen reader by a person.** Everything here is
  measured, not experienced. The VoiceOver pass in section 2 is the fix.
- **The game itself.** The Unity game's screens, menus and in-game text aren't
  checked by anything in this repo.
- **The events table's "Details" column** shows game data in short technical
  form (for example "note 3 (tap), grade good"). Someone who knows the games
  should decide what a player or caretaker actually needs from it.
- **Input style names** on the Games page ("Regular", "Multi-react") come from
  the game data and may need a plain-language explanation.
