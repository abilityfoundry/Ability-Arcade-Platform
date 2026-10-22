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

/*
  Sign-up failures from Firebase. An address that already has a Firebase
  sign-in is handled by the sign-up page itself (it signs in with the same
  password and carries on), so it only gets a message when that fails too.
*/
const SIGN_UP_MESSAGES: Record<string, string> = {
  "auth/email-already-in-use":
    "This email already has an account, and that password doesn't match it. Sign in instead, or use a different email.",
  "auth/weak-password":
    "Choose a longer password: at least 8 characters. A short phrase is easy to remember.",
  "auth/password-does-not-meet-requirements":
    "Choose a longer password: at least 8 characters. A short phrase is easy to remember.",
  "auth/invalid-email":
    "That email address isn't complete. Check it and try again.",
  "auth/missing-password": "Enter a password, then create your account.",
  "auth/too-many-requests":
    "There have been too many attempts. Wait a few minutes, then try again.",
  "auth/network-request-failed":
    "The sign-in service can't be reached. Check your internet connection and try again.",
};

/**
 * The API's answers about the account itself (see Server/cloudflare/worker/README.md).
 * The pages add a link that fixes each one: to finish setting up, or to the
 * other account type's sign-in.
 */
export const ACCOUNT_MESSAGES = {
  account_required:
    "Your sign-in worked, but setting up your account isn't finished.",
  email_unverified:
    "Your email address isn't verified yet. Open the link in the email we sent you, then try again.",
  role_conflict_player:
    "This email belongs to a Player account. Sign in on the Player page instead.",
  role_conflict_caretaker:
    "This email belongs to a Caretaker account. Sign in on the Caretaker page instead.",
} as const;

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

/** A plain-language message for a failed sign-up step. */
export function signUpErrorMessage(error: unknown): string {
  const code = errorCode(error);
  if (code && SIGN_UP_MESSAGES[code]) return SIGN_UP_MESSAGES[code];
  console.error("Sign-up failed:", error);
  return "Your account couldn't be created just now. Try again in a moment.";
}
