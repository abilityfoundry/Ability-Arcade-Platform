import { afterEach, describe, expect, it, vi } from "vitest";
import {
  isCaretakerSession,
  isPlayerSession,
} from "../src/scripts/api-validation";
import {
  exchangeIdTokenForSession,
  readApiResult,
} from "../src/scripts/session-exchange";

vi.mock("../src/scripts/config", () => ({ workerUrl: (path: string) => path }));
afterEach(() => vi.unstubAllGlobals());
const player = { playerId: "player-1", expiresInSec: 3600 };
const caretaker = { caretakerId: "caretaker-1", expiresInSec: 3600 };

describe("API response boundary", () => {
  it("returns validated success data", async () => {
    await expect(
      readApiResult(Response.json(player), isPlayerSession),
    ).resolves.toEqual({ status: 200, body: player });
  });

  it("keeps API errors separate from success data", async () => {
    const error = { error: "unauthorized", message: "Sign in first." };
    await expect(
      readApiResult(Response.json(error, { status: 401 }), isPlayerSession),
    ).resolves.toEqual({ status: 401, body: null, error });
  });

  it("preserves raw failure text without treating it as success data", async () => {
    await expect(
      readApiResult(
        new Response("<html>Unavailable</html>", { status: 502 }),
        isPlayerSession,
      ),
    ).resolves.toEqual({
      status: 502,
      body: null,
      raw: "<html>Unavailable</html>",
    });
  });

  it("handles an empty failure response", async () => {
    await expect(
      readApiResult(new Response(null, { status: 500 }), isPlayerSession),
    ).resolves.toEqual({ status: 500, body: null });
  });

  it.each([
    "",
    "<html>Oops</html>",
    "null",
    "[]",
    "42",
    "{}",
    JSON.stringify({ error: "bad", message: "Oops" }),
    JSON.stringify(caretaker),
    JSON.stringify({ ...player, expiresInSec: "3600" }),
  ])("rejects invalid successful response %s", async (body) => {
    await expect(
      readApiResult(new Response(body), isPlayerSession),
    ).rejects.toThrow("Invalid response from the server");
  });
});

describe("session exchange", () => {
  it("validates a Player session and preserves request credentials", async () => {
    const fetchMock = vi.fn().mockResolvedValue(Response.json(player));
    vi.stubGlobal("fetch", fetchMock);
    await expect(
      exchangeIdTokenForSession(
        "/v1/auth/session",
        "test-token",
        isPlayerSession,
      ),
    ).resolves.toEqual(player);
    expect(fetchMock).toHaveBeenCalledExactlyOnceWith("/v1/auth/session", {
      method: "POST",
      credentials: "include",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ idToken: "test-token" }),
    });
  });

  it("validates a Caretaker session", async () => {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(Response.json(caretaker)));
    await expect(
      exchangeIdTokenForSession(
        "/v1/caretaker/auth/session",
        "test-token",
        isCaretakerSession,
      ),
    ).resolves.toEqual(caretaker);
  });

  it("rejects a Player session at the Caretaker endpoint", async () => {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(Response.json(player)));
    await expect(
      exchangeIdTokenForSession(
        "/v1/caretaker/auth/session",
        "test-token",
        isCaretakerSession,
      ),
    ).rejects.toThrow("Invalid response");
  });

  it("rejects empty successful session responses", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(new Response(null, { status: 204 })),
    );
    await expect(
      exchangeIdTokenForSession(
        "/v1/auth/session",
        "test-token",
        isPlayerSession,
      ),
    ).rejects.toThrow("Invalid response");
  });

  it("retains a structured API failure message", async () => {
    vi.stubGlobal(
      "fetch",
      vi
        .fn()
        .mockResolvedValue(
          Response.json(
            { error: "invalid_token", message: "Session expired." },
            { status: 401 },
          ),
        ),
    );
    await expect(
      exchangeIdTokenForSession(
        "/v1/auth/session",
        "test-token",
        isPlayerSession,
      ),
    ).rejects.toThrow("Session expired.");
  });

  it("does not display raw HTML errors", async () => {
    vi.stubGlobal(
      "fetch",
      vi
        .fn()
        .mockResolvedValue(
          new Response("<html>bad gateway</html>", { status: 502 }),
        ),
    );
    await expect(
      exchangeIdTokenForSession(
        "/v1/auth/session",
        "test-token",
        isPlayerSession,
      ),
    ).rejects.toThrow("Worker session failed (502)");
  });
});
