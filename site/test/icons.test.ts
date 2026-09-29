/*
  The generated icons in public/ (scripts/generate-icons.ts). Fails when a file
  is missing, the wrong size, or out of date with the mark, which means
  `npm run icons` needs running and its output committing.
*/
import { existsSync, readFileSync } from "node:fs";
import { inflateSync } from "node:zlib";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";
import {
  buildIconSvg,
  FAVICON_SIZES,
  HEAD_ICON_LINKS,
  ICON_BACKGROUND,
  OG_IMAGE,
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

/**
 * The pixels of an 8-bit, non-interlaced RGB or RGBA PNG (what Chrome's
 * screenshots are), as rows of [r, g, b] triples.
 */
function pngPixels(png: Buffer): number[][][] {
  const { width, height } = pngSize(png);
  const colorType = png.readUInt8(25);
  expect(png.readUInt8(24), "bit depth").toBe(8);
  expect([2, 6], "color type").toContain(colorType);
  const channels = colorType === 6 ? 4 : 3;

  const chunks: Buffer[] = [];
  for (let at = 8; at < png.length;) {
    const length = png.readUInt32BE(at);
    if (png.toString("ascii", at + 4, at + 8) === "IDAT") {
      chunks.push(png.subarray(at + 8, at + 8 + length));
    }
    at += 12 + length;
  }
  const data = inflateSync(Buffer.concat(chunks));

  const stride = width * channels;
  const rows: number[][][] = [];
  let previous = new Uint8Array(stride);
  for (let y = 0; y < height; y++) {
    const filter = data[y * (stride + 1)];
    const raw = data.subarray(y * (stride + 1) + 1, (y + 1) * (stride + 1));
    const row = new Uint8Array(stride);
    for (let i = 0; i < stride; i++) {
      const left = i >= channels ? row[i - channels] : 0;
      const up = previous[i];
      const upLeft = i >= channels ? previous[i - channels] : 0;
      const predictor = [
        0,
        left,
        up,
        (left + up) >> 1,
        (() => {
          const p = left + up - upLeft;
          const [pa, pb, pc] = [p - left, p - up, p - upLeft].map(Math.abs);
          return pa <= pb && pa <= pc ? left : pb <= pc ? up : upLeft;
        })(),
      ][filter];
      row[i] = (raw[i] + predictor) & 0xff;
    }
    rows.push(
      Array.from({ length: width }, (_, x) =>
        Array.from(row.subarray(x * channels, x * channels + 3)),
      ),
    );
    previous = row;
  }
  return rows;
}

const hex = ([r, g, b]: number[]) =>
  "#" + [r, g, b].map((c) => c.toString(16).padStart(2, "0")).join("");

/**
 * The outer band of a tiled image is plain background. A render captured
 * before Chrome finished drawing leaves a torn edge (a sliver of a second
 * copy of the art), which this catches.
 */
function expectPlainBorder(file: string, band = 4) {
  const rows = pngPixels(publicFile(file));
  const edge = rows.flatMap((row, y) =>
    row.filter(
      (_, x) =>
        y < band ||
        y >= rows.length - band ||
        x < band ||
        x >= row.length - band,
    ),
  );
  const stray = new Set(edge.map(hex).filter((c) => c !== ICON_BACKGROUND));
  expect([...stray], `${file} has art in its border`).toEqual([]);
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

    if (icon.tile) {
      it(`${icon.file} is drawn whole, with a plain navy border`, () => {
        expectPlainBorder(icon.file);
      });
    }
  }

  it(`${OG_IMAGE.file} is ${OG_IMAGE.width}×${OG_IMAGE.height}`, () => {
    expect(pngSize(publicFile(OG_IMAGE.file))).toEqual({
      width: OG_IMAGE.width,
      height: OG_IMAGE.height,
    });
  });

  it(`${OG_IMAGE.file} is drawn whole, with a plain navy border`, () => {
    expectPlainBorder(OG_IMAGE.file);
  });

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
