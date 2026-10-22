/*
  "Delete your account" on an account page
  (src/components/DeleteAccountSection.astro), for either account type.
  Asks in place, gets a fresh sign-in (the password again, only when the
  last sign-in is more than a few minutes old), asks the API to delete,
  then signs out and sends the person to /delete-account, which shows
  progress until the deletion is finished.
*/
import {
  EmailAuthProvider,
  reauthenticateWithCredential,
  type User,
} from "firebase/auth";
import {
  clearLocalAccountData,
  needsPasswordAgain,
  rememberReceipt,
  requestAccountDeletion,
} from "./account-deletion";
import { byId, type StatusKind } from "./dom";

const section = byId("delete-section");
const heading = byId("delete-heading");
const form = byId<HTMLFormElement>("delete-form");
const passwordArea = byId("delete-password-area");
const passwordInput = byId<HTMLInputElement>("delete-password");
const actions = byId("delete-actions");
const deleteButton = byId<HTMLButtonElement>("delete-button");
const statusEl = byId("delete-status");

const TRY_AGAIN =
  "That didn't go through. Check your internet connection and try again.";

let currentUser: User | null = null;
let signOut: () => Promise<void> = async () => undefined;

function announce(text: string, kind: StatusKind): void {
  statusEl.textContent = text;
  statusEl.className = "note" + (kind ? ` auth-banner-${kind}` : "");
  statusEl.focus();
}

function restoreButton(): void {
  actions.replaceChildren(deleteButton);
  deleteButton.disabled = false;
}

function passwordMessage(error: unknown): string {
  const code = (error as { code?: unknown })?.code;
  if (
    code === "auth/wrong-password" ||
    code === "auth/invalid-credential" ||
    code === "auth/invalid-login-credentials"
  )
    return "That password isn't right. Check it and try again.";
  if (code === "auth/too-many-requests")
    return "There have been too many attempts. Wait a few minutes, then try again.";
  if (code === "auth/network-request-failed") return TRY_AGAIN;
  return "Your password couldn't be checked. Try again.";
}

/** A Firebase ID token from a sign-in recent enough to delete with. */
async function freshToken(user: User): Promise<string | null> {
  const { authTime } = await user.getIdTokenResult();
  if (!needsPasswordAgain(Date.parse(authTime) / 1000)) {
    return user.getIdToken(true);
  }
  if (passwordArea.hidden || !passwordInput.value) {
    passwordArea.hidden = false;
    passwordInput.focus();
    announce("Enter your password, then press Delete my account.", "");
    return null;
  }
  if (!user.email) throw new Error("no email");
  await reauthenticateWithCredential(
    user,
    EmailAuthProvider.credential(user.email, passwordInput.value),
  );
  passwordInput.value = "";
  return user.getIdToken(true);
}

async function deleteNow(): Promise<void> {
  const user = currentUser;
  if (!user) return;
  deleteButton.disabled = true;
  let token: string | null;
  try {
    token = await freshToken(user);
  } catch (error) {
    restoreButton();
    announce(passwordMessage(error), "error");
    return;
  }
  if (!token) {
    restoreButton();
    return;
  }
  try {
    const result = await requestAccountDeletion(token);
    if (!result.body) {
      restoreButton();
      if (result.error?.error === "recent_sign_in_required") {
        passwordArea.hidden = false;
        passwordInput.focus();
        announce(
          "Enter your password to confirm it's you, then try again.",
          "error",
        );
        return;
      }
      announce(result.error?.message || TRY_AGAIN, "error");
      return;
    }
    if (result.body.receipt) rememberReceipt(result.body.receipt);
    clearLocalAccountData();
    await signOut().catch(() => undefined);
    window.location.assign(
      `/delete-account?status=${result.body.status === "deleted" ? "deleted" : "started"}`,
    );
  } catch {
    restoreButton();
    announce(TRY_AGAIN, "error");
  }
}

form.addEventListener("submit", (event) => {
  event.preventDefault();
  // Ask in place first.
  const question = document.createElement("span");
  question.textContent = "Delete your account? This can't be undone.";
  const confirm = document.createElement("button");
  confirm.type = "button";
  confirm.className = "btn btn-danger";
  confirm.textContent = "Delete";
  confirm.setAttribute("aria-label", "Delete, confirm");
  const keep = document.createElement("button");
  keep.type = "button";
  keep.className = "btn btn-ghost";
  keep.textContent = "Keep";
  actions.replaceChildren(question, confirm, keep);
  confirm.focus();
  keep.addEventListener("click", () => {
    restoreButton();
    deleteButton.focus();
  });
  confirm.addEventListener("click", () => {
    confirm.disabled = true;
    keep.disabled = true;
    void deleteNow();
  });
});

/**
 * Shows the section for a signed-in account. `logout` is the page's own
 * sign-out (the session cookie and Firebase).
 */
export function showDeleteAccount(
  user: User,
  logout: () => Promise<void>,
  focus = false,
): void {
  currentUser = user;
  signOut = logout;
  section.hidden = false;
  restoreButton();
  if (focus) {
    section.scrollIntoView();
    heading.focus();
  }
}

export function hideDeleteAccount(): void {
  currentUser = null;
  section.hidden = true;
  passwordArea.hidden = true;
  passwordInput.value = "";
  statusEl.textContent = "";
}
