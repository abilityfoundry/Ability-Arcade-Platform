/*
  Sign-in errors are what people see at the moment they are most likely to
  give up, so each one must be specific, actionable, and free of system
  vocabulary.
*/
import { afterEach, describe, expect, it, vi } from "vitest";
import { SESSION_FAILED, signInErrorMessage } from "../src/scripts/auth-errors";

const firebaseError = (code: string) =>
  Object.assign(new Error(`Firebase: Error (${code}).`), { code });

afterEach(() => vi.restoreAllMocks());

describe("signInErrorMessage", () => {
  it.each([
    "auth/invalid-credential",
    "auth/invalid-login-credentials",
    "auth/wrong-password",
    "auth/user-not-found",
  ])(
    "gives %s the same message, so it doesn't reveal which accounts exist",
    (code) => {
      expect(signInErrorMessage(firebaseError(code))).toBe(
        "That email and password don't match an account. Check them and try again.",
      );
    },
  );

  it("says what to do when there are too many attempts", () => {
    expect(signInErrorMessage(firebaseError("auth/too-many-requests"))).toMatch(
      /wait a few minutes/i,
    );
  });

  it("points at the connection when the network fails", () => {
    expect(
      signInErrorMessage(firebaseError("auth/network-request-failed")),
    ).toMatch(/internet connection/i);
  });

  it("falls back to a general account message for an unknown auth code", () => {
    vi.spyOn(console, "error").mockImplementation(() => {});
    expect(signInErrorMessage(firebaseError("auth/brand-new-code"))).toMatch(
      /check your email and password/i,
    );
  });

  it("treats a failed session step as a site problem, not a wrong password", () => {
    vi.spyOn(console, "error").mockImplementation(() => {});
    expect(signInErrorMessage(new Error("Worker session failed (500)"))).toBe(
      SESSION_FAILED,
    );
  });

  it("logs the original error for support", () => {
    const log = vi.spyOn(console, "error").mockImplementation(() => {});
    const original = new Error("Worker session failed (500)");
    signInErrorMessage(original);
    expect(log).toHaveBeenCalledWith("Sign-in failed:", original);
  });

  it.each([undefined, null, "boom", 42])("handles a thrown %s", (thrown) => {
    vi.spyOn(console, "error").mockImplementation(() => {});
    expect(signInErrorMessage(thrown)).toBe(SESSION_FAILED);
  });

  it("never shows Firebase or system vocabulary", () => {
    vi.spyOn(console, "error").mockImplementation(() => {});
    const codes = [
      "auth/invalid-credential",
      "auth/invalid-email",
      "auth/missing-password",
      "auth/user-disabled",
      "auth/too-many-requests",
      "auth/network-request-failed",
      "auth/unknown",
    ];
    for (const message of [
      ...codes.map((code) => signInErrorMessage(firebaseError(code))),
      signInErrorMessage(new Error("x")),
    ]) {
      expect(message).not.toMatch(/firebase|auth\/|worker|token|cookie|http/i);
    }
  });
});
