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
import { exchangeIdTokenForSession, localStorageHasSensitiveKeys, probeSession, readJson } from "./session-exchange.js";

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
  return exchangeIdTokenForSession("/v1/auth/session", idToken);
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

/** Pending Caretaker connection requests for the signed-in Player. */
export async function fetchMyCaretakerRequests() {
  const response = await fetch(workerUrl("/v1/me/caretaker-requests"), {
    method: "GET",
    credentials: "include",
  });
  const body = await readJson(response);
  return { status: response.status, body };
}

export async function approveCaretakerRequest(requestId) {
  const response = await fetch(workerUrl(`/v1/me/caretaker-requests/${encodeURIComponent(requestId)}/approve`), {
    method: "POST",
    credentials: "include",
  });
  const body = await readJson(response);
  return { status: response.status, body };
}

export async function rejectCaretakerRequest(requestId) {
  const response = await fetch(workerUrl(`/v1/me/caretaker-requests/${encodeURIComponent(requestId)}/reject`), {
    method: "POST",
    credentials: "include",
  });
  const body = await readJson(response);
  return { status: response.status, body };
}

/**
 * If there's no valid Player session but there IS a valid Caretaker one,
 * sends the visitor into the Caretaker experience instead of leaving them
 * looking at a Player sign-in prompt. Returns true if it redirected.
 */
export async function redirectIfCaretakerSignedIn() {
  const isCaretaker = await probeSession("/v1/caretaker/players");
  if (isCaretaker) {
    window.location.replace("caretaker-dashboard.html");
    return true;
  }
  return false;
}

export function watchAuth(callback) {
  return onAuthStateChanged(auth, callback);
}

export { localStorageHasSensitiveKeys };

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
