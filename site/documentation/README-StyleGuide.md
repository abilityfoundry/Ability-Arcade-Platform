# Style guide

How the site looks and writes, and why. Accessibility rules that constrain
all of this are in `README-Accessibility.md` and win any conflict.

---

## 1. The idea

Ability Arcade's players use one or two adaptive switches: the large round
buttons that stand in for a controller. The site is built around that object.

- **One bold element.** The home page opens with a drawn switch, in the
  logo's joystick gold, that presses once. Everything else stays quiet.
- **Plain, confident type.** One typeface, big headlines, generous space.
- **Structure over decoration.** Heavy rules mark where a group starts;
  there are no decorative gradients, and cards are used only where something
  is a distinct object (a form, a list item).
- **Left-aligned, always.** Running text never centers.

Things the site deliberately doesn't do: uppercase labels above headings,
arrows appended to link text, middle-dot "A · B" strings, gradient washes,
and a row of identical cards for every list.

---

## 2. Color

All color lives in `src/styles/theme.css`, in three layers:

1. **Palette** (`--aa-blue-700`, `--aa-mist-050`, ...): raw values, never used
   in markup.
2. **Runtime** (`--aa-ink`, `--aa-canvas`, ...): what each role points at in
   the current theme. The only layer that changes between light and dark.
3. **Semantic** (`bg-canvas`, `text-ink`, ...): the Tailwind utilities, which
   read the runtime layer, so one class is right in both themes.

A component says what a color is **for**, never what it **is**.

### The palette

| Name          | Value     | Role                                           |
| ------------- | --------- | ---------------------------------------------- |
| Navy          | `#0d2c4c` | Text, heavy rules                              |
| Arcade blue   | `#0b4f9e` | Links, primary buttons, the Player role        |
| Joystick gold | `#fdc217` | The hero switch. Fill only, never text         |
| Ember         | `#b64f00` | The Caretaker panel. Its text ink is `#8a3a00` |
| Mist          | `#f3f6fa` | The light page. Cards are white on it          |
| Night         | `#0b131c` | The dark page, a navy-tinted near-black        |

Status colors (green for done, amber for waiting, red for errors and removal)
each have an ink and a tint, used together.

### Rules

- **Fill colors never carry text.** Brand orange, green and gold are under the
  text minimum. Use the matching `-ink` token for text.
- **A tint is always paired with its ink.** `bg-green-tint` with
  `text-green-ink`, never with another hue.
- **Interactive edges use `--color-control`**, which clears 3:1. `--color-rule`
  is for decorative lines only.
- **Role color is never the only role cue.** Caretaker pages are orange _and_
  say "Caretaker"; the current nav item has a fill _and_ a bar along its bottom edge,
  never a bolder weight, because bold text is wider and would shift the header.
- **Add a value to the palette before using it.** The runtime layer may only
  point at the palette; a test enforces this.

---

## 3. Type

**Atkinson Hyperlegible Next**, and nothing else. It was designed by the
Braille Institute for readers with low vision: letters that are easy to
confuse (I, l, 1; 0, O) are drawn distinctly. It is downloaded at build time
and served by the site.

- **Weights:** 400 and 700 (600 exists but is rarely needed).
- **Scale:** a 1.25 ratio on the 18px body: 22.5, 28, 35, 44, 55. Headings
  scale fluidly within it.
- **Tracking:** never tighter than -0.01em. Tighter closes the gaps the
  typeface depends on.
- **Line length:** about 60 characters for running text (`.lede`, `.measure`).
- **Numbers** in the progress figures use tabular lining numerals so they
  align.

---

## 4. Layout and components

- **Width:** content sits in `.wrap` (1080px max, 16px gutters on narrow
  screens). The home page's role panels run full width; on `/sign-in` they
  sit inside `.wrap` with rounded corners.
- **Header:** logo, then the primary links, then the account links at the far
  end of the row. When it wraps on a narrow screen, each group starts its own
  row. The current page has a fill and a bottom bar, never bold (it would change the link's width); Caretaker links use the Caretaker
  tint.
- **Game screenshots** (`public/img/games/`, the same ones Ability Foundry's
  site uses) sit left of each game's text on the Games page, with a rule
  border and 16px corners; on narrow screens the name comes first, then the
  picture. Each one's alt text says what the scene shows, and lives with the
  game in `src/data/games.ts`.
- **Heavy top rules** (4px, ink color) mark the start of a group: the ways to
  play, the progress figures, the games list. The Caretaker dashboard uses the
  Caretaker ink for its rules.

| Component          | Use                                                                       |
| ------------------ | ------------------------------------------------------------------------- |
| `SiteHeader`       | Every page, from `BaseLayout`. Links come from `src/config/navigation.ts` |
| `PageHeader`       | Every page's `<h1>` and one or two sentences on what the page is for      |
| `RoleChoice`       | The Caretaker / Player choice, on the home page and `/sign-in`            |
| `SignInForm`       | The email and password form on both account pages                         |
| `TechnicalDetails` | Diagnostics, behind a disclosure                                          |
| `SwitchArt`        | The home page hero illustration only                                      |
| `ThemedImage`      | An image with a light and a dark version (the logo)                       |
| `ThemeToggle`      | In the footer only                                                        |

Global component classes (`.btn`, `.card`, `.tag-*`, `.entity-*`,
`.empty-state`, ...) live in `global.css` inside `@layer components`, so a
Tailwind utility can still override them. Several are created by the page
scripts, so renaming one means updating `src/scripts/` too.

Page-specific styles go in the page's own `<style>` block.

### Icons

The browser tab, iOS and Android icons are all the joystick mark
(`public/img/ability-arcade-mark.svg`) with a white outline around its
silhouette. The mark is mostly navy, and without the outline it disappears on
a dark browser tab and on the navy home-screen tile. On a light tab the
outline is invisible.

| File                    | Used by                                                                        |
| ----------------------- | ------------------------------------------------------------------------------ |
| `icon.svg`              | Current browsers' tabs                                                         |
| `favicon.ico`           | Older browsers, crawlers and bookmarks (16, 32, 48px)                          |
| `apple-touch-icon.png`  | iOS "Add to Home Screen": navy tile, 180px                                     |
| `icon-192.png`, `-512`  | Android home screen, from `manifest.webmanifest`                               |
| `icon-maskable-512.png` | Android shaped icons: the mark stays in the central 80%                        |
| `og-image.png`          | Link previews in messages and social media: the on-dark logo on navy, 1200×630 |

The share image uses the full on-dark logo, with the outline on the joystick
only (outlining the white letters in white would only thicken them).

They are generated, never edited by hand. Change the mark or the logo, then run
`npm run icons` and commit what it writes. Sizes and tile color are in
`src/config/icons.ts`; `test/icons.test.ts` fails if a file is missing, the
wrong size, or older than the mark.

---

## 5. Voice

The site talks to players and the people who support them, not to
developers.

- **Plain words.** "You're signed in", not "Session created". "Your
  progress", not "Dashboard". "Send request", not "Submit".
- **An action keeps its name.** The button says "Send request"; the result
  says "Request sent".
- **Errors say what happened and what to do next,** without apologizing and
  without system vocabulary. "That email and password don't match an
  account. Check them and try again."
- **Empty screens invite the next step.** "No sessions yet. They appear here
  after you play a game."
- **People-first.** "People with limited mobility", "players who use a
  switch". Not "disabled users".
- **Sentence case** everywhere, including buttons and headings.
