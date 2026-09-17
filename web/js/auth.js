import { initializeApp } from "https://www.gstatic.com/firebasejs/10.14.1/firebase-app.js";
import {
  getAuth,
  indexedDBLocalPersistence,
  onAuthStateChanged,
  setPersistence,
  signInWithEmailAndPassword,
  signOut,
} from "https://www.gstatic.com/firebasejs/10.14.1/firebase-auth.js";
import { FIREBASE_CONFIG, workerUrl } from "./config.js";

const app = initializeApp(FIREBASE_CONFIG);
export const auth = getAuth(app);
const persistenceReady = setPersistence(auth, indexedDBLocalPersistence);

export async function signInWithEmail(email, password) {
  await persistenceReady;
  const credential = await signInWithEmailAndPassword(auth, email, password);
  return exchangeFirebaseIdToken(credential.user);
}

export async function exchangeFirebaseIdToken(user) {
  const idToken = await user.getIdToken();
  const response = await fetch(workerUrl("/v1/auth/session"), {
    method: "POST",
    credentials: "include",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ idToken }),
  });
  const body = await readJson(response);
  if (!response.ok) {
    const message = body && body.message ? body.message : `Worker session failed (${response.status})`;
    throw new Error(message);
  }
  return body;
}

export async function fetchMeSave() {
  const response = await fetch(workerUrl("/v1/me/save"), {
    method: "GET",
    credentials: "include",
  });
  const body = await readJson(response);
  return { status: response.status, body };
}

export async function fetchMeSummary() {
  const response = await fetch(workerUrl("/v1/me/summary"), {
    method: "GET",
    credentials: "include",
  });
  const body = await readJson(response);
  return { status: response.status, body };
}

export async function fetchMeSessions() {
  const response = await fetch(workerUrl("/v1/me/sessions"), {
    method: "GET",
    credentials: "include",
  });
  const body = await readJson(response);
  return { status: response.status, body };
}

export async function fetchMeEvents() {
  const response = await fetch(workerUrl("/v1/me/events"), {
    method: "GET",
    credentials: "include",
  });
  const body = await readJson(response);
  return { status: response.status, body };
}

export async function logout() {
  try {
    await fetch(workerUrl("/v1/auth/logout"), {
      method: "POST",
      credentials: "include",
    });
  } finally {
    await signOut(auth);
  }
}

export function watchAuth(callback) {
  return onAuthStateChanged(auth, callback);
}

export function localStorageHasSensitiveKeys() {
  const hits = [];
  for (let i = 0; i < localStorage.length; i++) {
    const key = localStorage.key(i) || "";
    if (/idtoken|id_token|firebase:auth|xogo_session|bearer/i.test(key)) {
      hits.push(key);
    }
  }
  return hits;
}

const ACCOUNT_REDIRECT_GUARD_KEY = "xogo-account-redirect-attempted";

/**
 * Redirects to account.html?next=<nextPage> the first time this tab hits a 401
 * for that page. If we're back here and still unauthenticated (e.g. the Worker
 * session cookie isn't sticking — see account-page.js), returns false instead
 * of redirecting again, so the caller can show an error rather than bounce
 * back and forth forever.
 */
export function redirectToAccountOnce(nextPage) {
  if (sessionStorage.getItem(ACCOUNT_REDIRECT_GUARD_KEY) === nextPage) {
    return false;
  }
  sessionStorage.setItem(ACCOUNT_REDIRECT_GUARD_KEY, nextPage);
  window.location.replace(`account.html?next=${nextPage}`);
  return true;
}

export function clearAccountRedirectGuard() {
  sessionStorage.removeItem(ACCOUNT_REDIRECT_GUARD_KEY);
}

async function readJson(response) {
  const text = await response.text();
  if (!text) return null;
  try {
    return JSON.parse(text);
  } catch {
    return { raw: text };
  }
}
