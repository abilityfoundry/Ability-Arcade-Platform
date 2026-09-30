/*
  The Firebase side of sign-up, shared by the Player and Caretaker modules.
  Each role module (auth.ts, caretaker-auth.ts) calls signUpFor() with its own
  Firebase Auth instance, so a sign-up page still imports only its own role's
  module.

  The steps: create the Firebase sign-in (or, for an email that already has
  one, sign in with the same password), verify the email, then create the
  Ability Arcade account with the role and exchange for a session cookie.
*/
import {
  createUserWithEmailAndPassword,
  onAuthStateChanged,
  sendEmailVerification,
  signInWithEmailAndPassword,
  signOut,
  type Auth,
  type User,
} from "firebase/auth";
import type { Role } from "./api-types";
import { createAccount } from "./session-exchange";

export interface SignUp {
  role: Role;
  /** Reports the signed-in Firebase user (or null) now and on every change. */
  watchUser(callback: (user: User | null) => void): () => void;
  /** The signed-in Firebase user right now, or null. */
  currentUser(): User | null;
  /**
   * Creates the Firebase sign-in, or signs in when the email already has one
   * and the password matches. `created` says which.
   */
  createOrSignIn(
    email: string,
    password: string,
  ): Promise<{ user: User; created: boolean }>;
  /** Sends the verification email, with a link back to this page. */
  sendVerification(user: User): Promise<void>;
  /** Reloads the user from Firebase; true once the email is verified. */
  refreshVerified(user: User): Promise<boolean>;
  /** Creates the account with this role, then signs in to the site. */
  finish(user: User): Promise<void>;
  signOut(): Promise<void>;
}

function isEmailInUse(error: unknown): boolean {
  return (
    typeof error === "object" &&
    error !== null &&
    (error as { code?: unknown }).code === "auth/email-already-in-use"
  );
}

export function signUpFor(
  auth: Auth,
  ready: Promise<void>,
  role: Role,
  exchange: (user: User) => Promise<unknown>,
): SignUp {
  return {
    role,
    watchUser: (callback) => onAuthStateChanged(auth, callback),
    currentUser: () => auth.currentUser,

    async createOrSignIn(email, password) {
      await ready;
      try {
        const credential = await createUserWithEmailAndPassword(
          auth,
          email,
          password,
        );
        return { user: credential.user, created: true };
      } catch (error) {
        if (!isEmailInUse(error)) throw error;
        try {
          const credential = await signInWithEmailAndPassword(
            auth,
            email,
            password,
          );
          return { user: credential.user, created: false };
        } catch {
          // The address has a sign-in and this isn't its password: report
          // the original "already in use", which says what to do.
          throw error;
        }
      }
    },

    // The link returns to this page with its query (for example a headset
    // code to finish linking), so sign-up carries on where it was.
    sendVerification: (user) =>
      sendEmailVerification(user, {
        url: `${window.location.origin}${window.location.pathname}${window.location.search}`,
      }),

    async refreshVerified(user) {
      await user.reload();
      return auth.currentUser?.emailVerified === true;
    },

    async finish(user) {
      // A fresh token, so it carries email_verified: true after verification.
      const idToken = await user.getIdToken(true);
      await createAccount(idToken, role);
      await exchange(user);
    },

    signOut: () => signOut(auth),
  };
}
