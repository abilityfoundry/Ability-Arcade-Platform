/*
  What to tell someone whose sign-in worked but whose account can't be used
  on this page, and the one link that fixes it:

  - sign-up isn't finished (403 account_required, or email_unverified):
    finish setting up, on this role's sign-up page;
  - the account is the other type (409 role_conflict): that type's sign-in.

  Free of Firebase and DOM imports so it can be unit-tested
  (test/account-problems.test.ts).
*/
import type { Role } from "./api-types";
import { ACCOUNT_MESSAGES } from "./auth-errors";
import { apiErrorCode } from "./session-exchange";

export interface AccountProblem {
  message: string;
  link: { href: string; label: string };
}

export const SIGN_IN_PAGE: Record<Role, string> = {
  player: "/account",
  caretaker: "/caretaker-account",
};

export const SIGN_UP_PAGE: Record<Role, string> = {
  player: "/player-sign-up",
  caretaker: "/caretaker-sign-up",
};

const ROLE_NAME: Record<Role, string> = {
  player: "Player",
  caretaker: "Caretaker",
};

const other = (role: Role): Role =>
  role === "player" ? "caretaker" : "player";

/** The problem behind a failed sign-in on `pageRole`'s page, or null if it's a different failure. */
export function accountProblem(
  error: unknown,
  pageRole: Role,
): AccountProblem | null {
  const code = apiErrorCode(error);
  if (code === "account_required" || code === "email_unverified") {
    return {
      message: ACCOUNT_MESSAGES.account_required,
      link: {
        href: SIGN_UP_PAGE[pageRole],
        label: "Finish setting up your account",
      },
    };
  }
  if (code === "role_conflict") {
    const actual = other(pageRole);
    return {
      message: ACCOUNT_MESSAGES[`role_conflict_${actual}`],
      link: {
        href: SIGN_IN_PAGE[actual],
        label: `Go to ${ROLE_NAME[actual]} sign-in`,
      },
    };
  }
  return null;
}
