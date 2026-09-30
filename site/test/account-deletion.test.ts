/*
  Deleting an account from the website, without a browser: when the
  password has to be asked for again, the requests, and the receipt kept
  for /delete-account.
*/
import { afterEach, describe, expect, it, vi } from "vitest";
import {
  clearLocalAccountData,
  DELETE_CONFIRMATION,
  fetchDeletionStatus,
  forgetReceipt,
  needsPasswordAgain,
  rememberReceipt,
  requestAccountDeletion,
  storedReceipt,
} from "../src/scripts/account-deletion";

vi.mock("../src/scripts/config", () => ({ workerUrl: (path: string) => path }));
afterEach(() => vi.unstubAllGlobals());

function memoryStorage() {
  const store = new Map<string, string>();
  return {
    getItem: (k: string) => store.get(k) ?? null,
    setItem: (k: string, v: string) => void store.set(k, v),
    removeItem: (k: string) => void store.delete(k),
    get length() {
      return store.size;
    },
    key: (i: number) => [...store.keys()][i] ?? null,
    clear: () => store.clear(),
    keys: () => [...store.keys()],
  };
}

describe("needsPasswordAgain", () => {
  const now = Date.parse("2026-10-01T12:00:00.000Z");
  it.each([
    [now / 1000 - 60, false],
    [now / 1000 - 4 * 60, false],
    [now / 1000 - 4 * 60 - 1, true],
    [now / 1000 - 3600, true],
    [Number.NaN, true],
  ])("signed in at %d: %s", (authTime, expected) => {
    expect(needsPasswordAgain(authTime, now)).toBe(expected);
  });
});

describe("requests", () => {
  it("asks to delete with the fresh token and the confirm value", async () => {
    const fetchMock = vi.fn(
      async () =>
        new Response(
          JSON.stringify({ status: "deleting", receipt: "r".repeat(64) }),
          { status: 202 },
        ),
    );
    vi.stubGlobal("fetch", fetchMock);
    const result = await requestAccountDeletion("id-token");
    expect(result.body).toEqual({
      status: "deleting",
      receipt: "r".repeat(64),
    });
    expect(fetchMock).toHaveBeenCalledWith("/v1/account", {
      method: "DELETE",
      headers: {
        Authorization: "Bearer id-token",
        "Content-Type": "application/json",
      },
      body: JSON.stringify({ confirm: DELETE_CONFIRMATION }),
    });
  });

  it("passes a refusal through, with its code", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(
        async () =>
          new Response(
            JSON.stringify({
              error: "recent_sign_in_required",
              message: "Sign in again to delete your account.",
            }),
            { status: 401 },
          ),
      ),
    );
    const result = await requestAccountDeletion("old");
    expect(result.body).toBeNull();
    expect(result.error?.error).toBe("recent_sign_in_required");
  });

  it("reads the progress by receipt", async () => {
    const fetchMock = vi.fn(
      async () => new Response(JSON.stringify({ status: "deleted" })),
    );
    vi.stubGlobal("fetch", fetchMock);
    expect((await fetchDeletionStatus("abc")).body).toEqual({
      status: "deleted",
    });
    expect(fetchMock).toHaveBeenCalledWith("/v1/account-deletions/abc");
  });
});

describe("what this browser keeps", () => {
  it("keeps the receipt until it's forgotten, and clears the Caretaker's pending requests", () => {
    const storage = memoryStorage();
    vi.stubGlobal("localStorage", {
      ...storage,
    });
    // Object.keys(localStorage) must list stored keys, as a real Storage does.
    const proxy = new Proxy(storage, {
      ownKeys: () => storage.keys(),
      getOwnPropertyDescriptor: () => ({
        enumerable: true,
        configurable: true,
      }),
    });
    vi.stubGlobal("localStorage", proxy);

    rememberReceipt("r1");
    expect(storedReceipt()).toBe("r1");
    forgetReceipt();
    expect(storedReceipt()).toBeNull();

    storage.setItem("xogo-caretaker-pending-requests:c1", "[]");
    storage.setItem("theme", "dark");
    clearLocalAccountData();
    expect(storage.keys()).toEqual(["theme"]);
  });
});
