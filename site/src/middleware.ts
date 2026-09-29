/*
  Adds the site-wide headers to responses the Worker makes itself: the 404
  page and the /v1 proxy. Prerendered pages and other files are served as
  they are and get the same headers from _headers instead (see
  src/config/security.ts). Headers a response already has, such as ones the
  API sets, are left as they are.
*/
import { defineMiddleware } from "astro:middleware";
import { PUBLIC_SITE_ENV } from "astro:env/client";
import { SECURITY_HEADERS } from "./config/security";
import { searchHeaders } from "./config/site-env";

const SITE_HEADERS = { ...SECURITY_HEADERS, ...searchHeaders(PUBLIC_SITE_ENV) };

export const onRequest = defineMiddleware(async (context, next) => {
  const response = await next();
  if (context.isPrerendered) return response;

  // A fetched response's headers are read-only, so copy it first.
  const out = new Response(response.body, response);
  for (const [name, value] of Object.entries(SITE_HEADERS)) {
    if (!out.headers.has(name)) out.headers.set(name, value);
  }
  return out;
});
