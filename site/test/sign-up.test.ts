/*
  The pieces of sign-up that don't need a browser: the sign-up request, the
  error it raises, what a sign-in page says about an account it can't use,
  and the plain-language sign-up messages.
*/
import { afterEach, describe, expect, it, vi } from "vitest";
import { accountProblem } from "../src/scripts/account-problems";
import { isAccountCreated } from "../src/scripts/api-validation";
import {
  ACCOUNT_MESSAGES,
  signUpErrorMessage,
} from "../src/scripts/auth-errors";
import {
  ApiRequestError,
  apiErrorCode,
  createAccount,
  exchangeIdTokenForSession,
} from "../src/scripts/session-exchange";
import { isPlayerSession } from "../src/scripts/api-validation";

vi.mock("../src/scripts/config", () => ({ workerUrl: (path: string) => path }));
afterEach(() => {
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

const apiError = (status: number, error: string) =>
  Response.json({ error, message: `${error} from the API` }, { status });

describe("createAccount", () => {
  it("POSTs only the role, with the ID token as a bearer token", async () => {
    const fetchMock = vi.fn(async () =>
      Response.json({ accountId: "a-1", role: "player" }, { status: 201 }),
    );
    vi.stubGlobal("fetch", fetchMock);

    await expect(createAccount("id-token", "player")).resolves.toEqual({
      accountId: "a-1",
      role: "player",
    });
    const [path, init] = fetchMock.mock.calls[0] as unknown as [
      string,
      RequestInit,
    ];
    expect(path).toBe("/v1/accounts");
    expect(init.method).toBe("POST");
    expect(new Headers(init.headers).get("Authorization")).toBe(
      "Bearer id-token",
    );
    expect(JSON.parse(String(init.body))).toEqual({ role: "player" });
  });

  it.each([
    [403, "email_unverified"],
    [409, "role_conflict"],
    [401, "invalid_token"],
  ])("raises an ApiRequestError keeping %i %s", async (status, code) => {
    vi.stubGlobal("fetch", async () => apiError(status, code));
    const error = await createAccount("id-token", "caretaker").catch(
      (e: unknown) => e,
    );
    expect(error).toBeInstanceOf(ApiRequestError);
    expect(error).toMatchObject({ status, code });
    expect(apiErrorCode(error)).toBe(code);
  });

  it("refuses a success response of the wrong shape", async () => {
    vi.stubGlobal("fetch", async () => Response.json({ accountId: "a-1" }));
    await expect(createAccount("id-token", "player")).rejects.toThrow(
      /Invalid response/,
    );
  });
});

describe("the session exchange keeps the API's error code", () => {
  it.each([
    [403, "account_required"],
    [409, "role_conflict"],
  ])("%i %s", async (status, code) => {
    vi.stubGlobal("fetch", async () => apiError(status, code));
    const error = await exchangeIdTokenForSession(
      "/v1/auth/session",
      "id-token",
      isPlayerSession,
    ).catch((e: unknown) => e);
    expect(apiErrorCode(error)).toBe(code);
  });
});

describe("isAccountCreated", () => {
  it("accepts both roles and nothing else", () => {
    expect(isAccountCreated({ accountId: "a", role: "player" })).toBe(true);
    expect(isAccountCreated({ accountId: "a", role: "caretaker" })).toBe(true);
    expect(isAccountCreated({ accountId: "a", role: "admin" })).toBe(false);
    expect(isAccountCreated({ accountId: "", role: "player" })).toBe(false);
    expect(isAccountCreated(null)).toBe(false);
  });
});

describe("accountProblem", () => {
  const failed = (code: string) => new ApiRequestError(403, code, code);

  it.each(["account_required", "email_unverified"])(
    "%s: finish setting up, on this account type's sign-up page",
    (code) => {
      expect(accountProblem(failed(code), "player")).toEqual({
        message: ACCOUNT_MESSAGES.account_required,
        link: {
          href: "/player-sign-up",
          label: "Finish setting up your account",
        },
      });
      expect(accountProblem(failed(code), "caretaker")?.link.href).toBe(
        "/caretaker-sign-up",
      );
    },
  );

  it("role_conflict on the Player page: it's a Caretaker account, go to Caretaker sign-in", () => {
    expect(accountProblem(failed("role_conflict"), "player")).toEqual({
      message: ACCOUNT_MESSAGES.role_conflict_caretaker,
      link: { href: "/caretaker-account", label: "Go to Caretaker sign-in" },
    });
  });

  it("role_conflict on the Caretaker page: it's a Player account, go to Player sign-in", () => {
    expect(accountProblem(failed("role_conflict"), "caretaker")).toEqual({
      message: ACCOUNT_MESSAGES.role_conflict_player,
      link: { href: "/account", label: "Go to Player sign-in" },
    });
  });

  it("returns null for any other failure", () => {
    expect(accountProblem(new Error("network"), "player")).toBeNull();
    expect(accountProblem(failed("invalid_token"), "player")).toBeNull();
  });
});

describe("signUpErrorMessage", () => {
  const firebaseError = (code: string) =>
    Object.assign(new Error(`Firebase: Error (${code}).`), { code });

  it.each([
    "auth/email-already-in-use",
    "auth/weak-password",
    "auth/password-does-not-meet-requirements",
    "auth/invalid-email",
    "auth/missing-password",
    "auth/too-many-requests",
    "auth/network-request-failed",
  ])("%s gets a specific message with no Firebase wording", (code) => {
    const message = signUpErrorMessage(firebaseError(code));
    expect(message).not.toMatch(/firebase|auth\//i);
    expect(message.length).toBeGreaterThan(20);
  });

  it("anything else gets a general message and is logged", () => {
    const log = vi.spyOn(console, "error").mockImplementation(() => {});
    expect(signUpErrorMessage(new Error("boom"))).toBe(
      "Your account couldn't be created just now. Try again in a moment.",
    );
    expect(log).toHaveBeenCalled();
  });
});
