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
import { API_DISPLAY_URL } from "./config";
import { byId, errorMessage, type StatusKind } from "./dom";

const form = byId<HTMLFormElement>("login-form");
const emailInput = byId<HTMLInputElement>("email");
const passwordInput = byId<HTMLInputElement>("password");
const loginButton = byId<HTMLButtonElement>("login-button");
const logoutButton = byId<HTMLButtonElement>("logout-button");
const statusEl = byId("auth-status");
const userEl = byId("auth-user");
const saveEl = byId("save-status");
const storageEl = byId("storage-status");
const signedOut = byId("signed-out");
const signedIn = byId("signed-in");

function setStatus(text: string, kind: StatusKind): void {
  statusEl.textContent = text;
  statusEl.className =
    "note auth-banner" + (kind ? ` auth-banner-${kind}` : "");
}

function renderStorageCheck(): void {
  const hits = localStorageHasSensitiveKeys();
  storageEl.textContent = hits.length
    ? `Unexpected localStorage keys: ${hits.join(", ")}`
    : "No auth tokens in localStorage.";
}

async function refreshWorkerSave(): Promise<ApiResult<MeSave>> {
  const result = await fetchMeSave();
  if (result.status === 401) {
    saveEl.textContent = `GET /v1/me/save → ${result.status} (not authenticated)`;
    return result;
  }
  const hasSave = result.body && result.body.save;
  saveEl.textContent = hasSave
    ? `GET /v1/me/save → ${result.status} (PlayerSave present)`
    : `GET /v1/me/save → ${result.status} (authenticated, no PlayerSave yet)`;
  return result;
}

watchAuth(async (user) => {
  renderStorageCheck();
  if (!user) {
    signedOut.hidden = false;
    signedIn.hidden = true;
    userEl.textContent = "";
    saveEl.textContent = "";
    setStatus("Signed out.", "");
    return;
  }

  signedOut.hidden = true;
  signedIn.hidden = false;
  userEl.textContent = `Firebase UID (playerId): ${user.uid}${user.email ? ` · ${user.email}` : ""}`;
  setStatus("Firebase signed in. Exchanging ID token for Worker session…", "");
  try {
    const session = await exchangeFirebaseIdToken(user);
    setStatus(
      `Worker session created for playerId ${session.playerId}. Cookie is HttpOnly (not readable by JavaScript).`,
      "ok",
    );
    const saveCheck = await refreshWorkerSave();
    if (saveCheck.status === 401) {
      // The Worker just issued the session cookie, but it isn't coming back on
      // the very next request. /v1 is same-origin, so this means the browser is
      // refusing cookies for this site altogether. Redirecting to `next` here
      // would bounce straight back into another 401 and loop between pages.
      setStatus(
        "Signed in with Firebase, but this browser is not keeping the session cookie. " +
          "Allow cookies for this site, or try a different browser, then reload.",
        "error",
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
    setStatus(errorMessage(error), "error");
  }
  renderStorageCheck();
});

form.addEventListener("submit", async (event) => {
  event.preventDefault();
  loginButton.disabled = true;
  setStatus("Signing in with Firebase…", "");
  try {
    await signInWithEmail(emailInput.value.trim(), passwordInput.value);
    passwordInput.value = "";
  } catch (error) {
    setStatus(errorMessage(error), "error");
  } finally {
    loginButton.disabled = false;
    renderStorageCheck();
  }
});

logoutButton.addEventListener("click", async () => {
  logoutButton.disabled = true;
  try {
    await logout();
    setStatus("Signed out of Firebase and Worker session.", "ok");
    const after = await refreshWorkerSave();
    if (after.status !== 401) {
      setStatus(
        `Logout did not return the Worker to 401 (got ${after.status}).`,
        "error",
      );
    }
  } catch (error) {
    setStatus(errorMessage(error), "error");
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
