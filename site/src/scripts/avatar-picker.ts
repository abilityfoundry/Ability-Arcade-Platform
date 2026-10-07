/*
  "Your picture" on an account page (src/components/AvatarPicker.astro), for
  either account type: shows the current avatar, saves a built-in picture,
  shrinks and uploads a photo, and removes the avatar after asking. The
  account page script shows it once signed in and hides it on sign-out.
*/
import type { User } from "firebase/auth";
import type { ApiResult, Avatar, AvatarResult } from "./api-types";
import { AvatarPhotoError, shrinkPhoto } from "./avatar-image";
import {
  avatarSrc,
  fetchAccount,
  removeAvatar,
  saveAvatarPreset,
  uploadAvatarPhoto,
} from "./avatars";
import { AVATAR_PRESETS } from "../config/avatars";
import { byId, type StatusKind } from "./dom";

const section = byId("avatar-section");
const form = byId<HTMLFormElement>("avatar-form");
const currentImg = byId<HTMLImageElement>("avatar-current");
const currentText = byId("avatar-current-text");
const saveButton = byId<HTMLButtonElement>("avatar-save");
const uploadButton = byId<HTMLButtonElement>("avatar-upload");
const fileInput = byId<HTMLInputElement>("avatar-file");
const removeArea = byId("avatar-remove-area");
const removeButton = byId<HTMLButtonElement>("avatar-remove");
const statusEl = byId("avatar-status");

const role =
  section.dataset.accountType === "caretaker" ? "caretaker" : "player";
const TRY_AGAIN =
  "That didn't go through. Check your internet connection and try again.";

function setStatus(text: string, kind: StatusKind = ""): void {
  statusEl.textContent = text;
  statusEl.className = "note" + (kind ? ` auth-banner-${kind}` : "");
}

function announce(text: string, kind: StatusKind): void {
  setStatus(text, kind);
  statusEl.focus();
}

function describe(avatar: Avatar): string {
  if (avatar?.kind === "photo") return "You're using your own photo.";
  if (avatar?.kind === "preset") {
    const label = AVATAR_PRESETS.find((p) => p.preset === avatar.preset)?.label;
    return label ? `You're using the ${label.toLowerCase()}.` : "";
  }
  return "You haven't chosen a picture yet.";
}

function show(avatar: Avatar): void {
  currentImg.src = avatarSrc(avatar);
  currentText.textContent = describe(avatar);
  for (const input of form.querySelectorAll<HTMLInputElement>(
    'input[name="avatar-preset"]',
  )) {
    input.checked =
      avatar?.kind === "preset" && Number(input.value) === avatar.preset;
  }
  removeButton.hidden = avatar === null;
}

function setBusy(busy: boolean): void {
  for (const b of [saveButton, uploadButton, removeButton]) b.disabled = busy;
}

/** Says what happened to a change, in words, and focuses the status line. */
function report(result: ApiResult<AvatarResult>, done: string): void {
  if (result.status === 200 && result.body) {
    show(result.body.avatar);
    announce(done, "ok");
    return;
  }
  if (result.status === 401) {
    announce(
      "You've been signed out. Sign in again to change your picture.",
      "error",
    );
    return;
  }
  if (result.status === 429) {
    announce(
      "Your picture was changed several times just now. Wait a minute, then try again.",
      "error",
    );
    return;
  }
  // The API's own words for a photo it can't use (too large, not square…).
  const message =
    result.status >= 400 && result.status < 500 && result.error?.message;
  announce(message || TRY_AGAIN, "error");
}

async function run(
  work: () => Promise<ApiResult<AvatarResult>>,
  done: string,
): Promise<void> {
  setBusy(true);
  try {
    report(await work(), done);
  } catch (error) {
    announce(
      error instanceof AvatarPhotoError ? error.message : TRY_AGAIN,
      "error",
    );
  } finally {
    setBusy(false);
  }
}

form.addEventListener("submit", (event) => {
  event.preventDefault();
  const chosen = form.querySelector<HTMLInputElement>(
    'input[name="avatar-preset"]:checked',
  );
  if (!chosen) {
    announce("Choose one of the pictures first.", "error");
    return;
  }
  void run(
    () => saveAvatarPreset(role, Number(chosen.value)),
    "Your picture was saved.",
  );
});

uploadButton.addEventListener("click", () => fileInput.click());

fileInput.addEventListener("change", () => {
  const file = fileInput.files?.[0];
  fileInput.value = "";
  if (!file) return;
  setStatus("Preparing your photo…");
  void run(
    async () => uploadAvatarPhoto(role, await shrinkPhoto(file)),
    "Your photo was saved.",
  );
});

removeButton.addEventListener("click", () => {
  // Ask in place, so a stray press can't delete a photo.
  const question = document.createElement("span");
  question.textContent = "Remove your picture?";
  const confirm = document.createElement("button");
  confirm.type = "button";
  confirm.className = "btn btn-danger";
  confirm.textContent = "Remove";
  confirm.setAttribute("aria-label", "Remove, confirm");
  const keep = document.createElement("button");
  keep.type = "button";
  keep.className = "btn btn-ghost";
  keep.textContent = "Keep";
  const restore = () => {
    removeArea.replaceChildren(removeButton);
  };
  removeArea.replaceChildren(question, confirm, keep);
  confirm.focus();
  keep.addEventListener("click", () => {
    restore();
    removeButton.focus();
  });
  confirm.addEventListener("click", () => {
    restore();
    void run(() => removeAvatar(role), "Your picture was removed.");
  });
});

export async function showAvatarPicker(user: User): Promise<void> {
  section.hidden = false;
  setStatus("");
  try {
    const result = await fetchAccount(await user.getIdToken());
    if (result.status === 200 && result.body) {
      show(result.body.avatar);
      return;
    }
  } catch {
    // Falls through to the message below.
  }
  currentText.textContent = "";
  setStatus(
    "Your picture couldn't be loaded. Reload the page to try again.",
    "error",
  );
}

export function hideAvatarPicker(): void {
  section.hidden = true;
  setStatus("");
}
