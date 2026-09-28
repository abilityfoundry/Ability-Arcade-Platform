/*
  Sign-in failures, in words a player or caretaker can act on.

  Firebase's own messages read like "Firebase: Error (auth/invalid-credential)."
  ACCESSIBILITY: an error has to say what went wrong and how to fix it
  (WCAG 3.3.1 and 3.3.3), and plain words matter most to the people this site
  is for. Each message names the problem and the next step, without jargon or
  apology.

  Deliberately free of Firebase imports: it only reads the `code` property, so
  it can be unit-tested without the SDK (test/auth-errors.test.ts).
*/

const WRONG_DETAILS =
  "That email and password don't match an account. Check them and try again.";

const MESSAGES: Record<string, string> = {
  "auth/invalid-credential": WRONG_DETAILS,
  "auth/invalid-login-credentials": WRONG_DETAILS,
  "auth/wrong-password": WRONG_DETAILS,
  "auth/user-not-found": WRONG_DETAILS,
  "auth/invalid-email":
    "That email address isn't complete. Check it and try again.",
  "auth/missing-password": "Enter your password, then sign in.",
  "auth/user-disabled":
    "This account has been turned off. Contact the person who set it up.",
  "auth/too-many-requests":
    "There have been too many sign-in attempts. Wait a few minutes, then try again.",
  "auth/network-request-failed":
    "The sign-in service can't be reached. Check your internet connection and try again.",
};

/** Shown when the account is fine but the site couldn't finish signing in. */
export const SESSION_FAILED =
  "You couldn't be signed in to Ability Arcade just now. Try again in a moment.";

function errorCode(error: unknown): string | undefined {
  if (typeof error !== "object" || error === null || !("code" in error)) {
    return undefined;
  }
  const { code } = error as { code: unknown };
  return typeof code === "string" ? code : undefined;
}

/**
 * A plain-language message for a failed sign-in. Firebase account errors get
 * a specific message; anything else (the site's own session step, an
 * unexpected response) gets a general one, and the original is logged for
 * support.
 */
export function signInErrorMessage(error: unknown): string {
  const code = errorCode(error);
  if (code && MESSAGES[code]) return MESSAGES[code];
  console.error("Sign-in failed:", error);
  return code?.startsWith("auth/")
    ? "Sign-in didn't work. Check your email and password and try again."
    : SESSION_FAILED;
}
