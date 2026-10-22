/*
  The website's side of headset pairing and the Headsets list, for either
  account type. Only the session cookie is used, so this module never loads
  Firebase: a link page works for whoever is signed in to the site as that
  page's role.

  The routes (Server/cloudflare/worker/README.md, "Headsets"): Players under
  /v1/me/…, Caretakers under /v1/caretaker/….
*/
import type {
  ApiResult,
  DeviceAnswer,
  DeviceAuthorizationPreview,
  OwnedDevices,
  Role,
} from "./api-types";
import {
  isDeviceAnswer,
  isDeviceAuthorizationPreview,
  isOkResult,
  isOwnedDevices,
} from "./api-validation";
import type { OkResult } from "./api-types";
import { workerUrl } from "./config";
import { readApiResult } from "./session-exchange";

/** 20 consonants, as the API uses: no vowels (no words), no 0/O or 1/I. */
const CODE_ALPHABET = "BCDFGHJKLMNPQRSTVWXZ";

/**
 * "bcdf ghjk", "BCDF-GHJK" → "BCDF-GHJK"; null if it can't be a headset code.
 * Matches normalizeUserCode in Server/cloudflare/worker/src/devices.ts.
 */
export function normalizeCode(input: string | null | undefined): string | null {
  if (!input) return null;
  const code = input.toUpperCase().replace(/[\s-]/g, "");
  if (code.length !== 8) return null;
  for (const ch of code) if (!CODE_ALPHABET.includes(ch)) return null;
  return `${code.slice(0, 4)}-${code.slice(4)}`;
}

const base = (role: Role) => (role === "player" ? "/v1/me" : "/v1/caretaker");

async function call<T>(
  path: string,
  isBody: (value: unknown) => value is T,
  method: "GET" | "POST" | "DELETE" = "GET",
): Promise<ApiResult<T> & { retryAfterSec?: number }> {
  const response = await fetch(workerUrl(path), {
    method,
    credentials: "include",
  });
  const retryAfter = Number(response.headers.get("Retry-After"));
  const result = await readApiResult(response, isBody);
  return Number.isFinite(retryAfter) && retryAfter > 0
    ? { ...result, retryAfterSec: retryAfter }
    : result;
}

export function previewCode(role: Role, code: string) {
  return call<DeviceAuthorizationPreview>(
    `${base(role)}/device-authorizations/${encodeURIComponent(code)}`,
    isDeviceAuthorizationPreview,
  );
}

export function answerCode(
  role: Role,
  code: string,
  answer: "approve" | "deny",
) {
  return call<DeviceAnswer>(
    `${base(role)}/device-authorizations/${encodeURIComponent(code)}/${answer}`,
    isDeviceAnswer,
    "POST",
  );
}

export function listHeadsets(role: Role) {
  return call<OwnedDevices>(`${base(role)}/devices`, isOwnedDevices);
}

export function removeHeadset(role: Role, deviceId: string) {
  return call<OkResult>(
    `${base(role)}/devices/${encodeURIComponent(deviceId)}`,
    isOkResult,
    "DELETE",
  );
}

/** Each account type's pairing page, and where to go back to after signing in. */
export const LINK_PAGE: Record<Role, "player-link" | "caretaker-link"> = {
  player: "player-link",
  caretaker: "caretaker-link",
};

/**
 * Where a sign-in or sign-up page should send someone who came from a link
 * page: back to it, with the code, when `?next=` names this role's link page.
 * Only that page is honored, so `?next=` can't send anyone off-site.
 */
export function linkReturn(role: Role, search: string): string | null {
  const params = new URLSearchParams(search);
  if (params.get("next") !== LINK_PAGE[role]) return null;
  const code = normalizeCode(params.get("code"));
  return `/${LINK_PAGE[role]}${code ? `?code=${code}` : ""}`;
}
