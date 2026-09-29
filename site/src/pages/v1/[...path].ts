import type { APIRoute } from "astro";
import { env } from "cloudflare:workers";

export const prerender = false;

/**
 * Forwards /v1/* to the API Worker through the `API` service binding
 * (wrangler.jsonc). The browser only ever talks to this origin, so the API's
 * HttpOnly session cookie (set without a Domain attribute) lands on
 * abilityarcade.com as a first-party cookie and comes back on every request —
 * no third-party-cookie blocking, no CORS. Method, headers, body and query go
 * through unchanged, and the API's response comes back as it is.
 */
export const ALL: APIRoute = async ({ request }) => {
  const response = await env.API.fetch(request, { redirect: "manual" });
  return new Response(response.body, response);
};
