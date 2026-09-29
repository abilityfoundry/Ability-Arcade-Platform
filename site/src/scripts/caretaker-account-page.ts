import { signInErrorMessage } from "./auth-errors";
import {
  markCaretakerReturnFromSignIn,
  type CaretakerNextPage,
  exchangeFirebaseIdTokenForCaretaker,
  logout,
  signInWithEmail,
  watchAuth,
} from "./caretaker-auth";
import { forgetSignedInRole } from "../config/signed-in-role";
import { byId, type StatusKind } from "./dom";
import {
  deriveDisplayNameFromEmail,
  localStorageHasSensitiveKeys,
} from "./session-exchange";

const form = byId<HTMLFormElement>("login-form");
const emailInput = byId<HTMLInputElement>("email");
const passwordInput = byId<HTMLInputElement>("password");
const loginButton = byId<HTMLButtonElement>("login-button");
const logoutButton = byId<HTMLButtonElement>("logout-button");
const statusEl = byId("auth-status");
const displayNameEl = byId("account-display-name");
const emailEl = byId("account-email");
const storageEl = byId("storage-status");
const signedOut = byId("signed-out");
const signedIn = byId("signed-in");

function setStatus(text: string, kind: StatusKind): void {
  statusEl.textContent = text;
  statusEl.className =
    "note auth-banner" + (kind ? ` auth-banner-${kind}` : "");
}

/**
 * ACCESSIBILITY: an error is also focused, not only written into the polite
 * status region, so a screen reader reads it at once and a keyboard user
 * lands next to the form they need to correct.
 */
function showError(text: string): void {
  setStatus(text, "error");
  statusEl.focus();
}

function renderStorageCheck(): void {
  const hits = localStorageHasSensitiveKeys();
  storageEl.textContent = hits.length
    ? `Unexpected sign-in data in localStorage: ${hits.join(", ")}`
    : "No sign-in tokens were found in localStorage. Sign-in uses IndexedDB and cookies.";
}

watchAuth(async (user) => {
  renderStorageCheck();
  if (!user) {
    forgetSignedInRole("caretaker");
    signedOut.hidden = false;
    signedIn.hidden = true;
    displayNameEl.textContent = "—";
    emailEl.textContent = "—";
    setStatus("You're signed out.", "");
    return;
  }

  signedOut.hidden = true;
  signedIn.hidden = false;
  setStatus("Signing you in…", "");
  try {
    await exchangeFirebaseIdTokenForCaretaker(user);
    displayNameEl.textContent = deriveDisplayNameFromEmail(user.email) || "—";
    emailEl.textContent = user.email || "—";
    setStatus("You're signed in as a Caretaker.", "ok");
    const next = safeNextPage();
    if (next) {
      markCaretakerReturnFromSignIn(next);
      window.location.assign(`/${next}`);
      return;
    }
  } catch (error) {
    showError(signInErrorMessage(error));
  }
  renderStorageCheck();
});

form.addEventListener("submit", async (event) => {
  event.preventDefault();
  loginButton.disabled = true;
  setStatus("Signing you in…", "");
  try {
    await signInWithEmail(emailInput.value.trim(), passwordInput.value);
    passwordInput.value = "";
  } catch (error) {
    showError(signInErrorMessage(error));
  } finally {
    loginButton.disabled = false;
    renderStorageCheck();
  }
});

logoutButton.addEventListener("click", async () => {
  logoutButton.disabled = true;
  try {
    await logout();
    setStatus("You're signed out.", "ok");
  } catch {
    showError(
      "Signing out didn't finish. Check your internet connection and try again.",
    );
  } finally {
    logoutButton.disabled = false;
    renderStorageCheck();
  }
});

renderStorageCheck();

/**
 * Where a Caretaker page sent the visitor from, to return there after
 * sign-in. Only known pages are honored, so `?next=` can't redirect off-site.
 */
function safeNextPage(): CaretakerNextPage | null {
  const next = new URLSearchParams(window.location.search).get("next");
  return next === "caretaker-dashboard" || next === "caretaker-players"
    ? next
    : null;
}
