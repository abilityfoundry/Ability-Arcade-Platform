import type { AccountCreated, ApiResult, Role } from "./api-types";
import { isAccountCreated, isApiError } from "./api-validation";
import { workerUrl } from "./config";

/**
 * A refused API call, keeping the status and the API's error code so a page
 * can tell "sign-up isn't finished" (403 account_required) from "this is the
 * other account type" (409 role_conflict) from a plain failure.
 */
export class ApiRequestError extends Error {
  constructor(
    readonly status: number,
    readonly code: string | undefined,
    message: string,
  ) {
    super(message);
    this.name = "ApiRequestError";
  }
}

/** The API error code of a failed call, if it was one. */
export function apiErrorCode(error: unknown): string | undefined {
  return error instanceof ApiRequestError ? error.code : undefined;
}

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
    throw new ApiRequestError(
      response.status,
      result.error?.error,
      result.error?.message || `Worker session failed (${response.status})`,
    );
  }
  return result.body;
}

/**
 * Sign-up: creates the account for the signed-in Firebase user, with the
 * chosen role. The API takes the identity and email from the ID token, so
 * the body carries the role only. Safe to repeat: an existing account with
 * the same role comes back as it is.
 */
export async function createAccount(
  idToken: string,
  role: Role,
): Promise<AccountCreated> {
  const response = await fetch(workerUrl("/v1/accounts"), {
    method: "POST",
    credentials: "include",
    headers: {
      "Content-Type": "application/json",
      Authorization: `Bearer ${idToken}`,
    },
    body: JSON.stringify({ role }),
  });
  const result = await readApiResult(response, isAccountCreated);
  if (!response.ok || result.body === null) {
    throw new ApiRequestError(
      response.status,
      result.error?.error,
      result.error?.message || `Sign-up failed (${response.status})`,
    );
  }
  return result.body;
}

/**
 * Read-only check for whether a session cookie is currently valid, by GETing
 * an existing, already-authorized endpoint and looking at the status —
 * never a new Worker route, never a side-effecting call. Used for the
 * frontend's cross-role redirect: a Caretaker page whose sign-in fails asks
 * whether the visitor is actually a signed-in Player, and sends them to the
 * Player dashboard instead of showing a Caretaker error.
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
 * Mirrors the API's deriveDisplayNameFromEmail (Server/cloudflare/worker/src/
 * accounts.ts), so a page can show the default display name from Firebase's
 * `user.email` without another request. Display only: the API's stored
 * display_name is what other people's requests and lists read.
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
