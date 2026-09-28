/*
  The theme is applied by an inline script before first paint, which also sets
  the browser chrome color and an inline page background. Those values are
  copies of the canvas token - they have to be, because the stylesheet has not
  loaded yet when they are used. This keeps the copies honest.
*/
import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";
import { THEME_COLOR } from "../src/config/theme";

const css = readFileSync(
  fileURLToPath(new URL("../src/styles/theme.css", import.meta.url)),
  "utf8",
);

/** The palette hex that a runtime block's `--aa-canvas` points at. */
function canvasIn(selector: string): string {
  const start = css.indexOf(selector);
  const body = css.slice(start, css.indexOf("\n}", start));
  const ref = /--aa-canvas:\s*var\((--aa-[\w-]+)\)/.exec(body)?.[1];
  const value =
    ref && new RegExp(`${ref}:\\s*(#[0-9a-f]{6})`, "i").exec(css)?.[1];
  if (!value) throw new Error(`could not resolve --aa-canvas in ${selector}`);
  return value.toLowerCase();
}

describe("before-paint theme colors", () => {
  it("match the light canvas token", () => {
    expect(THEME_COLOR.light).toBe(
      canvasIn(':root,\n:root[data-theme="light"] {'),
    );
  });

  it("match the dark canvas token", () => {
    expect(THEME_COLOR.dark).toBe(canvasIn(':root[data-theme="dark"] {'));
  });
});
