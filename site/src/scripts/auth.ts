import {
  isMeEvents,
  isMeSave,
  isMeSessions,
  isMeSummary,
  isPlayerRequestResult,
  isPlayerSession,
  isRequests,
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
  MeEvents,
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
import {
  exchangeIdTokenForSession,
  localStorageHasSensitiveKeys,
  probeSession,
  readApiResult,
} from "./session-exchange";

const app = initializeApp(FIREBASE_CONFIG);
export const auth = getAuth(app);
const persistenceReady = setPersistence(auth, indexedDBLocalPersistence);

/** Pages a Player can be sent back to after signing in, by `?next=` value. */
export type PlayerNextPage = "play" | "dashboard";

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
  ApiResult<{ requests: unknown[] }>
> {
  return request("/v1/me/caretaker-requests", isRequests);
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

/**
 * If there's no valid Player session but there IS a valid Caretaker one,
 * sends the visitor into the Caretaker experience instead of leaving them
 * looking at a Player sign-in prompt. Returns true if it redirected.
 */
export async function redirectIfCaretakerSignedIn(): Promise<boolean> {
  const isCaretaker = await probeSession("/v1/caretaker/players");
  if (isCaretaker) {
    window.location.replace("/caretaker-dashboard");
    return true;
  }
  return false;
}

export function watchAuth(callback: (user: User | null) => void): () => void {
  return onAuthStateChanged(auth, callback);
}

export { localStorageHasSensitiveKeys };

const ACCOUNT_REDIRECT_GUARD_KEY = "xogo-account-redirect-attempted";

/**
 * Redirects to /account?next=<nextPage> the first time this tab hits a 401
 * for that page. If we're back here and still unauthenticated (e.g. the Worker
 * session cookie isn't sticking — see account-page.ts), returns false instead
 * of redirecting again, so the caller can show an error rather than bounce
 * back and forth forever.
 */
export function redirectToAccountOnce(nextPage: PlayerNextPage): boolean {
  if (sessionStorage.getItem(ACCOUNT_REDIRECT_GUARD_KEY) === nextPage) {
    return false;
  }
  sessionStorage.setItem(ACCOUNT_REDIRECT_GUARD_KEY, nextPage);
  window.location.replace(`/account?next=${nextPage}`);
  return true;
}

export function clearAccountRedirectGuard(): void {
  sessionStorage.removeItem(ACCOUNT_REDIRECT_GUARD_KEY);
}
