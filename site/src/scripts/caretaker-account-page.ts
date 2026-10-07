import { accountProblem, type AccountProblem } from "./account-problems";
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
import { linkReturn } from "./device-links";
import { hideHeadsets, showHeadsets } from "./headsets";
import { hideAvatarPicker, showAvatarPicker } from "./avatar-picker";
import { hideDeleteAccount, showDeleteAccount } from "./delete-account-section";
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
const accountFix = byId("account-fix");
const accountFixLink = byId<HTMLAnchorElement>("account-fix-link");
const displayNameEl = byId("account-display-name");
const emailEl = byId("account-email");
const storageEl = byId("storage-status");
const signedOut = byId("signed-out");
const signedIn = byId("signed-in");

function setStatus(text: string, kind: StatusKind): void {
  accountFix.hidden = true;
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

/**
 * Sign-in worked but the account can't be used here: sign-up isn't finished,
 * or it's the other account type. Says so, offers the page that fixes it,
 * and shows the sign-in form again. The Firebase sign-in is kept, so the
 * page the link leads to carries on without asking for the password again.
 */
function showAccountProblem(problem: AccountProblem): void {
  forgetSignedInRole("caretaker");
  hideAvatarPicker();
  hideDeleteAccount();
  signedOut.hidden = false;
  signedIn.hidden = true;
  showError(problem.message);
  accountFixLink.href = problem.link.href;
  accountFixLink.textContent = problem.link.label;
  accountFix.hidden = false;
}

function showSignInFailure(error: unknown): void {
  const problem = accountProblem(error, "caretaker");
  if (problem) showAccountProblem(problem);
  else showError(signInErrorMessage(error));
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
    hideHeadsets();
    hideAvatarPicker();
    hideDeleteAccount();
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
    // Came here from linking a headset: go straight back, with the code.
    const backToLink = linkReturn("caretaker", window.location.search);
    if (backToLink) {
      window.location.assign(backToLink);
      return;
    }
    displayNameEl.textContent = deriveDisplayNameFromEmail(user.email) || "—";
    emailEl.textContent = user.email || "—";
    setStatus("You're signed in as a Caretaker.", "ok");
    const next = safeNextPage();
    if (next) {
      markCaretakerReturnFromSignIn(next);
      window.location.assign(`/${next}`);
      return;
    }
    await showAvatarPicker(user);
    await showHeadsets("caretaker");
    // Sent here from /delete-account: go straight to it.
    showDeleteAccount(user, logout, wantsToDelete());
  } catch (error) {
    showSignInFailure(error);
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
    showSignInFailure(error);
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

/** `?next=delete-account` (from /delete-account): no redirect, just the section. */
function wantsToDelete(): boolean {
  return (
    new URLSearchParams(window.location.search).get("next") === "delete-account"
  );
}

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
