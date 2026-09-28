/*
  ACCESSIBILITY: the automated half of WCAG 1.4.3 and 1.4.11.

  Reads src/styles/theme.css, resolves the palette and runtime layers the way
  a browser would, and asserts every foreground/background pair the site
  renders, in both themes. `npm test` gates `npm run build`, so a token edit
  that drops a pair below its minimum fails the build rather than shipping.

  What this does NOT cover: color that never reaches a token (an inline
  style), text over an image, and anything inside the Unity game frame. The
  page audits (`npm run test:a11y`, `npm run test:app`) render real pages and
  catch the first two. See docs/README-Accessibility.md.
*/
import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

const css = readFileSync(
  fileURLToPath(new URL("../src/styles/theme.css", import.meta.url)),
  "utf8",
);

/*
  Pull one declaration block out by an exact selector. Matching the selector
  rather than block order means reordering theme.css cannot silently point
  this test at the wrong layer.
*/
function block(selector: string): Record<string, string> {
  const start = css.indexOf(selector);
  if (start === -1) throw new Error(`theme.css has no \`${selector}\` block`);
  const open = css.indexOf("{", start);
  const end = css.indexOf("\n}", open);
  const body = css.slice(open + 1, end);

  const out: Record<string, string> = {};
  for (const line of body.split("\n")) {
    const m = /^\s*(--[\w-]+)\s*:\s*([^;]+);/.exec(line);
    if (m) out[m[1]] = m[2].trim();
  }
  return out;
}

const palette = block(":root {");
const light = block(':root,\n:root[data-theme="light"] {');
const dark = block(':root[data-theme="dark"] {');

type Layer = Record<string, string>;

/* Follow var() chains down to a literal, exactly as the cascade would. */
function resolve(value: string, layer: Layer): string {
  let v = value;
  for (let i = 0; i < 10; i++) {
    const m = /^var\((--[\w-]+)\)$/.exec(v.trim());
    if (!m) return v.trim();
    const next = layer[m[1]] ?? palette[m[1]];
    if (next === undefined) throw new Error(`unresolved var(${m[1]})`);
    v = next;
  }
  throw new Error(`var() chain too deep starting at ${value}`);
}

function hex(value: string, layer: Layer, name: string): string {
  const resolved = resolve(value, layer);
  if (!/^#[0-9a-f]{6}$/i.test(resolved)) {
    throw new Error(`${name} resolved to "${resolved}", not a 6-digit hex`);
  }
  return resolved;
}

/** A runtime token (`ink` → --aa-ink) resolved in one theme. */
const token = (name: string, layer: Layer) => {
  const raw = layer[`--aa-${name}`];
  if (raw === undefined) throw new Error(`no --aa-${name} in this theme`);
  return hex(raw, layer, `--aa-${name}`);
};

/** A palette value (`neutral-000` → --aa-neutral-000), fixed in both themes. */
const fixed = (name: string) => hex(`var(--aa-${name})`, {}, `--aa-${name}`);

/* --- WCAG 2.x relative luminance and contrast ratio ---------------------- */

const channels = (color: string) =>
  [1, 3, 5].map((i) => parseInt(color.slice(i, i + 2), 16));

const luminance = (color: string) => {
  const [r, g, b] = channels(color)
    .map((v) => v / 255)
    .map((v) => (v <= 0.03928 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4));
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
};

const contrast = (a: string, b: string) => {
  const [x, y] = [luminance(a), luminance(b)];
  return (Math.max(x, y) + 0.05) / (Math.min(x, y) + 0.05);
};

/* --- The pairs the site actually renders --------------------------------- */

const AA_TEXT = 4.5; // WCAG 1.4.3, body text
const AA_NON_TEXT = 3; // WCAG 1.4.11, focus rings and component boundaries

type Pair = [fg: string, bg: string, min: number, where: string];

/* Body and secondary text sit on all three grounds. */
const GROUNDS = ["canvas", "paper", "surface"] as const;

/* Every hue that has an ink and a tint: pills, tags, table headers, and the
   active nav item. Held to 4.5 because they all carry text. */
const TINTED = ["blue", "orange", "green", "amber", "red"] as const;

const TEXT_PAIRS: Pair[] = [
  ...GROUNDS.flatMap((g): Pair[] => [
    ["ink", g, AA_TEXT, `body text on ${g}`],
    ["ink-muted", g, AA_TEXT, `secondary text (.note, .lede) on ${g}`],
    ["blue-ink", g, AA_TEXT, `link and .kicker on ${g}`],
    ["blue-ink-hover", g, AA_TEXT, `link hover on ${g}`],
    ["green-ink", g, AA_TEXT, `.auth-banner-ok on ${g}`],
    ["red-ink", g, AA_TEXT, `.auth-banner-error and .btn-danger on ${g}`],
  ]),

  ...TINTED.map((hue): Pair => [
    `${hue}-ink`,
    `${hue}-tint`,
    AA_TEXT,
    `${hue} text on its tint`,
  ]),
  ["ink", "blue-tint", AA_TEXT, "table header text"],
  ["ink-muted", "sunken", AA_TEXT, "neutral .tag"],

  ["on-blue", "blue-ink", AA_TEXT, ".btn-primary label"],
  ["on-blue", "blue-ink-hover", AA_TEXT, ".btn-primary label, hovered"],

  /* The role panels are gradients; text must clear on both ends. */
  ["on-panel", "player-panel", AA_TEXT, "text on the Player panel"],
  ["on-panel", "player-panel-end", AA_TEXT, "text on the Player panel's end"],
  ["on-panel", "caretaker-panel", AA_TEXT, "text on the Caretaker panel"],
  [
    "on-panel",
    "caretaker-panel-end",
    AA_TEXT,
    "text on the Caretaker panel's end",
  ],
];

const NON_TEXT_PAIRS: Pair[] = [
  /* The focus ring has to clear 3:1 against every ground it can land on. It
     is drawn with outline-offset, so it falls on whatever sits BEHIND the
     focused element - which is why the tints are listed, not just grounds. */
  ...GROUNDS.map((g): Pair => ["focus", g, AA_NON_TEXT, `focus ring on ${g}`]),
  ...TINTED.map((hue): Pair => [
    "focus",
    `${hue}-tint`,
    AA_NON_TEXT,
    `focus ring on a ${hue} tint`,
  ]),

  /* Edges of interactive controls: inputs and ghost buttons. */
  ...GROUNDS.map((g): Pair => [
    "control",
    g,
    AA_NON_TEXT,
    `input and .btn-ghost edge on ${g}`,
  ]),
  ["red-ink", "surface", AA_NON_TEXT, ".btn-danger edge"],
  ["blue-ink", "canvas", AA_NON_TEXT, ".btn-primary edge against the page"],
];

describe.each([
  ["light", light],
  ["dark", dark],
])("%s theme", (themeName, layer) => {
  it.each([...TEXT_PAIRS, ...NON_TEXT_PAIRS])(
    "%s on %s clears %s:1 - %s",
    (fg, bg, min) => {
      const ratio = contrast(token(fg, layer), token(bg, layer));
      expect(
        ratio,
        `${themeName}: --aa-${fg} (${token(fg, layer)}) on --aa-${bg} (${token(bg, layer)}) is ${ratio.toFixed(2)}:1, needs ${min}:1`,
      ).toBeGreaterThanOrEqual(min);
    },
  );

  /*
    The panels must stay dark in BOTH themes: the copy on them is white either
    way. If an edit lets one drift light, the home page goes white-on-pale in
    one theme, and the ratio checks above would still pass only if the text
    token moved with it.
  */
  it.each([
    "player-panel",
    "player-panel-end",
    "caretaker-panel",
    "caretaker-panel-end",
  ])("keeps the %s dark", (panel) => {
    expect(luminance(token(panel, layer))).toBeLessThan(0.2);
  });

  /*
    `.panel` re-points --aa-focus to white, because the site-wide ring is the
    same blue the Player panel is filled with. Asserts the override clears 3:1
    on every panel.
  */
  it.each(["player-panel", "caretaker-panel"])(
    "gives the %s a visible focus ring",
    (panel) => {
      expect(
        contrast(fixed("neutral-000"), token(panel, layer)),
      ).toBeGreaterThanOrEqual(AA_NON_TEXT);
    },
  );

  /*
    The white call-to-action chip on each role panel carries the panel's own
    color as its label. Both are palette values, fixed across themes.
  */
  it.each([
    ["blue-700", "Player"],
    ["orange-700", "Caretaker"],
  ])("keeps the %s label readable on the %s panel's white chip", (label) => {
    expect(contrast(fixed(label), fixed("neutral-000"))).toBeGreaterThanOrEqual(
      AA_TEXT,
    );
  });

  /*
    A tint has to read as a distinct patch on the card behind it. What breaks
    is the DIRECTION: in light mode a tint is darker than the card, which
    reads as a plate; in dark mode a darker tint reads as a hole punched
    through the card. So this asserts the relationship inverts with the
    theme, rather than a threshold.
  */
  it.each(TINTED)(
    "keeps the %s tint on the visible side of the card",
    (hue) => {
      const tint = luminance(token(`${hue}-tint`, layer));
      const surface = luminance(token("surface", layer));
      if (themeName === "light") {
        expect(tint, `${hue}-tint must be darker than the card`).toBeLessThan(
          surface,
        );
      } else {
        expect(
          tint,
          `${hue}-tint must be lighter than the card`,
        ).toBeGreaterThan(surface);
      }
    },
  );
});

describe("the focus ring the panels override", () => {
  /*
    A regression guard, and the reason `.panel` sets --aa-focus at all: the
    site-wide ring is the same blue as the Player panel, so without the
    override a keyboard user on that panel has no visible indicator. If a
    retune makes the default ring visible there unaided, this fails and the
    override can go.
  */
  it("would be invisible on the Player panel without the override", () => {
    expect(
      contrast(token("focus", light), token("player-panel", light)),
    ).toBeLessThan(AA_NON_TEXT);
  });
});

/*
  Guards the layer architecture itself rather than any one color: the two
  dark blocks (the explicit choice, and the prefers-color-scheme fallback for
  visitors with no stored preference and no JavaScript) have to stay
  identical. They are duplicated because no CSS selector can express "dark,
  whether chosen or inherited" without also overriding an explicit light
  choice.
*/
describe("theme.css structure", () => {
  it("keeps the two dark blocks in sync", () => {
    expect(block(":root:not([data-theme]) {")).toEqual(dark);
  });

  it("defines every runtime token in both themes", () => {
    expect(Object.keys(dark).sort()).toEqual(Object.keys(light).sort());
  });

  /*
    The runtime layer may only point at the palette. A literal hex here means
    a color that exists in one theme and cannot be retuned from the palette.
  */
  it("builds the runtime layer out of palette references only", () => {
    for (const [name, layer] of [
      ["light", light],
      ["dark", dark],
    ] as const) {
      for (const [key, value] of Object.entries(layer)) {
        if (value.startsWith("var(")) continue;
        expect(
          /^(rgb|0 |none)/.test(value),
          `${name}: ${key} is the literal "${value}"; add it to the palette and reference it`,
        ).toBe(true);
      }
    }
  });
});
