import { CARETAKER_COOKIE_NAME } from "./constants";
import type { Env } from "./constants";
import {
  authenticateRequest,
  AuthError,
  issueSessionCookieValue,
  sessionClearCookie,
  sessionSetCookie,
  verifyFirebaseIdToken,
} from "./auth";
import { resolveCaretakerIdForFirebaseUid, resolvePlayerIdForFirebaseUid } from "./identity";
import { listEvents, listSessions, playerSummary } from "./d1";
import { errorResponse, json } from "./http";
import { ValidationError } from "./validate";
import type * as jose from "jose";

export async function handleAuthSession(
  request: Request,
  env: Env,
  getKey?: jose.JWTVerifyGetKey
): Promise<Response> {
  const raw = await request.text();
  let body: unknown;
  try {
    body = JSON.parse(raw || "{}");
  } catch {
    throw new ValidationError("Request body must be JSON.");
  }
  const token =
    isRecord(body) && typeof body.idToken === "string"
      ? body.idToken
      : isRecord(body) && typeof body.firebaseIdToken === "string"
        ? body.firebaseIdToken
        : "";
  if (!token) throw new ValidationError("idToken is required.");

  const { sub: firebaseUid, email } = await verifyFirebaseIdToken(token, env.FIREBASE_PROJECT_ID, getKey);
  const playerId = await resolvePlayerIdForFirebaseUid(env, firebaseUid, email);
  const cookie = await issueSessionCookieValue(playerId, env.SESSION_SECRET);
  const secure = new URL(request.url).protocol === "https:";
  return json(
    { playerId, expiresInSec: 3600 },
    200,
    { "Set-Cookie": sessionSetCookie(cookie, secure) }
  );
}

export async function handleLogout(request: Request): Promise<Response> {
  const secure = new URL(request.url).protocol === "https:";
  return json({ ok: true }, 200, { "Set-Cookie": sessionClearCookie(secure) });
}

/**
 * Caretaker equivalent of handleAuthSession: exchanges a Firebase ID token for
 * an internal caretaker_id + session cookie, on its own cookie name so a
 * caretaker session never collides with a player session. No Caretaker UI
 * consumes this yet — this establishes the identity resolution path per the
 * Player/Caretaker architecture split.
 */
export async function handleCaretakerAuthSession(
  request: Request,
  env: Env,
  getKey?: jose.JWTVerifyGetKey
): Promise<Response> {
  const raw = await request.text();
  let body: unknown;
  try {
    body = JSON.parse(raw || "{}");
  } catch {
    throw new ValidationError("Request body must be JSON.");
  }
  const token =
    isRecord(body) && typeof body.idToken === "string"
      ? body.idToken
      : isRecord(body) && typeof body.firebaseIdToken === "string"
        ? body.firebaseIdToken
        : "";
  if (!token) throw new ValidationError("idToken is required.");

  const { sub: firebaseUid, email } = await verifyFirebaseIdToken(token, env.FIREBASE_PROJECT_ID, getKey);
  const caretakerId = await resolveCaretakerIdForFirebaseUid(env, firebaseUid, email);
  const cookie = await issueSessionCookieValue(caretakerId, env.SESSION_SECRET);
  const secure = new URL(request.url).protocol === "https:";
  return json(
    { caretakerId, expiresInSec: 3600 },
    200,
    { "Set-Cookie": sessionSetCookie(cookie, secure, CARETAKER_COOKIE_NAME) }
  );
}

export async function handleCaretakerLogout(request: Request): Promise<Response> {
  const secure = new URL(request.url).protocol === "https:";
  return json({ ok: true }, 200, { "Set-Cookie": sessionClearCookie(secure, CARETAKER_COOKIE_NAME) });
}

export async function handleMeSessions(
  request: Request,
  env: Env,
  getKey?: jose.JWTVerifyGetKey
): Promise<Response> {
  const auth = await authenticateRequest(request, env, getKey);
  const rows = await listSessions(env, auth.playerId);
  return json({ sessions: rows.results ?? [] });
}

export async function handleMeEvents(
  request: Request,
  env: Env,
  getKey?: jose.JWTVerifyGetKey
): Promise<Response> {
  const auth = await authenticateRequest(request, env, getKey);
  const rows = await listEvents(env, auth.playerId);
  return json({ events: rows.results ?? [] });
}

export async function handleMeSummary(
  request: Request,
  env: Env,
  getKey?: jose.JWTVerifyGetKey
): Promise<Response> {
  const auth = await authenticateRequest(request, env, getKey);
  const summary = await playerSummary(env, auth.playerId);
  return json({ playerId: auth.playerId, ...summary });
}

export function mapHandlerError(err: unknown): Response {
  if (err instanceof AuthError) {
    return errorResponse(401, err.code, err.message);
  }
  if (err instanceof ValidationError) {
    return errorResponse(400, "invalid_request", err.message);
  }
  const message = err instanceof Error ? err.message : "Internal error.";
  return errorResponse(500, "internal_error", message);
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}
