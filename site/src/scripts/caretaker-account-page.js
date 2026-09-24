import {
  exchangeFirebaseIdTokenForCaretaker,
  logout,
  signInWithEmail,
  watchAuth,
} from "./caretaker-auth.js";
import { deriveDisplayNameFromEmail, localStorageHasSensitiveKeys } from "./session-exchange.js";

const form = document.getElementById("login-form");
const emailInput = document.getElementById("email");
const passwordInput = document.getElementById("password");
const loginButton = document.getElementById("login-button");
const logoutButton = document.getElementById("logout-button");
const navLogoutButton = document.getElementById("nav-logout");
const statusEl = document.getElementById("auth-status");
const displayNameEl = document.getElementById("account-display-name");
const emailEl = document.getElementById("account-email");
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

watchAuth(async (user) => {
  renderStorageCheck();
  if (!user) {
    signedOut.hidden = false;
    signedIn.hidden = true;
    displayNameEl.textContent = "—";
    emailEl.textContent = "—";
    setStatus("Signed out.", "");
    return;
  }

  signedOut.hidden = true;
  signedIn.hidden = false;
  setStatus("Firebase signed in. Exchanging ID token for a Caretaker Worker session…", "");
  try {
    await exchangeFirebaseIdTokenForCaretaker(user);
    displayNameEl.textContent = deriveDisplayNameFromEmail(user.email) || "—";
    emailEl.textContent = user.email || "—";
    setStatus(
      "Caretaker Worker session created. Cookie is HttpOnly (not readable by JavaScript).",
      "ok"
    );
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
    setStatus("Signed out of Firebase and the Caretaker Worker session.", "ok");
  } catch (error) {
    setStatus(error.message || String(error), "error");
  } finally {
    logoutButton.disabled = false;
    renderStorageCheck();
  }
});

if (navLogoutButton) {
  navLogoutButton.addEventListener("click", async () => {
    navLogoutButton.disabled = true;
    try {
      await logout();
    } finally {
      navLogoutButton.disabled = false;
    }
  });
}

renderStorageCheck();
