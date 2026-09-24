import {
  clearAccountRedirectGuard,
  exchangeFirebaseIdToken,
  fetchMeSave,
  localStorageHasSensitiveKeys,
  logout,
  signInWithEmail,
  watchAuth,
} from "./auth.js";
import { API_DISPLAY_URL } from "./config.js";

const form = document.getElementById("login-form");
const emailInput = document.getElementById("email");
const passwordInput = document.getElementById("password");
const loginButton = document.getElementById("login-button");
const logoutButton = document.getElementById("logout-button");
const statusEl = document.getElementById("auth-status");
const userEl = document.getElementById("auth-user");
const saveEl = document.getElementById("save-status");
const storageEl = document.getElementById("storage-status");
const signedOut = document.getElementById("signed-out");
const signedIn = document.getElementById("signed-in");

function setStatus(text, kind) {
  statusEl.textContent = text;
  statusEl.className = "note auth-banner" + (kind ? ` auth-banner-${kind}` : "");
}

function renderStorageCheck() {
  const hits = localStorageHasSensitiveKeys();
  storageEl.textContent = hits.length
    ? `Unexpected localStorage keys: ${hits.join(", ")}`
    : "No auth tokens in localStorage.";
}

async function refreshWorkerSave() {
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
    setStatus(`Worker session created for playerId ${session.playerId}. Cookie is HttpOnly (not readable by JavaScript).`, "ok");
    const saveCheck = await refreshWorkerSave();
    if (saveCheck.status === 401) {
      // The Worker just issued the session cookie, but it isn't coming back on the
      // very next request. /v1 is same-origin now, so this means the browser is
      // refusing cookies for this site altogether. Redirecting to `next` here would
      // just bounce straight back into another 401 (the old dashboard<->account
      // flicker bug from when the API was cross-site).
      setStatus(
        "Signed in with Firebase, but this browser is not keeping the session cookie. " +
          "Allow cookies for this site, or try a different browser, then reload.",
        "error"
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
    setStatus(error.message || String(error), "error");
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
    setStatus(error.message || String(error), "error");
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
      setStatus(`Logout did not return the Worker to 401 (got ${after.status}).`, "error");
    }
  } catch (error) {
    setStatus(error.message || String(error), "error");
  } finally {
    logoutButton.disabled = false;
    renderStorageCheck();
  }
});

function safeNextPage() {
  const next = new URLSearchParams(window.location.search).get("next");
  if (next === "play" || next === "play.html") {
    return "/play";
  }
  if (next === "dashboard" || next === "dashboard.html") {
    return "/dashboard";
  }
  return "";
}

document.getElementById("worker-url").textContent = API_DISPLAY_URL;
renderStorageCheck();
