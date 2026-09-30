/*
  Avatars on the website: showing one, and the requests that change it.
  The built-in pictures are the site's own files (public/avatars/); a photo
  comes from the API, through the same-origin /v1 proxy, so the session
  cookie goes with it and only people allowed to see it can.
*/
import type {
  AccountProfile,
  ApiResult,
  Avatar,
  AvatarResult,
  Role,
} from "./api-types";
import { isAccountProfile, isAvatarResult } from "./api-validation";
import { AVATAR_PRESETS, NO_AVATAR_SRC } from "../config/avatars";
import { workerUrl } from "./config";
import { readApiResult } from "./session-exchange";

/** The picture to show for an avatar; a neutral placeholder for none. */
export function avatarSrc(avatar: Avatar): string {
  if (avatar?.kind === "photo") return workerUrl(avatar.url);
  if (avatar?.kind === "preset")
    return (
      AVATAR_PRESETS.find((p) => p.preset === avatar.preset)?.src ??
      NO_AVATAR_SRC
    );
  return NO_AVATAR_SRC;
}

/**
 * An avatar image. Decorative (alt="") by default, because it sits next to
 * the person's name, which already says who it is.
 */
export function avatarImage(
  avatar: Avatar,
  size: "small" | "large" = "small",
  alt = "",
): HTMLImageElement {
  const img = document.createElement("img");
  img.className = `avatar avatar-${size}`;
  img.src = avatarSrc(avatar);
  img.alt = alt;
  img.width = size === "large" ? 96 : 48;
  img.height = img.width;
  img.decoding = "async";
  // A photo that can't be loaded any more (removed, or the link ended)
  // falls back to the placeholder rather than a broken image.
  img.addEventListener("error", () => {
    if (!img.src.endsWith(NO_AVATAR_SRC)) img.src = NO_AVATAR_SRC;
  });
  return img;
}

function avatarPath(role: Role): string {
  return role === "player" ? "/v1/me/avatar" : "/v1/caretaker/avatar";
}

async function send(
  role: Role,
  method: "PUT" | "DELETE",
  body?: { type: string; data: BodyInit },
): Promise<ApiResult<AvatarResult>> {
  const response = await fetch(workerUrl(avatarPath(role)), {
    method,
    credentials: "include",
    ...(body
      ? { headers: { "Content-Type": body.type }, body: body.data }
      : {}),
  });
  return readApiResult(response, isAvatarResult);
}

export function saveAvatarPreset(
  role: Role,
  preset: number,
): Promise<ApiResult<AvatarResult>> {
  return send(role, "PUT", {
    type: "application/json",
    data: JSON.stringify({ preset }),
  });
}

/** Uploads a photo already shrunk by avatar-image.ts shrinkPhoto. */
export function uploadAvatarPhoto(
  role: Role,
  photo: Blob,
): Promise<ApiResult<AvatarResult>> {
  return send(role, "PUT", { type: photo.type, data: photo });
}

export function removeAvatar(role: Role): Promise<ApiResult<AvatarResult>> {
  return send(role, "DELETE");
}

/** The signed-in account, including its avatar. Needs a Firebase ID token. */
export async function fetchAccount(
  idToken: string,
): Promise<ApiResult<AccountProfile>> {
  const response = await fetch(workerUrl("/v1/account"), {
    headers: { Authorization: `Bearer ${idToken}` },
  });
  return readApiResult(response, isAccountProfile);
}
