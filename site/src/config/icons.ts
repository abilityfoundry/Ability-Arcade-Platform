/*
  The site's icons (browser tab, iOS and Android home screens) and its social
  share preview image.

  The icons are drawn from public/img/ability-arcade-mark.svg and the preview
  from public/img/ability-arcade-logo-on-dark.svg, by
  scripts/generate-icons.ts (`npm run icons`). Re-run it whenever either
  changes, and commit what it writes. test/icons.test.ts fails if a generated
  file is missing, the wrong size, or older than its source.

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

/** A social share preview image (og:image), 1200×630 as the platforms ask. */
export const OG_IMAGE = {
  file: "og-image.png",
  width: 1200,
  height: 630,
  /** Logo width as a share of the image width. */
  scale: 0.64,
  alt: "Ability Arcade",
} as const;

/*
  In the full logo the joystick ends before this x (in the logo's units) and
  the wordmark starts after it. The outline is clipped here, so the white
  letters aren't thickened by an outline in their own color.
*/
const LOGO_JOYSTICK_END = 680;

interface SvgParts {
  x: number;
  y: number;
  width: number;
  height: number;
  defs: string;
  body: string;
}

function parseSvg(svg: string): SvgParts {
  const viewBox = /viewBox="([\d.\s-]+)"/.exec(svg)?.[1];
  const defs = /<defs>([\s\S]*?)<\/defs>/.exec(svg)?.[1];
  const body = /<\/defs>([\s\S]*)<\/svg>/.exec(svg)?.[1];
  if (!viewBox || defs === undefined || body === undefined) {
    throw new Error("The logo SVG needs a viewBox and a <defs> block.");
  }
  const [x, y, width, height] = viewBox.trim().split(/\s+/).map(Number);
  return { x, y, width, height, defs, body: body.trim() };
}

const round = (n: number) => Math.round(n * 100) / 100;

/**
 * The artwork drawn twice: once through a filter that turns its silhouette
 * into a wider white shape (optionally clipped to `outlineBelowX`), then
 * normally on top. The artwork's own <style> and shapes are kept as they are.
 */
function outlined(
  { defs, body }: SvgParts,
  viewBox: [number, number, number, number],
  outlineBelowX?: number,
): string {
  const [left, top, width, height] = viewBox.map(round);
  const clip =
    outlineBelowX === undefined
      ? ""
      : `
    <clipPath id="outline-area">
      <rect x="${left}" y="${top}" width="${round(outlineBelowX - left)}" height="${height}"/>
    </clipPath>`;
  const clipAttr =
    outlineBelowX === undefined ? "" : ' clip-path="url(#outline-area)"';

  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${left} ${top} ${width} ${height}">
  <defs>${defs}
    <filter id="outline" x="-10%" y="-10%" width="120%" height="120%">
      <feMorphology in="SourceAlpha" operator="dilate" radius="${OUTLINE_WIDTH}" result="grown"/>
      <feFlood flood-color="${ICON_OUTLINE}"/>
      <feComposite in2="grown" operator="in"/>
    </filter>${clip}
    <g id="art">${body}</g>
  </defs>
  <use href="#art" filter="url(#outline)"${clipAttr}/>
  <use href="#art"/>
</svg>
`;
}

/** The square, outlined tab icon (public/icon.svg), from the mark's SVG. */
export function buildIconSvg(markSvg: string): string {
  const mark = parseSvg(markSvg);
  const side = Math.max(mark.width, mark.height) + OUTLINE_WIDTH * 2;
  return outlined(mark, [
    mark.x - (side - mark.width) / 2,
    mark.y - (side - mark.height) / 2,
    side,
    side,
  ]);
}

/** The full on-dark logo with only its joystick outlined, for OG_IMAGE. */
export function buildOgLogoSvg(logoOnDarkSvg: string): string {
  const logo = parseSvg(logoOnDarkSvg);
  const pad = OUTLINE_WIDTH;
  return outlined(
    logo,
    [logo.x - pad, logo.y - pad, logo.width + pad * 2, logo.height + pad * 2],
    LOGO_JOYSTICK_END,
  );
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
