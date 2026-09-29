/*
  The web app manifest, built from src/config/icons.ts so its colors and icon
  list can't drift from the files and the theme. Prerendered to a static file.
*/
import type { APIRoute } from "astro";
import { webManifest } from "../config/icons";
import { THEME_COLOR } from "../config/theme";
import { SITE_DESCRIPTION, SITE_NAME } from "../lib/seo";

export const prerender = true;

export const GET: APIRoute = () =>
  new Response(
    JSON.stringify(
      webManifest({
        name: SITE_NAME,
        description: SITE_DESCRIPTION,
        themeColor: THEME_COLOR.light,
      }),
      null,
      2,
    ),
    { headers: { "Content-Type": "application/manifest+json" } },
  );
