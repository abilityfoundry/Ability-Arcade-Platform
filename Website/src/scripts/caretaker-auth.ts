import {
  isCaretakerPlayers,
  isPlayerProgress,
  isCaretakerSession,
  isOkResult,
  isPlayerRequestResult,
} from "./api-validation";
import { initializeApp } from "firebase/app";
import {
  getAuth,
  indexedDBLocalPersistence,
  onAuthStateChanged,
  setPersistence,
  signInWithEmailAndPassword,
  signOut,
  type User,
} from "firebase/auth";
import type {
  ApiResult,
  CaretakerPlayers,
  PlayerProgress,
  CaretakerSession,
  OkResult,
  PlayerRequestResult,
} from "./api-types";
import {
  forgetSignedInRole,
  rememberSignedInRole,
} from "../config/signed-in-role";
import { FIREBASE_CONFIG, workerUrl } from "./config";
import { signUpFor } from "./sign-up";
import {
  exchangeIdTokenForSession,
  probeSession,
  readApiResult,
} from "./session-exchange";

// Caretaker pages never import auth.ts (Player) and vice versa: a browser
// tab can only have one Firebase Auth user signed in at a time, so keeping
// each login mode in its own module — each with its own initializeApp/getAuth
// call — is what keeps Player and Caretaker sign-in from fighting over the
// same Firebase session. The two Worker session cookies (xogo_session vs
// xogo_caretaker_session) are independent either way.
const app = initializeApp(FIREBASE_CONFIG);
const auth = getAuth(app);
const persistenceReady = setPersistence(auth, indexedDBLocalPersistence);

/** Pages a Caretaker can be sent back to after signing in, by `?next=` value. */
export type CaretakerNextPage = "caretaker-dashboard" | "caretaker-players";

/** A connection request this browser sent and is still showing as pending. */
export interface TrackedPendingRequest {
  requestId: string;
  email: string;
  createdAt: string;
}

export async function signInWithEmail(
  email: string,
  password: string,
): Promise<CaretakerSession> {
  await persistenceReady;
  const credential = await signInWithEmailAndPassword(auth, email, password);
  return exchangeFirebaseIdTokenForCaretaker(credential.user);
}

/** Returns `{ caretakerId, expiresInSec }` — never a Firebase UID. */
export async function exchangeFirebaseIdTokenForCaretaker(
  user: User,
): Promise<CaretakerSession> {
  const idToken = await user.getIdToken();
  const session = await exchangeIdTokenForSession<CaretakerSession>(
    "/v1/caretaker/auth/session",
    idToken,
    isCaretakerSession,
  );
  rememberSignedInRole("caretaker");
  return session;
}

/** Sign-up as a Caretaker, on this module's Firebase instance (see sign-up.ts). */
export const signUp = signUpFor(
  auth,
  persistenceReady,
  "caretaker",
  exchangeFirebaseIdTokenForCaretaker,
);

export async function logout(): Promise<void> {
  try {
    await fetch(workerUrl("/v1/caretaker/auth/logout"), {
      method: "POST",
      credentials: "include",
    });
  } finally {
    forgetSignedInRole("caretaker");
    await signOut(auth);
  }
}

export function watchAuth(callback: (user: User | null) => void): () => void {
  return onAuthStateChanged(auth, callback);
}

async function request<T>(
  path: string,
  isBody: (value: unknown) => value is T,
  init: RequestInit = {},
): Promise<ApiResult<T>> {
  const response = await fetch(workerUrl(path), {
    method: "GET",
    credentials: "include",
    ...init,
  });
  return readApiResult(response, isBody);
}

/** Sends a connection request to the Player at `email`. Returns `{ requestId, status }`. */
export function createPlayerRequest(
  email: string,
): Promise<ApiResult<PlayerRequestResult>> {
  return request("/v1/caretaker/player-requests", isPlayerRequestResult, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ email }),
  });
}

/** The Caretaker's linked Players. */
export function listCaretakerPlayers(): Promise<ApiResult<CaretakerPlayers>> {
  return request("/v1/caretaker/players", isCaretakerPlayers);
}

/** A linked Player's sessions and finished levels, for the progress charts. */
export function fetchPlayerProgress(
  playerId: string,
): Promise<ApiResult<PlayerProgress>> {
  return request(
    `/v1/caretaker/players/${encodeURIComponent(playerId)}/progress`,
    isPlayerProgress,
  );
}

export function removeCaretakerPlayer(
  playerId: string,
): Promise<ApiResult<OkResult>> {
  return request<OkResult>(
    `/v1/caretaker/players/${encodeURIComponent(playerId)}`,
    isOkResult,
    { method: "DELETE" },
  );
}

export function cancelPlayerRequest(
  requestId: string,
): Promise<ApiResult<PlayerRequestResult>> {
  return request<PlayerRequestResult>(
    `/v1/caretaker/player-requests/${encodeURIComponent(requestId)}/cancel`,
    isPlayerRequestResult,
    { method: "POST" },
  );
}

/**
 * If there's no valid Caretaker session but there IS a valid Player one,
 * sends the visitor into the Player experience instead of leaving them
 * looking at a Caretaker sign-in prompt. Returns true if it redirected.
 */
export async function redirectIfPlayerSignedIn(): Promise<boolean> {
  const isPlayer = await probeSession("/v1/me/summary");
  if (isPlayer) {
    window.location.replace("/dashboard");
    return true;
  }
  return false;
}

/** Set by /caretaker-account just before it sends a Caretaker back. */
const CARETAKER_RETURN_FROM_SIGN_IN_KEY =
  "xogo-caretaker-returning-from-sign-in";

/**
 * Caretaker equivalent of auth.ts's redirectToSignIn: sends a signed-out
 * visitor to /caretaker-account?next=<nextPage>, and returns false only when
 * they were just sent back here after signing in and still aren't signed in
 * (the browser isn't keeping the sign-in). Its own key, so it never collides
 * with the Player one.
 */
export function redirectToCaretakerSignIn(
  nextPage: CaretakerNextPage,
): boolean {
  const returning = sessionStorage.getItem(CARETAKER_RETURN_FROM_SIGN_IN_KEY);
  sessionStorage.removeItem(CARETAKER_RETURN_FROM_SIGN_IN_KEY);
  if (returning === nextPage) return false;
  window.location.replace(`/caretaker-account?next=${nextPage}`);
  return true;
}

/** Called by /caretaker-account right before it sends the Caretaker back. */
export function markCaretakerReturnFromSignIn(
  nextPage: CaretakerNextPage,
): void {
  sessionStorage.setItem(CARETAKER_RETURN_FROM_SIGN_IN_KEY, nextPage);
}

/** Called by a Caretaker page once it has loaded signed in. */
export function clearCaretakerReturnFromSignIn(): void {
  sessionStorage.removeItem(CARETAKER_RETURN_FROM_SIGN_IN_KEY);
}

/**
 * The API has no endpoint that lists a Caretaker's own sent (pending)
 * requests — only create (/v1/caretaker/player-requests) and cancel by id. So
 * this browser remembers the request ids it has created, scoped per
 * caretakerId so a shared browser signed into a different Caretaker never sees
 * someone else's pending list. The list is therefore per-browser: requests
 * sent from another device don't appear here.
 */
function pendingRequestsKey(caretakerId: string): string {
  return `xogo-caretaker-pending-requests:${caretakerId}`;
}

export function trackPendingRequest(
  caretakerId: string,
  requestId: string,
  email: string,
): void {
  const list = getTrackedPendingRequests(caretakerId);
  if (list.some((r) => r.requestId === requestId)) return;
  list.push({ requestId, email, createdAt: new Date().toISOString() });
  localStorage.setItem(pendingRequestsKey(caretakerId), JSON.stringify(list));
}

export function getTrackedPendingRequests(
  caretakerId: string,
): TrackedPendingRequest[] {
  try {
    const raw = localStorage.getItem(pendingRequestsKey(caretakerId));
    const parsed: unknown = raw ? JSON.parse(raw) : [];
    return Array.isArray(parsed) ? (parsed as TrackedPendingRequest[]) : [];
  } catch {
    return [];
  }
}

export function untrackPendingRequest(
  caretakerId: string,
  requestId: string,
): void {
  const list = getTrackedPendingRequests(caretakerId).filter(
    (r) => r.requestId !== requestId,
  );
  localStorage.setItem(pendingRequestsKey(caretakerId), JSON.stringify(list));
}
