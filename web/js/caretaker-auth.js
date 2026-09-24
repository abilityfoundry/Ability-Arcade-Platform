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
import { exchangeIdTokenForSession, probeSession, readJson } from "./session-exchange.js";

// Caretaker pages never import auth.js (Player) and vice versa: a browser
// tab can only have one Firebase Auth user signed in at a time, so keeping
// each login mode in its own module — each with its own initializeApp/getAuth
// call — is what keeps Player and Caretaker sign-in from fighting over the
// same Firebase session. The two Worker session cookies (xogo_session vs
// xogo_caretaker_session) are independent either way.
const app = initializeApp(FIREBASE_CONFIG);
export const auth = getAuth(app);
const persistenceReady = setPersistence(auth, indexedDBLocalPersistence);

export async function signInWithEmail(email, password) {
  await persistenceReady;
  const credential = await signInWithEmailAndPassword(auth, email, password);
  return exchangeFirebaseIdTokenForCaretaker(credential.user);
}

/** Returns `{ caretakerId, expiresInSec }` — never a Firebase UID. */
export async function exchangeFirebaseIdTokenForCaretaker(user) {
  const idToken = await user.getIdToken();
  return exchangeIdTokenForSession("/v1/caretaker/auth/session", idToken);
}

export async function logout() {
  try {
    await fetch(workerUrl("/v1/caretaker/auth/logout"), {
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

/** Sends a connection request to the Player at `email`. Returns `{ requestId, status }`. */
export async function createPlayerRequest(email) {
  const response = await fetch(workerUrl("/v1/caretaker/player-requests"), {
    method: "POST",
    credentials: "include",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ email }),
  });
  const body = await readJson(response);
  return { status: response.status, body };
}

/** The Caretaker's linked Players: `{ playerId, email, displayName, ... }[]`. */
export async function listCaretakerPlayers() {
  const response = await fetch(workerUrl("/v1/caretaker/players"), {
    method: "GET",
    credentials: "include",
  });
  const body = await readJson(response);
  return { status: response.status, body };
}

export async function removeCaretakerPlayer(playerId) {
  const response = await fetch(workerUrl(`/v1/caretaker/players/${encodeURIComponent(playerId)}`), {
    method: "DELETE",
    credentials: "include",
  });
  const body = await readJson(response);
  return { status: response.status, body };
}

export async function cancelPlayerRequest(requestId) {
  const response = await fetch(
    workerUrl(`/v1/caretaker/player-requests/${encodeURIComponent(requestId)}/cancel`),
    { method: "POST", credentials: "include" }
  );
  const body = await readJson(response);
  return { status: response.status, body };
}

/**
 * If there's no valid Caretaker session but there IS a valid Player one,
 * sends the visitor into the Player experience instead of leaving them
 * looking at a Caretaker sign-in prompt. Returns true if it redirected.
 */
export async function redirectIfPlayerSignedIn() {
  const isPlayer = await probeSession("/v1/me/summary");
  if (isPlayer) {
    window.location.replace("dashboard.html");
    return true;
  }
  return false;
}

const CARETAKER_ACCOUNT_REDIRECT_GUARD_KEY = "xogo-caretaker-account-redirect-attempted";

/**
 * Caretaker equivalent of auth.js's redirectToAccountOnce: redirects to
 * caretaker-account.html the first time this tab hits a 401 on a Caretaker
 * page, but only once per tab per target page, so a still-unauthenticated
 * visitor sees an error instead of bouncing forever. Uses its own guard key
 * so it can never collide with the Player redirect guard.
 */
export function redirectToCaretakerAccountOnce(nextPage) {
  if (sessionStorage.getItem(CARETAKER_ACCOUNT_REDIRECT_GUARD_KEY) === nextPage) {
    return false;
  }
  sessionStorage.setItem(CARETAKER_ACCOUNT_REDIRECT_GUARD_KEY, nextPage);
  window.location.replace(`caretaker-account.html?next=${nextPage}`);
  return true;
}

export function clearCaretakerAccountRedirectGuard() {
  sessionStorage.removeItem(CARETAKER_ACCOUNT_REDIRECT_GUARD_KEY);
}

/**
 * There is no Worker endpoint to list a Caretaker's own sent (pending)
 * requests — only create (/v1/caretaker/player-requests), and cancel by id.
 * Rather than add one (out of scope this turn), this browser remembers the
 * request ids it has personally created, scoped per caretakerId so a shared
 * browser signed into a different Caretaker afterward never sees someone
 * else's pending list. This is a real, stated limitation, not a full
 * server-backed list — see the implementation report.
 */
function pendingRequestsKey(caretakerId) {
  return `xogo-caretaker-pending-requests:${caretakerId}`;
}

export function trackPendingRequest(caretakerId, requestId, email) {
  const list = getTrackedPendingRequests(caretakerId);
  if (list.some((r) => r.requestId === requestId)) return;
  list.push({ requestId, email, createdAt: new Date().toISOString() });
  localStorage.setItem(pendingRequestsKey(caretakerId), JSON.stringify(list));
}

export function getTrackedPendingRequests(caretakerId) {
  try {
    const raw = localStorage.getItem(pendingRequestsKey(caretakerId));
    const parsed = raw ? JSON.parse(raw) : [];
    return Array.isArray(parsed) ? parsed : [];
  } catch {
    return [];
  }
}

export function untrackPendingRequest(caretakerId, requestId) {
  const list = getTrackedPendingRequests(caretakerId).filter((r) => r.requestId !== requestId);
  localStorage.setItem(pendingRequestsKey(caretakerId), JSON.stringify(list));
}
