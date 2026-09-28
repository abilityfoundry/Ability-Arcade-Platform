import type { ApiResult, MeSave } from "./api-types";
import {
  clearAccountRedirectGuard,
  exchangeFirebaseIdToken,
  fetchMeSave,
  localStorageHasSensitiveKeys,
  logout,
  signInWithEmail,
  watchAuth,
} from "./auth";
import { signInErrorMessage } from "./auth-errors";
import { API_DISPLAY_URL } from "./config";
import { byId, type StatusKind } from "./dom";

const form = byId<HTMLFormElement>("login-form");
const emailInput = byId<HTMLInputElement>("email");
const passwordInput = byId<HTMLInputElement>("password");
const loginButton = byId<HTMLButtonElement>("login-button");
const logoutButton = byId<HTMLButtonElement>("logout-button");
const statusEl = byId("auth-status");
const userEl = byId("auth-user");
const playerIdEl = byId("auth-player-id");
const saveEl = byId("save-status");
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
    ? `Unexpected sign-in data in this browser's storage: ${hits.join(", ")}`
    : "No sign-in data is kept in this browser's storage.";
}

async function refreshWorkerSave(): Promise<ApiResult<MeSave>> {
  const result = await fetchMeSave();
  if (result.status === 401) {
    saveEl.textContent = "";
    return result;
  }
  saveEl.textContent = result.body?.save
    ? "Your game progress is saved to your account."
    : "No saved progress yet. It's saved the first time you play.";
  return result;
}

watchAuth(async (user) => {
  renderStorageCheck();
  if (!user) {
    signedOut.hidden = false;
    signedIn.hidden = true;
    userEl.textContent = "";
    playerIdEl.textContent = "";
    saveEl.textContent = "";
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
    clearAccountRedirectGuard();
    const next = safeNextPage();
    if (next) {
      window.location.assign(next);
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
    const after = await refreshWorkerSave();
    if (after.status !== 401) {
      showError(
        "You may still be signed in on this browser. Close the browser to finish signing out.",
      );
    }
  } catch {
    showError(
      "Signing out didn't finish. Check your internet connection and try again.",
    );
  } finally {
    logoutButton.disabled = false;
    renderStorageCheck();
  }
});

/** Only known pages are honored, so `?next=` can't redirect off-site. */
function safeNextPage(): string {
  const next = new URLSearchParams(window.location.search).get("next");
  if (next === "play" || next === "play.html") {
    return "/play";
  }
  if (next === "dashboard" || next === "dashboard.html") {
    return "/dashboard";
  }
  return "";
}

byId("worker-url").textContent = API_DISPLAY_URL;
renderStorageCheck();
