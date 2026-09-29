/*
  Writes the site's icons and share preview image from the logo. See
  src/config/icons.ts.

    npm run icons

  Renders with the Chrome already on the machine (the same one the browser
  tests use), so the PNGs match how browsers draw the SVG. Commit the output.
*/
import { readFileSync, writeFileSync } from "node:fs";
import { chromium, type Browser } from "@playwright/test";
import {
  buildIconSvg,
  buildOgLogoSvg,
  FAVICON_SCALE,
  FAVICON_SIZES,
  ICON_BACKGROUND,
  OG_IMAGE,
  PNG_ICONS,
} from "../src/config/icons.ts";

const PUBLIC = new URL("../public/", import.meta.url);

const iconSvg = buildIconSvg(
  readFileSync(new URL("img/ability-arcade-mark.svg", PUBLIC), "utf8"),
);
writeFileSync(new URL("icon.svg", PUBLIC), iconSvg);

const svgDataUrl = (svg: string) =>
  `data:image/svg+xml;base64,${Buffer.from(svg).toString("base64")}`;
const iconUrl = svgDataUrl(iconSvg);
const ogLogoUrl = svgDataUrl(
  buildOgLogoSvg(
    readFileSync(
      new URL("img/ability-arcade-logo-on-dark.svg", PUBLIC),
      "utf8",
    ),
  ),
);

/**
 * `art` centered on a width×height canvas, `artWidth` pixels wide.
 *
 * Each render gets its own page, created at its final size. Resizing one page
 * between renders can capture a frame Chrome hasn't finished repainting,
 * which leaves a torn image.
 */
async function render(
  browser: Browser,
  {
    width,
    height,
    art,
    artWidth,
    tile,
  }: {
    width: number;
    height: number;
    art: string;
    artWidth: number;
    tile: boolean;
  },
): Promise<Buffer> {
  const page = await browser.newPage({ viewport: { width, height } });
  try {
    await page.setContent(
      `<body style="margin:0;width:${width}px;height:${height}px;display:grid;place-items:center;background:${tile ? ICON_BACKGROUND : "transparent"}">
      <img src="${art}" style="width:${Math.round(artWidth)}px;height:auto" alt="">
    </body>`,
    );
    await page.locator("img").evaluate((img: HTMLImageElement) => img.decode());
    return await page.screenshot({ omitBackground: !tile });
  } finally {
    await page.close();
  }
}

const square = (size: number, scale: number, tile: boolean) => ({
  width: size,
  height: size,
  art: iconUrl,
  artWidth: size * scale,
  tile,
});

/** An .ico holding PNG images, which every current browser reads. */
function ico(images: { size: number; png: Buffer }[]): Buffer {
  const header = Buffer.alloc(6);
  header.writeUInt16LE(0, 0);
  header.writeUInt16LE(1, 2); // 1 = icon
  header.writeUInt16LE(images.length, 4);
  let offset = 6 + 16 * images.length;
  const entries = images.map(({ size, png }) => {
    const entry = Buffer.alloc(16);
    entry.writeUInt8(size >= 256 ? 0 : size, 0);
    entry.writeUInt8(size >= 256 ? 0 : size, 1);
    entry.writeUInt16LE(1, 4); // color planes
    entry.writeUInt16LE(32, 6); // bits per pixel
    entry.writeUInt32LE(png.length, 8);
    entry.writeUInt32LE(offset, 12);
    offset += png.length;
    return entry;
  });
  return Buffer.concat([header, ...entries, ...images.map((i) => i.png)]);
}

const browser = await chromium.launch({ channel: "chrome" });
try {
  for (const icon of PNG_ICONS) {
    const png = await render(browser, square(icon.size, icon.scale, icon.tile));
    writeFileSync(new URL(icon.file, PUBLIC), png);
  }
  const favicons = [];
  for (const size of FAVICON_SIZES) {
    favicons.push({
      size,
      png: await render(browser, square(size, FAVICON_SCALE, false)),
    });
  }
  writeFileSync(new URL("favicon.ico", PUBLIC), ico(favicons));
  const og = await render(browser, {
    width: OG_IMAGE.width,
    height: OG_IMAGE.height,
    art: ogLogoUrl,
    artWidth: OG_IMAGE.width * OG_IMAGE.scale,
    tile: true,
  });
  writeFileSync(new URL(OG_IMAGE.file, PUBLIC), og);
} finally {
  await browser.close();
}

console.log("Icons written to public/.");
