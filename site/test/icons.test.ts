/*
  The generated icons in public/ (scripts/generate-icons.ts). Fails when a file
  is missing, the wrong size, or out of date with the mark, which means
  `npm run icons` needs running and its output committing.
*/
import { existsSync, readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";
import {
  buildIconSvg,
  FAVICON_SIZES,
  HEAD_ICON_LINKS,
  ICON_BACKGROUND,
  PNG_ICONS,
  webManifest,
} from "../src/config/icons";

const path = (relative: string) =>
  fileURLToPath(new URL(`../${relative}`, import.meta.url));
const publicFile = (file: string) => readFileSync(path(`public/${file}`));

/** Width and height from a PNG's IHDR chunk. */
function pngSize(png: Buffer) {
  expect(png.subarray(1, 4).toString("ascii")).toBe("PNG");
  return { width: png.readUInt32BE(16), height: png.readUInt32BE(20) };
}

describe("generated icons", () => {
  it("icon.svg is up to date with the mark", () => {
    const mark = publicFile("img/ability-arcade-mark.svg").toString("utf8");
    expect(publicFile("icon.svg").toString("utf8")).toBe(buildIconSvg(mark));
  });

  for (const icon of PNG_ICONS) {
    it(`${icon.file} is ${icon.size}px square`, () => {
      expect(pngSize(publicFile(icon.file))).toEqual({
        width: icon.size,
        height: icon.size,
      });
    });
  }

  it("favicon.ico holds each tab size as a PNG", () => {
    const ico = publicFile("favicon.ico");
    expect(ico.readUInt16LE(2)).toBe(1);
    const count = ico.readUInt16LE(4);
    const sizes = Array.from({ length: count }, (_, i) => {
      const entry = 6 + i * 16;
      const png = ico.subarray(
        ico.readUInt32LE(entry + 12),
        ico.readUInt32LE(entry + 12) + ico.readUInt32LE(entry + 8),
      );
      const { width, height } = pngSize(png);
      expect(width).toBe(height);
      expect(ico.readUInt8(entry)).toBe(width);
      return width;
    });
    expect(sizes).toEqual([...FAVICON_SIZES]);
  });
});

describe("icon references", () => {
  it("every <head> link points at a file or page that exists", () => {
    for (const { href } of HEAD_ICON_LINKS) {
      const file = href.slice(1);
      const exists =
        existsSync(path(`public/${file}`)) ||
        existsSync(path(`src/pages/${file}.ts`));
      expect(exists, href).toBe(true);
    }
  });

  it("every manifest icon exists", () => {
    const { icons } = webManifest({
      name: "x",
      description: "x",
      themeColor: "#000000",
    });
    for (const icon of icons) {
      expect(existsSync(path(`public${icon.src}`)), icon.src).toBe(true);
    }
    expect(icons.some((icon) => icon.purpose === "maskable")).toBe(true);
  });

  it("the tile color is the palette navy", () => {
    const css = readFileSync(path("src/styles/theme.css"), "utf8");
    const navy = /--aa-blue-900:\s*(#[0-9a-f]{6})/i.exec(css)?.[1];
    expect(ICON_BACKGROUND).toBe(navy?.toLowerCase());
  });
});
