import { describe, expect, it } from "vitest";
import {
  api,
  createEnv,
  firebaseToken,
  mockGoogleAuthDeps,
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
  it("accepts a valid Firebase token and resolves an internal playerId", async () => {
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
    const playerId = res.json.playerId as string;
    expect(playerId).toBeTruthy();
    expect(playerId).not.toBe(PLAYER);
    const setCookie = res.headers.get("Set-Cookie") || "";
    expect(setCookie).toContain(COOKIE_NAME);
    expect(setCookie.toLowerCase()).toContain("httponly");
    expect(setCookie).toContain("Max-Age=3600");
    expect(setCookie.toLowerCase()).toContain("samesite=none");
    expect(setCookie.toLowerCase()).toContain("secure");

    const cookie = setCookie.split(";")[0];
    const me = await api(env, "GET", "/v1/me/summary", { cookie });
    expect(me.status).toBe(200);
    expect(me.json.playerId).toBe(playerId);

    const save = await api(env, "GET", "/v1/me/save", { cookie });
    expect(save.status).not.toBe(401);
    expect(save.status).toBe(200);
    expect(save.json.playerId).toBe(playerId);
    expect(save.json.save).toBeNull();

    const put = await api(env, "PUT", "/v1/save", {
      cookie,
      json: sampleSave(playerId, "2026-09-17T05:00:00.000Z", { xogold: 2, lastPlatform: "webgl" }),
    });
    expect(put.status).toBe(200);
    expect(put.json.status).toBe("created");

    const again = await api(env, "GET", "/v1/me/save", { cookie });
    expect(again.status).toBe(200);
    expect(again.json.playerId).toBe(playerId);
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

  it("accepts schemaVersion 2 saves", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const res = await api(env, "PUT", "/v1/save", {
      token,
      json: sampleSave(PLAYER, "2026-09-16T10:00:00.000Z", { schemaVersion: 2, xogold: 4 }),
    });
    expect(res.status).toBe(200);
    expect(res.json.status).toBe("created");
    const got = await api(env, "GET", "/v1/save", { token });
    expect(got.json.save.schemaVersion).toBe(2);
    expect(got.json.save.xogold).toBe(4);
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


describe("firebase uid to internal player id", () => {
  it("maps the same Firebase UID to a stable internal playerId", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const first = await api(env, "POST", "/v1/auth/session", { json: { idToken: token } });
    expect(first.status).toBe(200);
    const playerId = first.json.playerId as string;
    expect(playerId).not.toBe(PLAYER);

    const second = await api(env, "POST", "/v1/auth/session", { json: { idToken: token } });
    expect(second.status).toBe(200);
    expect(second.json.playerId).toBe(playerId);
  });

  it("migrates legacy Firebase-UID keyed player rows on first resolve", async () => {
    const env = createEnv();
    // Seed legacy D1/R2 keyed by Firebase UID
    const now = "2026-09-17T04:00:00.000Z";
    await env.DB.prepare(
      `INSERT INTO players (player_id, created_at, last_seen_at, last_platform, last_game)
       VALUES (?, ?, ?, ?, ?)`
    )
      .bind(PLAYER, now, now, "vr", "monster_mash")
      .run();
    await env.SAVES.put(`players/${PLAYER}/save.json`, JSON.stringify(sampleSave(PLAYER, now, { xogold: 7 })));

    const token = await firebaseToken(PLAYER);
    const res = await api(env, "POST", "/v1/auth/session", { json: { idToken: token } });
    expect(res.status).toBe(200);
    const playerId = res.json.playerId as string;
    expect(playerId).not.toBe(PLAYER);

    const me = await api(env, "GET", "/v1/me/save", {
      cookie: (res.headers.get("Set-Cookie") || "").split(";")[0],
    });
    expect(me.status).toBe(200);
    expect(me.json.playerId).toBe(playerId);
    expect(me.json.save.xogold).toBe(7);
    expect(me.json.save.playerId).toBe(playerId);
    // Legacy R2 object retained
    expect(env.SAVES.has(`players/${PLAYER}/save.json`)).toBe(true);
    expect(env.SAVES.has(`players/${playerId}/save.json`)).toBe(true);
  });

  it("converges on one playerId when two requests race to resolve the same new Firebase UID", async () => {
    const env = createEnv();
    const token = await firebaseToken(PLAYER);
    const [a, b] = await Promise.all([
      api(env, "POST", "/v1/auth/session", { json: { idToken: token } }),
      api(env, "POST", "/v1/auth/session", { json: { idToken: token } }),
    ]);
    expect(a.status).toBe(200);
    expect(b.status).toBe(200);
    expect(a.json.playerId).toBe(b.json.playerId);
    expect((env.DB as any).authIdentities.size).toBe(1);
    expect((env.DB as any).players.size).toBe(1);
  });
});

describe("firebase uid to internal caretaker id", () => {
  const CARETAKER = "firebase-caretaker-uid-1";

  it("maps the same Firebase UID to a stable internal caretakerId, distinct from any playerId", async () => {
    const env = createEnv();
    const token = await firebaseToken(CARETAKER);
    const first = await api(env, "POST", "/v1/caretaker/auth/session", { json: { idToken: token } });
    expect(first.status).toBe(200);
    const caretakerId = first.json.caretakerId as string;
    expect(caretakerId).not.toBe(CARETAKER);

    const second = await api(env, "POST", "/v1/caretaker/auth/session", { json: { idToken: token } });
    expect(second.status).toBe(200);
    expect(second.json.caretakerId).toBe(caretakerId);

    // Caretaker session cookie must not be the same cookie as a player session.
    const setCookie = first.headers.get("Set-Cookie") || "";
    expect(setCookie).toContain("xogo_caretaker_session=");
    expect(setCookie).not.toContain("xogo_session=");
  });

  it("resolves a Player and a Caretaker signed in with the same Firebase UID to different internal ids", async () => {
    const env = createEnv();
    const uid = "firebase-shared-uid-1";
    const playerToken = await firebaseToken(uid);
    const caretakerToken = await firebaseToken(uid);

    const playerRes = await api(env, "POST", "/v1/auth/session", { json: { idToken: playerToken } });
    const caretakerRes = await api(env, "POST", "/v1/caretaker/auth/session", {
      json: { idToken: caretakerToken },
    });

    expect(playerRes.status).toBe(200);
    expect(caretakerRes.status).toBe(200);
    expect(playerRes.json.playerId).not.toBe(caretakerRes.json.caretakerId);
  });

  it("converges on one caretakerId when two requests race to resolve the same new Firebase UID", async () => {
    const env = createEnv();
    const token = await firebaseToken(CARETAKER);
    const [a, b] = await Promise.all([
      api(env, "POST", "/v1/caretaker/auth/session", { json: { idToken: token } }),
      api(env, "POST", "/v1/caretaker/auth/session", { json: { idToken: token } }),
    ]);
    expect(a.status).toBe(200);
    expect(b.status).toBe(200);
    expect(a.json.caretakerId).toBe(b.json.caretakerId);
    expect((env.DB as any).caretakerAuthIdentities.size).toBe(1);
    expect((env.DB as any).caretakers.size).toBe(1);
  });
});

describe("POST /v1/caretaker/player-requests", () => {
  const PLAYER_EMAIL = "player@example.com";

  async function signInCaretaker(env: any, uid: string) {
    const token = await firebaseToken(uid);
    const res = await api(env, "POST", "/v1/caretaker/auth/session", { json: { idToken: token } });
    return {
      caretakerId: res.json.caretakerId as string,
      cookie: (res.headers.get("Set-Cookie") || "").split(";")[0],
    };
  }

  async function signInPlayer(env: any, uid: string) {
    const token = await firebaseToken(uid);
    const res = await api(env, "POST", "/v1/auth/session", { json: { idToken: token } });
    return {
      playerId: res.json.playerId as string,
      cookie: (res.headers.get("Set-Cookie") || "").split(";")[0],
    };
  }

  it("creates a pending request when the Caretaker is authenticated and the Player already has an account", async () => {
    const env = createEnv();
    const { cookie: caretakerCookie } = await signInCaretaker(env, "firebase-caretaker-x");
    const { playerId } = await signInPlayer(env, "firebase-player-x");
    const googleAuthDeps = mockGoogleAuthDeps({ [PLAYER_EMAIL]: "firebase-player-x" });

    const res = await api(env, "POST", "/v1/caretaker/player-requests", {
      cookie: caretakerCookie,
      json: { email: PLAYER_EMAIL },
      googleAuthDeps,
    });

    expect(res.status).toBe(201);
    expect(res.json.status).toBe("pending");
    expect(typeof res.json.requestId).toBe("string");

    const row = [...(env.DB as any).caretakerPlayerRequests.values()][0];
    expect(row.player_id).toBe(playerId);
    expect(row.status).toBe("pending");
    // Never the raw Firebase UID or email in the stored relationship.
    expect(row.player_id).not.toBe("firebase-player-x");
  });

  it("rejects an unauthenticated caller (no Caretaker session cookie)", async () => {
    const env = createEnv();
    const googleAuthDeps = mockGoogleAuthDeps({ [PLAYER_EMAIL]: "firebase-player-x" });
    const res = await api(env, "POST", "/v1/caretaker/player-requests", {
      json: { email: PLAYER_EMAIL },
      googleAuthDeps,
    });
    expect(res.status).toBe(401);
  });

  it("rejects a Player session cookie (wrong session type)", async () => {
    const env = createEnv();
    const { cookie: playerCookie } = await signInPlayer(env, "firebase-player-x");
    const googleAuthDeps = mockGoogleAuthDeps({ [PLAYER_EMAIL]: "firebase-player-x" });
    const res = await api(env, "POST", "/v1/caretaker/player-requests", {
      cookie: playerCookie,
      json: { email: PLAYER_EMAIL },
      googleAuthDeps,
    });
    expect(res.status).toBe(401);
  });

  it("requires an email in the body", async () => {
    const env = createEnv();
    const { cookie: caretakerCookie } = await signInCaretaker(env, "firebase-caretaker-x");
    const res = await api(env, "POST", "/v1/caretaker/player-requests", {
      cookie: caretakerCookie,
      json: {},
      googleAuthDeps: mockGoogleAuthDeps({}),
    });
    expect(res.status).toBe(400);
  });

  it("rejects with the same message whether the email has no Firebase user or has never signed into Ability Arcade (no enumeration)", async () => {
    const env = createEnv();
    const { cookie: caretakerCookie } = await signInCaretaker(env, "firebase-caretaker-x");

    // Case 1: no Firebase user at all for this email.
    const noSuchUser = await api(env, "POST", "/v1/caretaker/player-requests", {
      cookie: caretakerCookie,
      json: { email: "nobody@example.com" },
      googleAuthDeps: mockGoogleAuthDeps({}),
    });

    // Case 2: Firebase user exists, but has never signed into Ability Arcade
    // (no auth_identities row -> no player_id yet).
    const neverSignedIn = await api(env, "POST", "/v1/caretaker/player-requests", {
      cookie: caretakerCookie,
      json: { email: "exists-but-never-signed-in@example.com" },
      googleAuthDeps: mockGoogleAuthDeps({
        "exists-but-never-signed-in@example.com": "firebase-uid-never-used",
      }),
    });

    expect(noSuchUser.status).toBe(400);
    expect(neverSignedIn.status).toBe(400);
    expect(noSuchUser.json.message).toBe(neverSignedIn.json.message);
  });

  it("rejects when the Caretaker is already linked to this Player", async () => {
    const env = createEnv();
    const { caretakerId, cookie: caretakerCookie } = await signInCaretaker(env, "firebase-caretaker-x");
    const { playerId } = await signInPlayer(env, "firebase-player-x");
    await env.DB.prepare(
      `INSERT INTO caretaker_player_bindings (caretaker_id, player_id, created_at) VALUES (?, ?, ?)`
    )
      .bind(caretakerId, playerId, new Date().toISOString())
      .run();

    const res = await api(env, "POST", "/v1/caretaker/player-requests", {
      cookie: caretakerCookie,
      json: { email: PLAYER_EMAIL },
      googleAuthDeps: mockGoogleAuthDeps({ [PLAYER_EMAIL]: "firebase-player-x" }),
    });
    expect(res.status).toBe(400);
    expect((env.DB as any).caretakerPlayerRequests.size).toBe(0);
  });

  it("returns the existing pending request instead of creating a duplicate", async () => {
    const env = createEnv();
    const { cookie: caretakerCookie } = await signInCaretaker(env, "firebase-caretaker-x");
    await signInPlayer(env, "firebase-player-x");
    const googleAuthDeps = mockGoogleAuthDeps({ [PLAYER_EMAIL]: "firebase-player-x" });

    const first = await api(env, "POST", "/v1/caretaker/player-requests", {
      cookie: caretakerCookie,
      json: { email: PLAYER_EMAIL },
      googleAuthDeps,
    });
    const second = await api(env, "POST", "/v1/caretaker/player-requests", {
      cookie: caretakerCookie,
      json: { email: PLAYER_EMAIL },
      googleAuthDeps,
    });

    expect(first.status).toBe(201);
    expect(second.status).toBe(200);
    expect(second.json.requestId).toBe(first.json.requestId);
    expect((env.DB as any).caretakerPlayerRequests.size).toBe(1);
  });

  it("converges on one request when two requests race to create the same pending pair", async () => {
    const env = createEnv();
    const { cookie: caretakerCookie } = await signInCaretaker(env, "firebase-caretaker-x");
    await signInPlayer(env, "firebase-player-x");
    const googleAuthDeps = mockGoogleAuthDeps({ [PLAYER_EMAIL]: "firebase-player-x" });

    const [a, b] = await Promise.all([
      api(env, "POST", "/v1/caretaker/player-requests", {
        cookie: caretakerCookie,
        json: { email: PLAYER_EMAIL },
        googleAuthDeps,
      }),
      api(env, "POST", "/v1/caretaker/player-requests", {
        cookie: caretakerCookie,
        json: { email: PLAYER_EMAIL },
        googleAuthDeps,
      }),
    ]);

    expect(a.json.requestId).toBe(b.json.requestId);
    expect((env.DB as any).caretakerPlayerRequests.size).toBe(1);
  });
});

describe("caretaker/player relationship API", () => {
  async function signInCaretaker(env: any, uid: string) {
    const token = await firebaseToken(uid);
    const res = await api(env, "POST", "/v1/caretaker/auth/session", { json: { idToken: token } });
    return {
      caretakerId: res.json.caretakerId as string,
      cookie: (res.headers.get("Set-Cookie") || "").split(";")[0],
    };
  }

  async function signInPlayer(env: any, uid: string) {
    const token = await firebaseToken(uid);
    const res = await api(env, "POST", "/v1/auth/session", { json: { idToken: token } });
    return {
      playerId: res.json.playerId as string,
      cookie: (res.headers.get("Set-Cookie") || "").split(";")[0],
    };
  }

  /** Creates a pending request from `caretakerCookie` to the player behind `playerUid`/`email`. */
  async function createRequest(env: any, caretakerCookie: string, email: string, playerUid: string) {
    const res = await api(env, "POST", "/v1/caretaker/player-requests", {
      cookie: caretakerCookie,
      json: { email },
      googleAuthDeps: mockGoogleAuthDeps({ [email]: playerUid }),
    });
    expect(res.status).toBe(201);
    return res.json.requestId as string;
  }

  async function setup(env: any) {
    const caretakerA = await signInCaretaker(env, "firebase-caretaker-a");
    const caretakerB = await signInCaretaker(env, "firebase-caretaker-b");
    const playerA = await signInPlayer(env, "firebase-player-a");
    const playerB = await signInPlayer(env, "firebase-player-b");
    return { caretakerA, caretakerB, playerA, playerB };
  }

  // ---- happy paths ----------------------------------------------------

  it("happy path: create -> list -> approve -> binding exists -> appears in caretaker's player list", async () => {
    const env = createEnv();
    const { caretakerA, playerA } = await setup(env);
    const requestId = await createRequest(env, caretakerA.cookie, "a@example.com", "firebase-player-a");

    const list = await api(env, "GET", "/v1/me/caretaker-requests", { cookie: playerA.cookie });
    expect(list.status).toBe(200);
    expect(list.json.requests).toHaveLength(1);
    expect(list.json.requests[0].requestId).toBe(requestId);
    expect(list.json.requests[0].caretaker.caretakerId).toBe(caretakerA.caretakerId);

    const approve = await api(env, "POST", `/v1/me/caretaker-requests/${requestId}/approve`, {
      cookie: playerA.cookie,
    });
    expect(approve.status).toBe(200);
    expect(approve.json.status).toBe("approved");

    const players = await api(env, "GET", "/v1/caretaker/players", { cookie: caretakerA.cookie });
    expect(players.status).toBe(200);
    expect(players.json.players).toHaveLength(1);
    expect(players.json.players[0].playerId ?? players.json.players[0].player_id).toBe(playerA.playerId);

    // Approved request no longer shows in the pending inbox.
    const listAfter = await api(env, "GET", "/v1/me/caretaker-requests", { cookie: playerA.cookie });
    expect(listAfter.json.requests).toHaveLength(0);
  });

  it("happy path: reject -> no binding created", async () => {
    const env = createEnv();
    const { caretakerA, playerA } = await setup(env);
    const requestId = await createRequest(env, caretakerA.cookie, "a@example.com", "firebase-player-a");

    const reject = await api(env, "POST", `/v1/me/caretaker-requests/${requestId}/reject`, {
      cookie: playerA.cookie,
    });
    expect(reject.status).toBe(200);
    expect(reject.json.status).toBe("rejected");
    expect((env.DB as any).caretakerPlayerBindings.size).toBe(0);

    const players = await api(env, "GET", "/v1/caretaker/players", { cookie: caretakerA.cookie });
    expect(players.json.players).toHaveLength(0);
  });

  it("happy path: cancel -> no binding created", async () => {
    const env = createEnv();
    const { caretakerA, playerA } = await setup(env);
    const requestId = await createRequest(env, caretakerA.cookie, "a@example.com", "firebase-player-a");

    const cancel = await api(env, "POST", `/v1/caretaker/player-requests/${requestId}/cancel`, {
      cookie: caretakerA.cookie,
    });
    expect(cancel.status).toBe(200);
    expect(cancel.json.status).toBe("cancelled");
    expect((env.DB as any).caretakerPlayerBindings.size).toBe(0);
  });

  it("happy path: caretaker removes binding -> binding disappears; Player account/save untouched", async () => {
    const env = createEnv();
    const { caretakerA, playerA } = await setup(env);
    const requestId = await createRequest(env, caretakerA.cookie, "a@example.com", "firebase-player-a");
    await api(env, "POST", `/v1/me/caretaker-requests/${requestId}/approve`, { cookie: playerA.cookie });
    expect((env.DB as any).caretakerPlayerBindings.size).toBe(1);

    const del = await api(env, "DELETE", `/v1/caretaker/players/${playerA.playerId}`, {
      cookie: caretakerA.cookie,
    });
    expect(del.status).toBe(200);
    expect((env.DB as any).caretakerPlayerBindings.size).toBe(0);

    // Player itself (account row) is untouched — case 12.
    expect((env.DB as any).players.has(playerA.playerId)).toBe(true);
  });

  // ---- ownership / cross-account authorization -------------------------

  it("[case 1] Player A cannot read Player B's requests", async () => {
    const env = createEnv();
    const { caretakerA, playerA, playerB } = await setup(env);
    await createRequest(env, caretakerA.cookie, "a@example.com", "firebase-player-a");

    const asB = await api(env, "GET", "/v1/me/caretaker-requests", { cookie: playerB.cookie });
    expect(asB.json.requests).toHaveLength(0);

    const asA = await api(env, "GET", "/v1/me/caretaker-requests", { cookie: playerA.cookie });
    expect(asA.json.requests).toHaveLength(1);
  });

  it("[case 2] Player A cannot approve Player B's request", async () => {
    const env = createEnv();
    const { caretakerA, playerB } = await setup(env);
    const requestId = await createRequest(env, caretakerA.cookie, "a@example.com", "firebase-player-a");

    const res = await api(env, "POST", `/v1/me/caretaker-requests/${requestId}/approve`, {
      cookie: playerB.cookie,
    });
    expect(res.status).toBe(401);
    expect((env.DB as any).caretakerPlayerBindings.size).toBe(0);
  });

  it("[case 3] Player A cannot reject Player B's request", async () => {
    const env = createEnv();
    const { caretakerA, playerB } = await setup(env);
    const requestId = await createRequest(env, caretakerA.cookie, "a@example.com", "firebase-player-a");

    const res = await api(env, "POST", `/v1/me/caretaker-requests/${requestId}/reject`, {
      cookie: playerB.cookie,
    });
    expect(res.status).toBe(401);

    // Request is untouched — still pending, approvable by its real owner.
    const check = (env.DB as any).caretakerPlayerRequests.get(requestId);
    expect(check.status).toBe("pending");
  });

  it("[case 4] Caretaker A cannot cancel Caretaker B's request", async () => {
    const env = createEnv();
    const { caretakerA, caretakerB } = await setup(env);
    const requestId = await createRequest(env, caretakerA.cookie, "a@example.com", "firebase-player-a");

    const res = await api(env, "POST", `/v1/caretaker/player-requests/${requestId}/cancel`, {
      cookie: caretakerB.cookie,
    });
    expect(res.status).toBe(401);
    const check = (env.DB as any).caretakerPlayerRequests.get(requestId);
    expect(check.status).toBe("pending");
  });

  it("[case 5] Caretaker A cannot delete Caretaker B's binding", async () => {
    const env = createEnv();
    const { caretakerA, caretakerB, playerA } = await setup(env);
    const requestId = await createRequest(env, caretakerA.cookie, "a@example.com", "firebase-player-a");
    await api(env, "POST", `/v1/me/caretaker-requests/${requestId}/approve`, { cookie: playerA.cookie });

    const res = await api(env, "DELETE", `/v1/caretaker/players/${playerA.playerId}`, {
      cookie: caretakerB.cookie,
    });
    expect(res.status).toBe(400);
    // Caretaker A's real binding survives.
    expect((env.DB as any).caretakerPlayerBindings.size).toBe(1);
  });

  // ---- state-transition rules -------------------------------------------

  it("[case 6] an already-approved request cannot be approved again", async () => {
    const env = createEnv();
    const { caretakerA, playerA } = await setup(env);
    const requestId = await createRequest(env, caretakerA.cookie, "a@example.com", "firebase-player-a");
    const first = await api(env, "POST", `/v1/me/caretaker-requests/${requestId}/approve`, {
      cookie: playerA.cookie,
    });
    expect(first.status).toBe(200);

    const second = await api(env, "POST", `/v1/me/caretaker-requests/${requestId}/approve`, {
      cookie: playerA.cookie,
    });
    expect(second.status).toBe(400);
    expect((env.DB as any).caretakerPlayerBindings.size).toBe(1);
  });

  it("[case 7] an already-rejected request cannot be approved or rejected again", async () => {
    const env = createEnv();
    const { caretakerA, playerA } = await setup(env);
    const requestId = await createRequest(env, caretakerA.cookie, "a@example.com", "firebase-player-a");
    await api(env, "POST", `/v1/me/caretaker-requests/${requestId}/reject`, { cookie: playerA.cookie });

    const approveAfter = await api(env, "POST", `/v1/me/caretaker-requests/${requestId}/approve`, {
      cookie: playerA.cookie,
    });
    expect(approveAfter.status).toBe(400);
    const rejectAgain = await api(env, "POST", `/v1/me/caretaker-requests/${requestId}/reject`, {
      cookie: playerA.cookie,
    });
    expect(rejectAgain.status).toBe(400);
    expect((env.DB as any).caretakerPlayerBindings.size).toBe(0);
  });

  it("[case 8] an already-cancelled request cannot be approved or rejected", async () => {
    const env = createEnv();
    const { caretakerA, playerA } = await setup(env);
    const requestId = await createRequest(env, caretakerA.cookie, "a@example.com", "firebase-player-a");
    await api(env, "POST", `/v1/caretaker/player-requests/${requestId}/cancel`, { cookie: caretakerA.cookie });

    const approveAfter = await api(env, "POST", `/v1/me/caretaker-requests/${requestId}/approve`, {
      cookie: playerA.cookie,
    });
    expect(approveAfter.status).toBe(400);
    const rejectAfter = await api(env, "POST", `/v1/me/caretaker-requests/${requestId}/reject`, {
      cookie: playerA.cookie,
    });
    expect(rejectAfter.status).toBe(400);
    expect((env.DB as any).caretakerPlayerBindings.size).toBe(0);
  });

  // ---- duplicate / concurrency safety at the DB level --------------------

  it("[case 9] duplicate binding creation is prevented (two different requests for the same pair, approved sequentially)", async () => {
    const env = createEnv();
    const { caretakerA, playerA } = await setup(env);

    const requestId1 = await createRequest(env, caretakerA.cookie, "a@example.com", "firebase-player-a");
    await api(env, "POST", `/v1/me/caretaker-requests/${requestId1}/approve`, { cookie: playerA.cookie });

    // A second request for the exact same (already-linked) pair is refused
    // up front by handleCreateCaretakerPlayerRequest's own "already linked" check.
    const secondCreate = await api(env, "POST", "/v1/caretaker/player-requests", {
      cookie: caretakerA.cookie,
      json: { email: "a@example.com" },
      googleAuthDeps: mockGoogleAuthDeps({ "a@example.com": "firebase-player-a" }),
    });
    expect(secondCreate.status).toBe(400);
    expect((env.DB as any).caretakerPlayerBindings.size).toBe(1);
  });

  it("[case 10 / Case A & B from the concurrency review] concurrent/double approval cannot create duplicate bindings", async () => {
    const env = createEnv();
    const { caretakerA, playerA } = await setup(env);

    // Case A: the exact same request approved twice concurrently.
    const requestId = await createRequest(env, caretakerA.cookie, "a@example.com", "firebase-player-a");
    const [a1, a2] = await Promise.all([
      api(env, "POST", `/v1/me/caretaker-requests/${requestId}/approve`, { cookie: playerA.cookie }),
      api(env, "POST", `/v1/me/caretaker-requests/${requestId}/approve`, { cookie: playerA.cookie }),
    ]);
    const successesA = [a1, a2].filter((r) => r.status === 200);
    const failuresA = [a1, a2].filter((r) => r.status !== 200);
    expect(successesA).toHaveLength(1);
    expect(failuresA).toHaveLength(1);
    expect((env.DB as any).caretakerPlayerBindings.size).toBe(1);

    // Case B: two different pending requests for the same (caretaker, player)
    // pair — force this by inserting a second pending row directly (the
    // create endpoint itself would refuse it via the "already linked" check,
    // since a binding already exists after Case A above; this simulates the
    // pair having briefly had two independently-created pending rows).
    const requestId2 = crypto.randomUUID();
    await env.DB.prepare(
      `INSERT INTO caretaker_player_requests (request_id, caretaker_id, player_id, status, created_at) VALUES (?, ?, ?, 'pending', ?)`
    )
      .bind(requestId2, caretakerA.caretakerId, playerA.playerId, new Date().toISOString())
      .run();

    const b1 = await api(env, "POST", `/v1/me/caretaker-requests/${requestId2}/approve`, {
      cookie: playerA.cookie,
    });
    // The request itself transitions to approved (it was genuinely pending)...
    expect(b1.status).toBe(200);
    // ...but the database still has exactly one binding row for this pair —
    // enforced by ON CONFLICT DO NOTHING against the PRIMARY KEY, not a JS check.
    expect((env.DB as any).caretakerPlayerBindings.size).toBe(1);
  });

  // ---- identifier hygiene -------------------------------------------------

  it("[case 11] Firebase UID is never used as the relationship business key", async () => {
    const env = createEnv();
    const { caretakerA, playerA } = await setup(env);
    const requestId = await createRequest(env, caretakerA.cookie, "a@example.com", "firebase-player-a");
    await api(env, "POST", `/v1/me/caretaker-requests/${requestId}/approve`, { cookie: playerA.cookie });

    const binding = [...(env.DB as any).caretakerPlayerBindings.values()][0];
    expect(binding.caretaker_id).not.toBe("firebase-caretaker-a");
    expect(binding.player_id).not.toBe("firebase-player-a");
    expect(binding.caretaker_id).toBe(caretakerA.caretakerId);
    expect(binding.player_id).toBe(playerA.playerId);

    const listRes = await api(env, "GET", "/v1/caretaker/players", { cookie: caretakerA.cookie });
    const body = JSON.stringify(listRes.json);
    expect(body).not.toContain("firebase-player-a");
    expect(body).not.toContain("firebase-caretaker-a");
  });
});

describe("email / display_name", () => {
  it("[1] an existing Player (no email/display_name yet) gets them derived on next login", async () => {
    const env = createEnv();
    const uid = "firebase-existing-player";
    const now = "2026-09-24T00:00:00.000Z";

    // Simulate a pre-migration row: resolved once before email/display_name
    // existed, so both columns are still NULL.
    await env.DB.prepare(
      `INSERT INTO players (player_id, created_at, last_seen_at, last_platform, last_game) VALUES (?, ?, ?, ?, ?)`
    )
      .bind("existing-player-id", now, now, null, null)
      .run();
    await env.DB.prepare(
      `INSERT INTO auth_identities (provider, provider_uid, player_id, created_at) VALUES (?, ?, ?, ?)`
    )
      .bind("firebase", uid, "existing-player-id", now)
      .run();
    expect((env.DB as any).players.get("existing-player-id").email).toBeNull();

    const token = await firebaseToken(uid, { extra: { email: "john.smith@example.com" } });
    const res = await api(env, "POST", "/v1/auth/session", { json: { idToken: token } });

    expect(res.status).toBe(200);
    expect(res.json.playerId).toBe("existing-player-id");
    const row = (env.DB as any).players.get("existing-player-id");
    expect(row.email).toBe("john.smith@example.com");
    expect(row.display_name).toBe("john.smith");
  });

  it("[2] an existing Caretaker (no email/display_name yet) gets them derived on next login", async () => {
    const env = createEnv();
    const uid = "firebase-existing-caretaker";
    const now = "2026-09-24T00:00:00.000Z";

    await env.DB.prepare(
      `INSERT INTO caretakers (caretaker_id, created_at, last_seen_at) VALUES (?, ?, ?)`
    )
      .bind("existing-caretaker-id", now, now)
      .run();
    await env.DB.prepare(
      `INSERT INTO caretaker_auth_identities (provider, provider_uid, caretaker_id, created_at) VALUES (?, ?, ?, ?)`
    )
      .bind("firebase", uid, "existing-caretaker-id", now)
      .run();
    expect((env.DB as any).caretakers.get("existing-caretaker-id").email).toBeNull();

    const token = await firebaseToken(uid, { extra: { email: "alice@example.com" } });
    const res = await api(env, "POST", "/v1/caretaker/auth/session", { json: { idToken: token } });

    expect(res.status).toBe(200);
    expect(res.json.caretakerId).toBe("existing-caretaker-id");
    const row = (env.DB as any).caretakers.get("existing-caretaker-id");
    expect(row.email).toBe("alice@example.com");
    expect(row.display_name).toBe("alice");
  });

  it("[3] a brand-new Player gets display_name from their email on first login", async () => {
    const env = createEnv();
    const token = await firebaseToken("firebase-new-player", { extra: { email: "new.player@example.com" } });
    const res = await api(env, "POST", "/v1/auth/session", { json: { idToken: token } });

    expect(res.status).toBe(200);
    const row = (env.DB as any).players.get(res.json.playerId);
    expect(row.email).toBe("new.player@example.com");
    expect(row.display_name).toBe("new.player");
  });

  it("[4] a brand-new Caretaker gets display_name from their email on first login", async () => {
    const env = createEnv();
    const token = await firebaseToken("firebase-new-caretaker", { extra: { email: "new.caretaker@example.com" } });
    const res = await api(env, "POST", "/v1/caretaker/auth/session", { json: { idToken: token } });

    expect(res.status).toBe(200);
    const row = (env.DB as any).caretakers.get(res.json.caretakerId);
    expect(row.email).toBe("new.caretaker@example.com");
    expect(row.display_name).toBe("new.caretaker");
  });

  it("does not overwrite a display_name the account already has (only email/local-part-default is COALESCEd)", async () => {
    const env = createEnv();
    const uid = "firebase-renamed-player";
    const token1 = await firebaseToken(uid, { extra: { email: "first.email@example.com" } });
    const first = await api(env, "POST", "/v1/auth/session", { json: { idToken: token1 } });
    const playerId = first.json.playerId as string;

    // Simulate the user having edited their display_name after the initial default.
    (env.DB as any).players.get(playerId).display_name = "Custom Name";

    const token2 = await firebaseToken(uid, { extra: { email: "changed.email@example.com" } });
    await api(env, "POST", "/v1/auth/session", { json: { idToken: token2 } });

    const row = (env.DB as any).players.get(playerId);
    // Email still syncs from Firebase...
    expect(row.email).toBe("changed.email@example.com");
    // ...but the user's own display_name edit is preserved.
    expect(row.display_name).toBe("Custom Name");
  });

  it("[5] relationship API responses include email and displayName", async () => {
    const env = createEnv();
    const caretakerToken = await firebaseToken("firebase-caretaker-y", { extra: { email: "carer@example.com" } });
    const caretakerRes = await api(env, "POST", "/v1/caretaker/auth/session", { json: { idToken: caretakerToken } });
    const caretakerCookie = (caretakerRes.headers.get("Set-Cookie") || "").split(";")[0];

    const playerToken = await firebaseToken("firebase-player-y", { extra: { email: "player.y@example.com" } });
    const playerRes = await api(env, "POST", "/v1/auth/session", { json: { idToken: playerToken } });
    const playerCookie = (playerRes.headers.get("Set-Cookie") || "").split(";")[0];
    const playerId = playerRes.json.playerId as string;

    const create = await api(env, "POST", "/v1/caretaker/player-requests", {
      cookie: caretakerCookie,
      json: { email: "player.y@example.com" },
      googleAuthDeps: mockGoogleAuthDeps({ "player.y@example.com": "firebase-player-y" }),
    });
    const requestId = create.json.requestId as string;

    const list = await api(env, "GET", "/v1/me/caretaker-requests", { cookie: playerCookie });
    expect(list.json.requests[0].caretaker.email).toBe("carer@example.com");
    expect(list.json.requests[0].caretaker.displayName).toBe("carer");

    await api(env, "POST", `/v1/me/caretaker-requests/${requestId}/approve`, { cookie: playerCookie });
    const players = await api(env, "GET", "/v1/caretaker/players", { cookie: caretakerCookie });
    expect(players.json.players[0].playerId).toBe(playerId);
    expect(players.json.players[0].email).toBe("player.y@example.com");
    expect(players.json.players[0].displayName).toBe("player.y");
  });

  it("[6] Firebase UID never appears in relationship API responses", async () => {
    const env = createEnv();
    const caretakerUid = "firebase-uid-should-not-leak-caretaker";
    const playerUid = "firebase-uid-should-not-leak-player";
    const caretakerToken = await firebaseToken(caretakerUid, { extra: { email: "carer2@example.com" } });
    const caretakerRes = await api(env, "POST", "/v1/caretaker/auth/session", { json: { idToken: caretakerToken } });
    const caretakerCookie = (caretakerRes.headers.get("Set-Cookie") || "").split(";")[0];

    const playerToken = await firebaseToken(playerUid, { extra: { email: "player.z@example.com" } });
    const playerRes = await api(env, "POST", "/v1/auth/session", { json: { idToken: playerToken } });
    const playerCookie = (playerRes.headers.get("Set-Cookie") || "").split(";")[0];

    const create = await api(env, "POST", "/v1/caretaker/player-requests", {
      cookie: caretakerCookie,
      json: { email: "player.z@example.com" },
      googleAuthDeps: mockGoogleAuthDeps({ "player.z@example.com": playerUid }),
    });
    const requestId = create.json.requestId as string;

    const list = await api(env, "GET", "/v1/me/caretaker-requests", { cookie: playerCookie });
    expect(JSON.stringify(list.json)).not.toContain(caretakerUid);
    expect(JSON.stringify(list.json)).not.toContain(playerUid);

    await api(env, "POST", `/v1/me/caretaker-requests/${requestId}/approve`, { cookie: playerCookie });
    const players = await api(env, "GET", "/v1/caretaker/players", { cookie: caretakerCookie });
    expect(JSON.stringify(players.json)).not.toContain(caretakerUid);
    expect(JSON.stringify(players.json)).not.toContain(playerUid);
  });
});
