import type { Env } from "./constants";
import { applyCors, corsHeaders, errorResponse, parseAllowedOrigins } from "./http";
import { handleAuthSession, handleLogout, handleMeEvents, handleMeSessions, handleMeSummary, mapHandlerError } from "./handlers";
import { handleGetSave, handlePutSave } from "./save";
import { handleSync } from "./sync";
import type * as jose from "jose";

export { verifyFirebaseIdToken } from "./auth";
export type { Env };

export default {
  async fetch(request: Request, env: Env): Promise<Response> {
    return handleRequest(request, env);
  },
};

export async function handleRequest(
  request: Request,
  env: Env,
  getKey?: jose.JWTVerifyGetKey
): Promise<Response> {
  const origin = request.headers.get("Origin");
  const allowed = parseAllowedOrigins(env.ALLOWED_ORIGINS);
  const url = new URL(request.url);

  if (request.method === "OPTIONS") {
    return new Response(null, { status: 204, headers: corsHeaders(origin, allowed) });
  }

  try {
    const response = await route(url, request, env, getKey);
    return applyCors(response, origin, allowed);
  } catch (err) {
    return applyCors(mapHandlerError(err), origin, allowed);
  }
}

async function route(
  url: URL,
  request: Request,
  env: Env,
  getKey?: jose.JWTVerifyGetKey
): Promise<Response> {
  const path = url.pathname.replace(/\/+$/, "") || "/";
  const method = request.method.toUpperCase();

  if (path === "/v1/auth/session" && method === "POST") {
    return handleAuthSession(request, env, getKey);
  }
  if (path === "/v1/auth/logout" && method === "POST") {
    return handleLogout(request);
  }
  if ((path === "/v1/save" || path === "/v1/me/save") && method === "GET") {
    return handleGetSave(request, env, getKey);
  }
  if (path === "/v1/save" && method === "PUT") {
    return handlePutSave(request, env, getKey);
  }
  if (path === "/v1/sync" && method === "POST") {
    return handleSync(request, env, getKey);
  }
  if (path === "/v1/me/sessions" && method === "GET") {
    return handleMeSessions(request, env, getKey);
  }
  if (path === "/v1/me/events" && method === "GET") {
    return handleMeEvents(request, env, getKey);
  }
  if (path === "/v1/me/summary" && method === "GET") {
    return handleMeSummary(request, env, getKey);
  }

  return errorResponse(404, "not_found", "Unknown route.");
}
