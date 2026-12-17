import {
  isMeEvents,
  isPlayerProgress,
  isMeSave,
  isMeSessions,
  isMeSummary,
  isPlayerRequestResult,
  isPlayerSession,
  isCaretakerRequests,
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
  CaretakerRequests,
  MeEvents,
  PlayerProgress,
  MeSave,
  MeSessions,
  MeSummary,
  PlayerRequestResult,
  PlayerSession,
} from "./api-types";
import {
  forgetSignedInRole,
  rememberSignedInRole,
} from "../config/signed-in-role";
import { FIREBASE_CONFIG, workerUrl } from "./config";
import { signUpFor } from "./sign-up";
import {
  exchangeIdTokenForSession,
  localStorageHasSensitiveKeys,
  readApiResult,
} from "./session-exchange";

const app = initializeApp(FIREBASE_CONFIG);
const auth = getAuth(app);
const persistenceReady = setPersistence(auth, indexedDBLocalPersistence);

/** Pages a Player can be sent back to after signing in, by `?next=` value. */
export type PlayerNextPage = "play" | "dashboard" | "send-request";

export async function signInWithEmail(
  email: string,
  password: string,
): Promise<PlayerSession> {
  await persistenceReady;
  const credential = await signInWithEmailAndPassword(auth, email, password);
  return exchangeFirebaseIdToken(credential.user);
}

export async function exchangeFirebaseIdToken(
  user: User,
): Promise<PlayerSession> {
  const idToken = await user.getIdToken();
  const session = await exchangeIdTokenForSession<PlayerSession>(
    "/v1/auth/session",
    idToken,
    isPlayerSession,
  );
  rememberSignedInRole("player");
  return session;
}

/** Sign-up as a Player, on this module's Firebase instance (see sign-up.ts). */
export const signUp = signUpFor(
  auth,
  persistenceReady,
  "player",
  exchangeFirebaseIdToken,
);

async function request<T>(
  path: string,
  isBody: (value: unknown) => value is T,
  method: "GET" | "POST" = "GET",
): Promise<ApiResult<T>> {
  const response = await fetch(workerUrl(path), {
    method,
    credentials: "include",
  });
  return readApiResult(response, isBody);
}

export function fetchMeSave(): Promise<ApiResult<MeSave>> {
  return request("/v1/me/save", isMeSave);
}

export function fetchMeSummary(): Promise<ApiResult<MeSummary>> {
  return request("/v1/me/summary", isMeSummary);
}

export function fetchMeSessions(): Promise<ApiResult<MeSessions>> {
  return request("/v1/me/sessions", isMeSessions);
}

export function fetchMeEvents(): Promise<ApiResult<MeEvents>> {
  return request("/v1/me/events", isMeEvents);
}

export function fetchMeProgress(): Promise<ApiResult<PlayerProgress>> {
  return request("/v1/me/progress", isPlayerProgress);
}

export async function logout(): Promise<void> {
  try {
    await fetch(workerUrl("/v1/auth/logout"), {
      method: "POST",
      credentials: "include",
    });
  } finally {
    forgetSignedInRole("player");
    await signOut(auth);
  }
}

/** Pending Caretaker connection requests for the signed-in Player. */
export function fetchMyCaretakerRequests(): Promise<
  ApiResult<CaretakerRequests>
> {
  return request("/v1/me/caretaker-requests", isCaretakerRequests);
}

export function approveCaretakerRequest(
  requestId: string,
): Promise<ApiResult<PlayerRequestResult>> {
  return request<PlayerRequestResult>(
    `/v1/me/caretaker-requests/${encodeURIComponent(requestId)}/approve`,
    isPlayerRequestResult,
    "POST",
  );
}

export function rejectCaretakerRequest(
  requestId: string,
): Promise<ApiResult<PlayerRequestResult>> {
  return request<PlayerRequestResult>(
    `/v1/me/caretaker-requests/${encodeURIComponent(requestId)}/reject`,
    isPlayerRequestResult,
    "POST",
  );
}

export function watchAuth(callback: (user: User | null) => void): () => void {
  return onAuthStateChanged(auth, callback);
}

export { localStorageHasSensitiveKeys };

/** Set by /account just before it sends a newly signed-in Player back. */
const RETURN_FROM_SIGN_IN_KEY = "xogo-returning-from-sign-in";

/**
 * Sends a signed-out visitor on a Player page to /account?next=<nextPage>,
 * which returns them here after they sign in. Returns true when it redirected.
 *
 * Returns false, without redirecting, only when this page was reached by that
 * return trip and still isn't signed in: sign-in worked, but the session
 * cookie didn't stick, so the browser is refusing cookies for this site and
 * another redirect would loop. The caller then says so. A visitor who simply
 * hasn't signed in is always redirected, however many times they arrive.
 */
export function redirectToSignIn(nextPage: PlayerNextPage): boolean {
  const returning = sessionStorage.getItem(RETURN_FROM_SIGN_IN_KEY);
  sessionStorage.removeItem(RETURN_FROM_SIGN_IN_KEY);
  if (returning === nextPage) return false;
  window.location.replace(`/account?next=${nextPage}`);
  return true;
}

/** Called by /account right before it sends the Player back to `nextPage`. */
export function markReturnFromSignIn(nextPage: PlayerNextPage): void {
  sessionStorage.setItem(RETURN_FROM_SIGN_IN_KEY, nextPage);
}

/** Called by a Player page once it has loaded signed in. */
export function clearReturnFromSignIn(): void {
  sessionStorage.removeItem(RETURN_FROM_SIGN_IN_KEY);
}
