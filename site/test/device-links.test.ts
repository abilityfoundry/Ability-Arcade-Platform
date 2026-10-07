/*
  Headset linking on the website, without a browser: reading a code however
  it's typed, the only place ?next= may send someone after sign-in, and the
  requests the pages make.
*/
import { afterEach, describe, expect, it, vi } from "vitest";
import {
  answerCode,
  linkReturn,
  listHeadsets,
  normalizeCode,
  previewCode,
  removeHeadset,
} from "../src/scripts/device-links";

vi.mock("../src/scripts/config", () => ({ workerUrl: (path: string) => path }));
afterEach(() => vi.unstubAllGlobals());

describe("normalizeCode", () => {
  it.each([
    ["bcdf-ghjk", "BCDF-GHJK"],
    ["BCDFGHJK", "BCDF-GHJK"],
    [" bcdf ghjk ", "BCDF-GHJK"],
    ["BcDf-GhJk", "BCDF-GHJK"],
  ])("reads %j as %s", (input, code) => {
    expect(normalizeCode(input)).toBe(code);
  });

  it.each([
    "",
    null,
    "BCDFGHJ",
    "BCDFGHJKL",
    "ABCD-EFGH",
    "BCD0-GHJK",
    "BCDF_GHJK",
  ])("refuses %j", (input) => {
    expect(normalizeCode(input)).toBeNull();
  });
});

describe("linkReturn", () => {
  it("returns to this role's link page, keeping a valid code", () => {
    expect(linkReturn("player", "?next=player-link&code=bcdf-ghjk")).toBe(
      "/player-link?code=BCDF-GHJK",
    );
    expect(linkReturn("caretaker", "?next=caretaker-link")).toBe(
      "/caretaker-link",
    );
  });

  it("drops a code that isn't one", () => {
    expect(
      linkReturn("player", "?next=player-link&code=<script>alert(1)</script>"),
    ).toBe("/player-link");
  });

  it.each([
    ["the other role's link page", "?next=caretaker-link"],
    ["another page", "?next=dashboard"],
    ["another site", "?next=https://evil.example"],
    ["a path trick", "?next=/player-link"],
    ["nothing", ""],
  ])("ignores %s", (_label, search) => {
    expect(linkReturn("player", search)).toBeNull();
  });
});

describe("the pages' requests", () => {
  const calls = () => {
    const fetchMock = vi.fn(async () => Response.json({ ok: true }));
    vi.stubGlobal("fetch", fetchMock);
    return fetchMock;
  };
  const lastCall = (fetchMock: ReturnType<typeof calls>) =>
    fetchMock.mock.calls.at(-1) as unknown as [string, RequestInit];

  it("Players use /v1/me, Caretakers /v1/caretaker, always with the cookie", async () => {
    const fetchMock = calls();
    await previewCode("player", "BCDF-GHJK").catch(() => {});
    expect(lastCall(fetchMock)[0]).toBe(
      "/v1/me/device-authorizations/BCDF-GHJK",
    );
    expect(lastCall(fetchMock)[1]).toMatchObject({
      method: "GET",
      credentials: "include",
    });
    await answerCode("caretaker", "BCDF-GHJK", "approve").catch(() => {});
    expect(lastCall(fetchMock)[0]).toBe(
      "/v1/caretaker/device-authorizations/BCDF-GHJK/approve",
    );
    expect(lastCall(fetchMock)[1].method).toBe("POST");
    await listHeadsets("player").catch(() => {});
    expect(lastCall(fetchMock)[0]).toBe("/v1/me/devices");
    await removeHeadset("caretaker", "device/1").catch(() => {});
    expect(lastCall(fetchMock)[0]).toBe("/v1/caretaker/devices/device%2F1");
    expect(lastCall(fetchMock)[1].method).toBe("DELETE");
  });

  it("reports Retry-After when rate-limited", async () => {
    vi.stubGlobal("fetch", async () =>
      Response.json(
        { error: "rate_limited", message: "Too many" },
        { status: 429, headers: { "Retry-After": "300" } },
      ),
    );
    await expect(previewCode("player", "BCDF-GHJK")).resolves.toMatchObject({
      status: 429,
      retryAfterSec: 300,
    });
  });
});
