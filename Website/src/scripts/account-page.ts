import type { ApiResult, MeSave } from "./api-types";
import {
  exchangeFirebaseIdToken,
  fetchMeSave,
  localStorageHasSensitiveKeys,
  logout,
  markReturnFromSignIn,
  signInWithEmail,
  watchAuth,
  type PlayerNextPage,
} from "./auth";
import { accountProblem, type AccountProblem } from "./account-problems";
import { signInErrorMessage } from "./auth-errors";
import { forgetSignedInRole } from "../config/signed-in-role";
import {
  hideCaretakerRequests,
  showCaretakerRequests,
} from "./caretaker-requests";
import { API_DISPLAY_URL } from "./config";
import { byId, type StatusKind } from "./dom";
import { linkReturn } from "./device-links";
import { hideHeadsets, showHeadsets } from "./headsets";
import { hideAvatarPicker, showAvatarPicker } from "./avatar-picker";
import { hideDeleteAccount, showDeleteAccount } from "./delete-account-section";

const form = byId<HTMLFormElement>("login-form");
const emailInput = byId<HTMLInputElement>("email");
const passwordInput = byId<HTMLInputElement>("password");
const loginButton = byId<HTMLButtonElement>("login-button");
const logoutButton = byId<HTMLButtonElement>("logout-button");
const retryLogoutButton = byId<HTMLButtonElement>("retry-logout-button");
let signingOut = false;
const LOAD_FAILED =
  "Your saved progress couldn’t be loaded. Reload the page to try again.";
const statusEl = byId("auth-status");
const accountFix = byId("account-fix");
const accountFixLink = byId<HTMLAnchorElement>("account-fix-link");
const userEl = byId("auth-user");
const playerIdEl = byId("auth-player-id");
const saveEl = byId("save-status");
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
  forgetSignedInRole("player");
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
  const problem = accountProblem(error, "player");
  if (problem) showAccountProblem(problem);
  else showError(signInErrorMessage(error));
}

function renderStorageCheck(): void {
  const hits = localStorageHasSensitiveKeys();
  storageEl.textContent = hits.length
    ? `Unexpected sign-in data in localStorage: ${hits.join(", ")}`
    : "No sign-in tokens were found in localStorage. Sign-in uses IndexedDB and cookies.";
}

async function refreshWorkerSave(): Promise<ApiResult<MeSave>> {
  let result;
  try {
    result = await fetchMeSave();
  } catch (error) {
    saveEl.textContent = LOAD_FAILED;
    throw error;
  }
  if (result.status === 401) {
    saveEl.textContent = "";
    return result;
  }
  if (result.status !== 200 || !result.body) {
    saveEl.textContent = LOAD_FAILED;
    showError(LOAD_FAILED);
    return result;
  }
  saveEl.textContent = result.body.save
    ? "Your game progress is saved to your account."
    : "No saved progress yet. It's saved the first time you play.";
  return result;
}

watchAuth(async (user) => {
  renderStorageCheck();
  if (!user) {
    forgetSignedInRole("player");
    hideCaretakerRequests();
    hideHeadsets();
    hideAvatarPicker();
    hideDeleteAccount();
    signedOut.hidden = false;
    signedIn.hidden = true;
    userEl.textContent = "";
    playerIdEl.textContent = "";
    saveEl.textContent = "";
    if (!signingOut && retryLogoutButton.hidden)
      setStatus("You're signed out.", "");
    return;
  }

  signedOut.hidden = true;
  signedIn.hidden = false;
  userEl.textContent = user.email
    ? `You're signed in as ${user.email}.`
    : "You're signed in.";
  setStatus("Signing you in…", "");
  try {
    const session = await exchangeFirebaseIdToken(user);
    // Came here from linking a headset: go straight back, with the code.
    const backToLink = linkReturn("player", window.location.search);
    if (backToLink) {
      window.location.assign(backToLink);
      return;
    }
    playerIdEl.textContent = `Player ID: ${session.playerId}`;
    setStatus("You're signed in.", "ok");
    const saveCheck = await refreshWorkerSave();
    if (saveCheck.status === 401) {
      // The site just issued the session cookie, but it isn't coming back on
      // the very next request. /v1 is same-origin, so this means the browser is
      // refusing cookies for this site altogether. Redirecting to `next` here
      // would bounce straight back into another 401 and loop between pages.
      showError(
        "This browser isn't keeping you signed in. Allow cookies for this site, or try a different browser, then reload the page.",
      );
      return;
    }
    if (saveCheck.status !== 200 || !saveCheck.body) return;
    const next = safeNextPage();
    if (next) {
      markReturnFromSignIn(next);
      window.location.assign(`/${next}`);
      return;
    }
    await showAvatarPicker(user);
    await showCaretakerRequests();
    await showHeadsets("player");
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

async function attemptLogout(): Promise<void> {
  if (signingOut) return;
  signingOut = true;
  logoutButton.disabled = true;
  retryLogoutButton.disabled = true;
  try {
    await logout();
    const after = await fetchMeSave();
    if (after.status !== 401) {
      throw new Error("Sign-out could not be confirmed.");
    }
    retryLogoutButton.hidden = true;
    setStatus("You're signed out.", "ok");
  } catch {
    retryLogoutButton.hidden = false;
    showError(
      "Sign-out couldn't be confirmed. Check your internet connection, then select Retry sign out.",
    );
  } finally {
    signingOut = false;
    logoutButton.disabled = false;
    retryLogoutButton.disabled = false;
    renderStorageCheck();
  }
}

logoutButton.addEventListener("click", attemptLogout);
retryLogoutButton.addEventListener("click", attemptLogout);

/** `?next=delete-account` (from /delete-account): no redirect, just the section. */
function wantsToDelete(): boolean {
  return (
    new URLSearchParams(window.location.search).get("next") === "delete-account"
  );
}

/** Only known pages are honored, so `?next=` can't redirect off-site. */
function safeNextPage(): PlayerNextPage | null {
  const next = new URLSearchParams(window.location.search).get("next");
  if (next === "play" || next === "play.html") return "play";
  if (next === "dashboard" || next === "dashboard.html") return "dashboard";
  if (next === "send-request" || next === "send-request.html") {
    return "send-request";
  }
  return null;
}

byId("worker-url").textContent = API_DISPLAY_URL;
renderStorageCheck();
