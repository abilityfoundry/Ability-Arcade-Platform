import type { ApiResult } from "./api-types";
import { isApiError } from "./api-validation";
import { workerUrl } from "./config";

/** Shared by both login modes; used only for the small "no tokens leaked
 *  into localStorage" self-check, not for reading the session itself. */
const SENSITIVE_KEY_PATTERN =
  /idtoken|id_token|firebase:auth|xogo_session|xogo_caretaker_session|bearer/i;

/** Keep transport errors separate from validated success data. */
export async function readApiResult<T>(
  response: Response,
  isBody: (value: unknown) => value is T,
): Promise<ApiResult<T>> {
  const text = await response.text();
  let value: unknown = null;
  let raw: string | undefined;
  if (text) {
    try {
      value = JSON.parse(text);
    } catch {
      raw = text;
    }
  }
  if (!response.ok) {
    return {
      status: response.status,
      body: null,
      ...(isApiError(value) ? { error: value } : {}),
      ...(raw !== undefined ? { raw } : {}),
    };
  }
  if (!isBody(value)) {
    throw new Error("Invalid response from the server. Please try again.");
  }
  return { status: response.status, body: value };
}

/**
 * POSTs a Firebase ID token to a Worker session endpoint and returns the
 * validated session (`{ playerId, ... }` or `{ caretakerId, ... }`). Shared by
 * Player (`/v1/auth/session`) and Caretaker (`/v1/caretaker/auth/session`) —
 * this helper doesn't know which identity space the endpoint resolves into;
 * the caller does, by passing the matching validator.
 */
export async function exchangeIdTokenForSession<T>(
  sessionPath: string,
  idToken: string,
  isSession: (value: unknown) => value is T,
): Promise<T> {
  const response = await fetch(workerUrl(sessionPath), {
    method: "POST",
    credentials: "include",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ idToken }),
  });
  const result = await readApiResult(response, isSession);
  if (!response.ok || result.body === null) {
    throw new Error(
      result.error?.message || `Worker session failed (${response.status})`,
    );
  }
  return result.body;
}

/**
 * Read-only check for whether a session cookie is currently valid, by GETing
 * an existing, already-authorized endpoint and looking at the status —
 * never a new Worker route, never a side-effecting call. Used for the
 * frontend's cross-role redirect: e.g. a Player page hits a 401 on its own
 * session and wants to know whether the visitor is actually a signed-in
 * Caretaker (and should be sent there instead of shown a Player login form).
 */
export async function probeSession(path: string): Promise<boolean> {
  try {
    const response = await fetch(workerUrl(path), {
      method: "GET",
      credentials: "include",
    });
    return response.status === 200;
  } catch {
    return false;
  }
}

/**
 * Mirrors identity.ts's deriveDisplayNameFromEmail exactly, for the one
 * place the frontend needs a display name the Worker can't hand back: there
 * is no "get my own Caretaker/Player profile" endpoint, only Firebase's own
 * `user.email` client-side. This is a display-only fallback, not a second
 * source of truth — the Worker's stored display_name (editable later) is
 * what other people's requests/lists ultimately read.
 */
export function deriveDisplayNameFromEmail(
  email: string | null | undefined,
): string {
  if (!email) return "";
  const at = email.indexOf("@");
  return at > 0 ? email.slice(0, at) : email;
}

export function localStorageHasSensitiveKeys(): string[] {
  const hits: string[] = [];
  for (let i = 0; i < localStorage.length; i++) {
    const key = localStorage.key(i) || "";
    if (SENSITIVE_KEY_PATTERN.test(key)) {
      hits.push(key);
    }
  }
  return hits;
}
