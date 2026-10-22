import type { APIRoute } from "astro";
import { PUBLIC_BUILD_COMMIT, PUBLIC_SITE_ENV } from "astro:env/client";

/*
  Which build is deployed here. The post-deploy smoke test
  (scripts/smoke-test.ts) reads it to confirm that the commit CI just built is
  the one serving this address, in the environment it was built for.
  Prerendered, so the values are fixed at build time.
*/
export const prerender = true;

export const GET: APIRoute = () =>
  Response.json({
    env: PUBLIC_SITE_ENV,
    commit: PUBLIC_BUILD_COMMIT,
    builtAt: new Date().toISOString(),
  });
