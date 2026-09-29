/*
  The site's icons: browser tab, iOS home screen, and Android home screen.

  All of them are drawn from one source, public/img/ability-arcade-mark.svg,
  by scripts/generate-icons.ts (`npm run icons`). Re-run it whenever the mark
  changes, and commit what it writes. test/icons.test.ts fails if a generated
  file is missing or the wrong size.

  The mark is mostly navy, which disappears on a dark browser tab and on the
  navy home-screen tile. Every icon therefore draws a white outline around the
  mark's silhouette. On a light tab the outline is invisible, so one version
  works in both.

  No imports: scripts/generate-icons.ts runs this file in Node directly.
*/

/** Home-screen tile color: the palette navy, --aa-blue-900 in theme.css. */
export const ICON_BACKGROUND = "#0d2c4c";

/** The outline around the mark's silhouette. */
const ICON_OUTLINE = "#ffffff";

/** Outline width, in the mark's own units (it is about 716 units tall). */
const OUTLINE_WIDTH = 30;

export interface PngIcon {
  /** Path under public/, which is also the URL path. */
  file: string;
  size: number;
  /** Outlined mark's height as a share of the icon's height. */
  scale: number;
  /** Tiles fill with ICON_BACKGROUND; tab icons stay transparent. */
  tile: boolean;
}

/** Tab icons, packed into /favicon.ico for browsers and crawlers without SVG. */
export const FAVICON_SIZES = [16, 32, 48] as const;

export const FAVICON_SCALE = 1;

/*
  iOS fills transparency with black, so its icon is a solid tile, and rounds
  the corners itself. Android's maskable icon may be cropped to a circle, so
  its mark stays inside the central 80% safe zone.
*/
export const PNG_ICONS: readonly PngIcon[] = [
  { file: "apple-touch-icon.png", size: 180, scale: 0.68, tile: true },
  { file: "icon-192.png", size: 192, scale: 0.68, tile: true },
  { file: "icon-512.png", size: 512, scale: 0.68, tile: true },
  { file: "icon-maskable-512.png", size: 512, scale: 0.52, tile: true },
];

/** The <link> tags BaseLayout puts in every page's <head>. */
export const HEAD_ICON_LINKS = [
  { rel: "icon", href: "/favicon.ico", sizes: "32x32" },
  { rel: "icon", href: "/icon.svg", type: "image/svg+xml" },
  { rel: "apple-touch-icon", href: "/apple-touch-icon.png" },
  { rel: "manifest", href: "/manifest.webmanifest" },
] as const;

/**
 * The square, outlined tab icon (public/icon.svg), built from the mark's SVG.
 * The mark's own <style> and shapes are kept as they are, drawn twice: once
 * through a filter that turns its silhouette into a wider white shape, then
 * normally on top.
 */
export function buildIconSvg(markSvg: string): string {
  const viewBox = /viewBox="([\d.\s-]+)"/.exec(markSvg)?.[1];
  const defs = /<defs>([\s\S]*?)<\/defs>/.exec(markSvg)?.[1];
  const body = /<\/defs>([\s\S]*)<\/svg>/.exec(markSvg)?.[1];
  if (!viewBox || defs === undefined || body === undefined) {
    throw new Error("The mark SVG needs a viewBox and a <defs> block.");
  }
  const [x, y, width, height] = viewBox.trim().split(/\s+/).map(Number);
  const side = Math.max(width, height) + OUTLINE_WIDTH * 2;
  const left = x - (side - width) / 2;
  const top = y - (side - height) / 2;
  const round = (n: number) => Math.round(n * 100) / 100;

  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${round(left)} ${round(top)} ${round(side)} ${round(side)}">
  <defs>${defs}
    <filter id="outline" x="-10%" y="-10%" width="120%" height="120%">
      <feMorphology in="SourceAlpha" operator="dilate" radius="${OUTLINE_WIDTH}" result="grown"/>
      <feFlood flood-color="${ICON_OUTLINE}"/>
      <feComposite in2="grown" operator="in"/>
    </filter>
    <g id="mark">${body.trim()}</g>
  </defs>
  <use href="#mark" filter="url(#outline)"/>
  <use href="#mark"/>
</svg>
`;
}

/** The web app manifest: home-screen name and icons only. */
export function webManifest(site: {
  name: string;
  description: string;
  themeColor: string;
}) {
  return {
    name: site.name,
    short_name: site.name,
    description: site.description,
    start_url: "/",
    // A normal browser window: the site is a website, not an installed app.
    display: "browser",
    theme_color: site.themeColor,
    background_color: ICON_BACKGROUND,
    icons: [
      {
        src: "/icon.svg",
        type: "image/svg+xml",
        sizes: "any",
        purpose: "any",
      },
      ...PNG_ICONS.filter((icon) => icon.file.startsWith("icon-")).map(
        (icon) => ({
          src: `/${icon.file}`,
          type: "image/png",
          sizes: `${icon.size}x${icon.size}`,
          purpose: icon.file.includes("maskable") ? "maskable" : "any",
        }),
      ),
    ],
  };
}
