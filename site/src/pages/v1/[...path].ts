import type { APIRoute } from "astro";
import { env } from "cloudflare:workers";

export const prerender = false;

/**
 * Forwards /v1/* to the API Worker. The browser only ever talks to this
 * origin, so the API's HttpOnly session cookie (set without a Domain
 * attribute) lands on abilityarcade.com as a first-party cookie and comes
 * back on every request — no third-party-cookie blocking, no CORS.
 */
export const ALL: APIRoute = async ({ request, url }) => {
  const upstream = new URL(url.pathname + url.search, env.API_ORIGIN);
  const response = await fetch(new Request(upstream, request), {
    redirect: "manual",
  });
  return new Response(response.body, response);
};
