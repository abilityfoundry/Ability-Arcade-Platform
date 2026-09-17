import { describe, expect, it } from "vitest";
import {
  api,
  createEnv,
  firebaseToken,
  sampleEvent,
  sampleSave,
  sampleSession,
  testKeys,
  tokenWithOtherKey,
} from "./helpers";
import { COOKIE_NAME } from "../src/constants";
import { handleRequest } from "../src/index";

const PLAYER = "firebase-uid-a";
const OTHER = "firebase-uid-b";

describe("authentication", () => {
  it("accepts a valid Firebase token and derives playerId from sub", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const res = await api(env, "GET", "/v1/save", { token });
    expect(res.status).toBe(200);
    expect(res.json.save).toBeNull();
  });

  it("rejects an expired token", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER, { expPast: true });
    const res = await api(env, "GET", "/v1/save", { token });
    expect(res.status).toBe(401);
  });

  it("rejects an invalid issuer", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER, { iss: "https://securetoken.google.com/other" });
    const res = await api(env, "GET", "/v1/save", { token });
    expect(res.status).toBe(401);
  });

  it("rejects an invalid audience", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER, { aud: "wrong-project" });
    const res = await api(env, "GET", "/v1/save", { token });
    expect(res.status).toBe(401);
  });

  it("rejects an invalid signature", async () => {
    const env = createEnv();
    const token = await tokenWithOtherKey(PLAYER);
    const res = await api(env, "GET", "/v1/save", { token });
    expect(res.status).toBe(401);
  });

  it("rejects missing auth", async () => {
    const env = createEnv();
    const res = await api(env, "GET", "/v1/save");
    expect(res.status).toBe(401);
  });

  it("issues an HttpOnly session cookie for the future website flow", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const res = await api(env, "POST", "/v1/auth/session", { json: { idToken: token } });
    expect(res.status).toBe(200);
    expect(res.json.playerId).toBe(PLAYER);
    const setCookie = res.headers.get("Set-Cookie") || "";
    expect(setCookie).toContain(COOKIE_NAME);
    expect(setCookie.toLowerCase()).toContain("httponly");
    expect(setCookie).toContain("Max-Age=3600");
    expect(setCookie.toLowerCase()).toContain("samesite=none");
    expect(setCookie.toLowerCase()).toContain("secure");

    const cookie = setCookie.split(";")[0];
    const me = await api(env, "GET", "/v1/me/summary", { cookie });
    expect(me.status).toBe(200);

    const save = await api(env, "GET", "/v1/me/save", { cookie });
    expect(save.status).not.toBe(401);
    expect(save.status).toBe(200);
    expect(save.json.playerId).toBe(PLAYER);
    expect(save.json.save).toBeNull();

    const put = await api(env, "PUT", "/v1/save", {
      cookie,
      json: sampleSave(PLAYER, "2026-09-17T05:00:00.000Z", { xogold: 2, lastPlatform: "webgl" }),
    });
    expect(put.status).toBe(200);
    expect(put.json.status).toBe("created");

    const again = await api(env, "GET", "/v1/me/save", { cookie });
    expect(again.status).toBe(200);
    expect(again.json.playerId).toBe(PLAYER);
    expect(again.json.save.xogold).toBe(2);
    expect(again.json.save.lastPlatform).toBe("webgl");
  });

  it("uses SameSite=Lax for non-HTTPS local cookies", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const { getKey } = await testKeys();
    const request = new Request("http://127.0.0.1:8787/v1/auth/session", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ idToken: token }),
    });
    const response = await handleRequest(request, env, getKey);
    const setCookie = response.headers.get("Set-Cookie") || "";
    expect(setCookie.toLowerCase()).toContain("samesite=lax");
    expect(setCookie.toLowerCase()).not.toContain("samesite=none");
  });

  it("allows credentialed CORS from an allowed website origin", async () => {
    const env = createEnv();
    const { getKey } = await testKeys();
    const request = new Request("https://example.com/v1/auth/session", {
      method: "OPTIONS",
      headers: {
        Origin: "http://localhost:8888",
        "Access-Control-Request-Method": "POST",
      },
    });
    const response = await handleRequest(request, env, getKey);
    expect(response.status).toBe(204);
    expect(response.headers.get("Access-Control-Allow-Origin")).toBe("http://localhost:8888");
    expect(response.headers.get("Access-Control-Allow-Credentials")).toBe("true");

    const denied = await handleRequest(
      new Request("https://example.com/v1/me/save", {
        method: "GET",
        headers: { Origin: "https://evil.example" },
      }),
      env,
      getKey
    );
    expect(denied.headers.get("Access-Control-Allow-Origin")).toBeNull();
  });

  it("logout clears the cookie", async () => {
    const env = createEnv();
    const res = await api(env, "POST", "/v1/auth/logout");
    expect(res.status).toBe(200);
    expect(res.headers.get("Set-Cookie") || "").toContain("Max-Age=0");
  });
});

describe("R2 PlayerSave", () => {
  it("creates, reads, and updates a save", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const first = sampleSave(PLAYER, "2026-09-16T10:00:00.000Z");
    const put = await api(env, "PUT", "/v1/save", { token, json: first });
    expect(put.status).toBe(200);
    expect(put.json.status).toBe("created");

    const got = await api(env, "GET", "/v1/save", { token });
    expect(got.json.save.xogold).toBe(3);
    expect(got.json.save.games.monsterMash.currentLevel).toBe(1);

    const newer = sampleSave(PLAYER, "2026-09-16T11:00:00.000Z", { xogold: 8 });
    const update = await api(env, "PUT", "/v1/save", { token, json: newer });
    expect(update.status).toBe(200);
    expect(update.json.status).toBe("updated");
    expect(update.json.save.xogold).toBe(8);
  });

  it("returns 409 and does not overwrite a newer server save", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    await api(env, "PUT", "/v1/save", {
      token,
      json: sampleSave(PLAYER, "2026-09-16T12:00:00.000Z", { xogold: 10 }),
    });
    const conflict = await api(env, "PUT", "/v1/save", {
      token,
      json: sampleSave(PLAYER, "2026-09-16T11:00:00.000Z", { xogold: 1 }),
    });
    expect(conflict.status).toBe(409);
    expect(conflict.json.error).toBe("save_conflict");
    expect(conflict.json.serverUpdatedAt).toBe("2026-09-16T12:00:00.000Z");
    expect(conflict.json.serverSave.xogold).toBe(10);

    const got = await api(env, "GET", "/v1/save", { token });
    expect(got.json.save.xogold).toBe(10);
  });

  it("rejects a client playerId that does not match the token sub", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const res = await api(env, "PUT", "/v1/save", {
      token,
      json: sampleSave(OTHER, "2026-09-16T10:00:00.000Z"),
    });
    expect(res.status).toBe(401);
  });

  it("rejects a malformed save", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const res = await api(env, "PUT", "/v1/save", { token, json: { schemaVersion: 1 } });
    expect(res.status).toBe(400);
  });

  it("does not allow player B to read player A save", async () => {
    const env = createEnv();
    const tokenA = await firebaseToken(PLAYER);
    const tokenB = await firebaseToken(OTHER);
    await api(env, "PUT", "/v1/save", {
      token: tokenA,
      json: sampleSave(PLAYER, "2026-09-16T10:00:00.000Z", { xogold: 99 }),
    });
    const got = await api(env, "GET", "/v1/me/save", { token: tokenB });
    expect(got.status).toBe(200);
    expect(got.json.save).toBeNull();
  });
});

describe("D1 sessions and events", () => {
  it("inserts an open session and later closes the same session_id", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const open = sampleSession(PLAYER, "sess-1", false);
    const first = await api(env, "POST", "/v1/sync", {
      token,
      json: { sessions: [open], events: [sampleEvent(PLAYER, "sess-1", "evt-1")] },
    });
    expect(first.status).toBe(200);
    expect(first.json.sessions[0].status).toBe("inserted");
    expect(first.json.events[0].status).toBe("inserted");

    const d1 = env.DB as any;
    expect(d1.sessions.get("sess-1").ended_at).toBeNull();

    const closed = sampleSession(PLAYER, "sess-1", true);
    const second = await api(env, "POST", "/v1/sync", {
      token,
      json: { sessions: [closed], events: [sampleEvent(PLAYER, "sess-1", "evt-2", "session_ended")] },
    });
    expect(second.json.sessions[0].status).toBe("updated");
    expect(d1.sessions.size).toBe(1);
    expect(d1.sessions.get("sess-1").ended_at).toBe("2026-09-16T10:05:00.000Z");
    expect(d1.sessions.get("sess-1").result).toBe("ended");
  });

  it("is idempotent for duplicate event_id", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const body = {
      sessions: [sampleSession(PLAYER, "sess-dup")],
      events: [sampleEvent(PLAYER, "sess-dup", "evt-dup")],
    };
    await api(env, "POST", "/v1/sync", { token, json: body });
    const again = await api(env, "POST", "/v1/sync", { token, json: body });
    expect(again.json.events[0].status).toBe("duplicate");
    expect((env.DB as any).events.size).toBe(1);
  });

  it("rejects an event with another player's playerId", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const res = await api(env, "POST", "/v1/sync", {
      token,
      json: {
        sessions: [sampleSession(PLAYER, "sess-x")],
        events: [sampleEvent(OTHER, "sess-x", "evt-x")],
      },
    });
    expect(res.json.events[0].status).toBe("rejected");
    expect((env.DB as any).events.size).toBe(0);
  });

  it("rejects an invalid game", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const session = { ...sampleSession(PLAYER, "sess-g"), game: "world_tour" };
    const res = await api(env, "POST", "/v1/sync", { token, json: { sessions: [session] } });
    expect(res.json.sessions[0].status).toBe("rejected");
    expect(res.json.sessions[0].error).toMatch(/game/i);
  });

  it("rejects an invalid platform", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const session = { ...sampleSession(PLAYER, "sess-p"), platform: "mobile" };
    const res = await api(env, "POST", "/v1/sync", { token, json: { sessions: [session] } });
    expect(res.json.sessions[0].status).toBe("rejected");
  });

  it("rejects an invalid event type", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const res = await api(env, "POST", "/v1/sync", {
      token,
      json: {
        sessions: [sampleSession(PLAYER, "sess-t")],
        events: [{ ...sampleEvent(PLAYER, "sess-t", "evt-t"), eventType: "button_pressed" }],
      },
    });
    expect(res.json.events[0].status).toBe("rejected");
  });

  it("accepts the raw-telemetry event types (mash_attempt, cafe_note_hit) and stores their payload as-is", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const mashPayload = {
      attemptIndex: 1,
      firstColor: "Red",
      secondColor: "Yellow",
      resultColor: "Orange",
      resultNumber: 0,
      targetColor: "Orange",
      targetNumber: 0,
      isMatch: true,
      elapsedSinceLevelStartSec: 4.2,
      elapsedSinceLastAttemptSec: 4.2,
      navPressesSinceLastAttempt: 3,
    };
    const notePayload = {
      noteIndex: 2,
      noteType: "Mi",
      grade: 3,
      timingError: 0.05,
      reactionTimeSec: 0.8,
      wasPressed: true,
      requiredTimeSec: 1.2,
    };
    const res = await api(env, "POST", "/v1/sync", {
      token,
      json: {
        sessions: [sampleSession(PLAYER, "sess-raw")],
        events: [
          {
            ...sampleEvent(PLAYER, "sess-raw", "evt-mash", "mash_attempt"),
            payloadJson: JSON.stringify(mashPayload),
          },
          {
            ...sampleEvent(PLAYER, "sess-raw", "evt-note", "cafe_note_hit"),
            payloadJson: JSON.stringify(notePayload),
          },
        ],
      },
    });
    expect(res.status).toBe(200);
    expect(res.json.events.map((e: { status: string }) => e.status)).toEqual(["inserted", "inserted"]);

    const events = await api(env, "GET", "/v1/me/events", { token });
    const mashRow = events.json.events.find((e: { event_id: string }) => e.event_id === "evt-mash");
    const noteRow = events.json.events.find((e: { event_id: string }) => e.event_id === "evt-note");
    expect(JSON.parse(mashRow.payload_json)).toMatchObject(mashPayload);
    expect(JSON.parse(noteRow.payload_json)).toMatchObject(notePayload);
  });

  it("rejects a missing sessionId", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const res = await api(env, "POST", "/v1/sync", {
      token,
      json: {
        sessions: [sampleSession(PLAYER, "sess-m")],
        events: [{ ...sampleEvent(PLAYER, "sess-m", "evt-m"), sessionId: "" }],
      },
    });
    expect(res.json.events[0].status).toBe("rejected");
  });

  it("rejects an event whose session belongs to another player", async () => {
    const env = createEnv();
    const tokenA = await firebaseToken(PLAYER);
    const tokenB = await firebaseToken(OTHER);
    await api(env, "POST", "/v1/sync", {
      token: tokenA,
      json: { sessions: [sampleSession(PLAYER, "sess-owned")] },
    });
    const res = await api(env, "POST", "/v1/sync", {
      token: tokenB,
      json: { events: [sampleEvent(OTHER, "sess-owned", "evt-stolen")] },
    });
    expect(res.json.events[0].status).toBe("rejected");
  });
});

describe("POST /v1/sync", () => {
  it("syncs save, sessions, and events together", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const res = await api(env, "POST", "/v1/sync", {
      token,
      json: {
        save: sampleSave(PLAYER, "2026-09-16T10:00:00.000Z"),
        sessions: [sampleSession(PLAYER, "sess-full")],
        events: [sampleEvent(PLAYER, "sess-full", "evt-full")],
      },
    });
    expect(res.status).toBe(200);
    expect(res.json.save.status).toBe("created");
    expect(res.json.sessions[0].status).toBe("inserted");
    expect(res.json.events[0].status).toBe("inserted");

    const me = await api(env, "GET", "/v1/me/summary", { token });
    expect(me.json.sessionCount).toBe(1);
    expect(me.json.eventCount).toBe(1);
  });

  it("ingests analytics when save conflicts (J1)", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    await api(env, "PUT", "/v1/save", {
      token,
      json: sampleSave(PLAYER, "2026-09-16T12:00:00.000Z", { xogold: 50 }),
    });
    const res = await api(env, "POST", "/v1/sync", {
      token,
      json: {
        save: sampleSave(PLAYER, "2026-09-16T09:00:00.000Z", { xogold: 1 }),
        sessions: [sampleSession(PLAYER, "sess-j1")],
        events: [sampleEvent(PLAYER, "sess-j1", "evt-j1")],
      },
    });
    expect(res.status).toBe(409);
    expect(res.json.save.status).toBe("conflict");
    expect(res.json.sessions[0].status).toBe("inserted");
    expect(res.json.events[0].status).toBe("inserted");

    const save = await api(env, "GET", "/v1/save", { token });
    expect(save.json.save.xogold).toBe(50);
    const events = await api(env, "GET", "/v1/me/events", { token });
    expect(events.json.events).toHaveLength(1);
  });

  it("duplicate full sync does not duplicate events", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const body = {
      save: sampleSave(PLAYER, "2026-09-16T10:00:00.000Z"),
      sessions: [sampleSession(PLAYER, "sess-idemp")],
      events: [sampleEvent(PLAYER, "sess-idemp", "evt-idemp")],
    };
    await api(env, "POST", "/v1/sync", { token, json: body });
    const again = await api(env, "POST", "/v1/sync", { token, json: body });
    expect(again.json.events[0].status).toBe("duplicate");
    expect(again.json.sessions[0].status).toBe("unchanged");
    expect((env.DB as any).events.size).toBe(1);
    expect((env.DB as any).sessions.size).toBe(1);
  });

  it("reports partial success for mixed valid and invalid items", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const res = await api(env, "POST", "/v1/sync", {
      token,
      json: {
        sessions: [sampleSession(PLAYER, "sess-ok"), { ...sampleSession(PLAYER, "sess-bad"), game: "nope" }],
        events: [sampleEvent(PLAYER, "sess-ok", "evt-ok"), { ...sampleEvent(PLAYER, "sess-ok", "evt-bad"), eventType: "nope" }],
      },
    });
    expect(res.status).toBe(200);
    expect(res.json.sessions.map((s: { status: string }) => s.status).sort()).toEqual(["inserted", "rejected"]);
    expect(res.json.events.map((e: { status: string }) => e.status).sort()).toEqual(["inserted", "rejected"]);
  });

  it("rejects malformed JSON", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const res = await api(env, "POST", "/v1/sync", { token, body: "{not json" });
    expect(res.status).toBe(400);
  });

  it("rejects unauthorized sync", async () => {
    const env = createEnv();
    const res = await api(env, "POST", "/v1/sync", { json: { sessions: [] } });
    expect(res.status).toBe(401);
  });
});
