/*
  Writes the site's icons from the mark. See src/config/icons.ts.

    npm run icons

  Renders with the Chrome already on the machine (the same one the browser
  tests use), so the PNGs match how browsers draw the SVG. Commit the output.
*/
import { readFileSync, writeFileSync } from "node:fs";
import { chromium, type Page } from "@playwright/test";
import {
  buildIconSvg,
  FAVICON_SCALE,
  FAVICON_SIZES,
  ICON_BACKGROUND,
  PNG_ICONS,
} from "../src/config/icons.ts";

const PUBLIC = new URL("../public/", import.meta.url);

const iconSvg = buildIconSvg(
  readFileSync(new URL("img/ability-arcade-mark.svg", PUBLIC), "utf8"),
);
writeFileSync(new URL("icon.svg", PUBLIC), iconSvg);

const dataUrl = `data:image/svg+xml;base64,${Buffer.from(iconSvg).toString("base64")}`;

async function render(
  page: Page,
  size: number,
  scale: number,
  tile: boolean,
): Promise<Buffer> {
  await page.setViewportSize({ width: size, height: size });
  const mark = Math.round(size * scale);
  await page.setContent(
    `<body style="margin:0;width:${size}px;height:${size}px;display:grid;place-items:center;background:${tile ? ICON_BACKGROUND : "transparent"}">
      <img src="${dataUrl}" width="${mark}" height="${mark}" alt="">
    </body>`,
  );
  await page.locator("img").evaluate((img: HTMLImageElement) => img.decode());
  return page.screenshot({ omitBackground: !tile });
}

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
  const page = await browser.newPage();
  for (const icon of PNG_ICONS) {
    const png = await render(page, icon.size, icon.scale, icon.tile);
    writeFileSync(new URL(icon.file, PUBLIC), png);
  }
  const favicons = [];
  for (const size of FAVICON_SIZES) {
    favicons.push({
      size,
      png: await render(page, size, FAVICON_SCALE, false),
    });
  }
  writeFileSync(new URL("favicon.ico", PUBLIC), ico(favicons));
} finally {
  await browser.close();
}

console.log("Icons written to public/.");
