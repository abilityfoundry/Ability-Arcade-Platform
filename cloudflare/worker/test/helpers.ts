import type { Env } from "../src/constants";
import * as jose from "jose";
import { handleRequest } from "../src/index";

export const PROJECT_ID = "xogo-test";
export const SESSION_SECRET = "unit-test-session-secret-32bytes!";

interface R2Entry {
  body: string;
  etag: string;
}

export class MemoryR2 {
  private store = new Map<string, R2Entry>();
  private n = 0;

  async get(key: string): Promise<R2ObjectBody | null> {
    const entry = this.store.get(key);
    if (!entry) return null;
    const text = entry.body;
    return {
      etag: entry.etag,
      text: async () => text,
    } as R2ObjectBody;
  }

  async put(key: string, value: R2PutValue): Promise<R2Object> {
    const body = typeof value === "string" ? value : await new Response(value as BodyInit).text();
    const etag = `"${++this.n}"`;
    this.store.set(key, { body, etag });
    return { etag } as R2Object;
  }

  has(key: string): boolean {
    return this.store.has(key);
  }

  raw(key: string): string | undefined {
    return this.store.get(key)?.body;
  }
}

type PlayerRow = {
  player_id: string;
  created_at: string;
  last_seen_at: string;
  last_platform: string | null;
  last_game: string | null;
};

type SessionRow = {
  session_id: string;
  player_id: string;
  game: string;
  platform: string;
  started_at: string;
  ended_at: string | null;
  duration_sec: number | null;
  start_level: number | null;
  end_level: number | null;
  result: string | null;
  app_version: string | null;
  schema_version: number;
  received_at: string;
  updated_at: string;
};

type EventRow = {
  event_id: string;
  player_id: string;
  session_id: string;
  timestamp: string;
  game: string;
  platform: string;
  event_type: string;
  level: number | null;
  schema_version: number;
  payload_json: string;
  duration_sec: number | null;
  attempts: number | null;
  score: number | null;
  distance: number | null;
  received_at: string;
};

export class MemoryD1 {
  players = new Map<string, PlayerRow>();
  sessions = new Map<string, SessionRow>();
  events = new Map<string, EventRow>();

  prepare(sql: string): D1PreparedStatement {
    return new MemoryStatement(this, sql) as unknown as D1PreparedStatement;
  }
}

class MemoryStatement {
  private args: unknown[] = [];

  constructor(
    private readonly db: MemoryD1,
    private readonly sql: string
  ) {}

  bind(...args: unknown[]): this {
    this.args = args;
    return this;
  }

  async first<T = unknown>(): Promise<T | null> {
    const rows = this.execute();
    return (rows[0] as T) ?? null;
  }

  async all<T = unknown>(): Promise<D1Result<T>> {
    return { results: this.execute() as T[], success: true } as D1Result<T>;
  }

  async run(): Promise<D1Result> {
    this.execute();
    return { success: true } as D1Result;
  }

  private execute(): unknown[] {
    const sql = this.sql.replace(/\s+/g, " ").trim();
    const a = this.args;

    if (sql.startsWith("INSERT INTO players")) {
      const playerId = String(a[0]);
      const created = String(a[1]);
      const seen = String(a[2]);
      const platform = (a[3] as string | null) ?? null;
      const game = (a[4] as string | null) ?? null;
      const existing = this.db.players.get(playerId);
      if (!existing) {
        this.db.players.set(playerId, {
          player_id: playerId,
          created_at: created,
          last_seen_at: seen,
          last_platform: platform,
          last_game: game,
        });
      } else {
        existing.last_seen_at = seen;
        if (platform) existing.last_platform = platform;
        if (game) existing.last_game = game;
      }
      return [];
    }

    if (sql.startsWith("SELECT session_id, player_id, started_at")) {
      const row = this.db.sessions.get(String(a[0]));
      return row ? [row] : [];
    }

    if (sql.startsWith("INSERT INTO sessions")) {
      const row: SessionRow = {
        session_id: String(a[0]),
        player_id: String(a[1]),
        game: String(a[2]),
        platform: String(a[3]),
        started_at: String(a[4]),
        ended_at: (a[5] as string | null) ?? null,
        duration_sec: (a[6] as number | null) ?? null,
        start_level: (a[7] as number | null) ?? null,
        end_level: (a[8] as number | null) ?? null,
        result: (a[9] as string | null) ?? null,
        app_version: (a[10] as string | null) ?? null,
        schema_version: Number(a[11]),
        received_at: String(a[12]),
        updated_at: String(a[13]),
      };
      this.db.sessions.set(row.session_id, row);
      return [];
    }

    if (sql.startsWith("UPDATE sessions SET")) {
      const sessionId = String(a[11]);
      const playerId = String(a[12]);
      const row = this.db.sessions.get(sessionId);
      if (!row || row.player_id !== playerId) return [];
      row.game = String(a[0]);
      row.platform = String(a[1]);
      row.started_at = String(a[2]);
      row.ended_at = (a[3] as string | null) ?? null;
      row.duration_sec = (a[4] as number | null) ?? null;
      row.start_level = (a[5] as number | null) ?? null;
      row.end_level = (a[6] as number | null) ?? null;
      row.result = (a[7] as string | null) ?? null;
      row.app_version = (a[8] as string | null) ?? null;
      row.schema_version = Number(a[9]);
      row.updated_at = String(a[10]);
      return [];
    }

    if (sql.startsWith("SELECT session_id, player_id FROM sessions")) {
      const row = this.db.sessions.get(String(a[0]));
      return row ? [{ session_id: row.session_id, player_id: row.player_id }] : [];
    }

    if (sql.startsWith("SELECT event_id, player_id FROM gameplay_events")) {
      const row = this.db.events.get(String(a[0]));
      return row ? [{ event_id: row.event_id, player_id: row.player_id }] : [];
    }

    if (sql.startsWith("INSERT INTO gameplay_events")) {
      const row: EventRow = {
        event_id: String(a[0]),
        player_id: String(a[1]),
        session_id: String(a[2]),
        timestamp: String(a[3]),
        game: String(a[4]),
        platform: String(a[5]),
        event_type: String(a[6]),
        level: (a[7] as number | null) ?? null,
        schema_version: Number(a[8]),
        payload_json: String(a[9]),
        duration_sec: (a[10] as number | null) ?? null,
        attempts: (a[11] as number | null) ?? null,
        score: (a[12] as number | null) ?? null,
        distance: (a[13] as number | null) ?? null,
        received_at: String(a[14]),
      };
      this.db.events.set(row.event_id, row);
      return [];
    }

    if (sql.startsWith("SELECT session_id, player_id, game, platform, started_at, ended_at, duration_sec")) {
      const playerId = String(a[0]);
      const limit = Number(a[1] ?? 50);
      return [...this.db.sessions.values()]
        .filter((s) => s.player_id === playerId)
        .sort((x, y) => y.started_at.localeCompare(x.started_at))
        .slice(0, limit);
    }

    if (sql.startsWith("SELECT event_id, player_id, session_id")) {
      const playerId = String(a[0]);
      const limit = Number(a[1] ?? 100);
      return [...this.db.events.values()]
        .filter((e) => e.player_id === playerId)
        .sort((x, y) => y.timestamp.localeCompare(x.timestamp))
        .slice(0, limit);
    }

    if (sql.startsWith("SELECT player_id, created_at, last_seen_at")) {
      const row = this.db.players.get(String(a[0]));
      return row ? [row] : [];
    }

    if (sql.includes("AS session_count")) {
      const playerId = String(a[0]);
      const sessions = [...this.db.sessions.values()].filter((s) => s.player_id === playerId);
      const events = [...this.db.events.values()].filter((e) => e.player_id === playerId);
      return [
        {
          session_count: sessions.length,
          event_count: events.length,
          open_session_count: sessions.filter((s) => s.ended_at === null).length,
        },
      ];
    }

    if (sql.startsWith("SELECT session_id, game, platform, started_at, ended_at FROM sessions")) {
      const playerId = String(a[0]);
      const rows = [...this.db.sessions.values()]
        .filter((s) => s.player_id === playerId)
        .sort((x, y) => y.started_at.localeCompare(x.started_at));
      return rows.slice(0, 1);
    }

    throw new Error(`Unhandled SQL in MemoryD1: ${sql}`);
  }
}

export function sampleSave(playerId: string, updatedAt: string, extra?: Record<string, unknown>) {
  return {
    schemaVersion: 1,
    playerId,
    createdAt: updatedAt,
    updatedAt,
    lastPlayedAt: updatedAt,
    lastPlatform: "vr",
    lastGame: "monster_mash",
    xogold: 3,
    unlockedItemIds: [] as string[],
    games: {
      monsterMash: { currentLevel: 1 },
      musicCafe: { currentLevel: 0, levelVariant: 0 },
      cloudyGarden: { currentLevel: 0 },
    },
    settings: { locale: "en", ttsOn: true, arMode: false, desaturated: false, contrastEnhanced: false },
    inputCalibration: { mode: "", holdTime: 0, tapDuration: 0, canHold: true, primaryPath: "" },
    ...extra,
  };
}

export function sampleSession(playerId: string, sessionId: string, ended = false) {
  return {
    sessionId,
    playerId,
    game: "monster_mash",
    platform: "vr",
    startedAt: "2026-09-16T10:00:00.000Z",
    endedAt: ended ? "2026-09-16T10:05:00.000Z" : "",
    durationSec: ended ? 300 : 0,
    hasDuration: ended,
    startLevel: 1,
    hasStartLevel: true,
    endLevel: ended ? 1 : 0,
    hasEndLevel: ended,
    result: ended ? "ended" : "",
    schemaVersion: 1,
    appVersion: "0.1.0",
  };
}

export function sampleEvent(playerId: string, sessionId: string, eventId: string, type = "session_started") {
  return {
    eventId,
    playerId,
    sessionId,
    timestamp: "2026-09-16T10:00:00.000Z",
    game: "monster_mash",
    platform: "vr",
    eventType: type,
    level: 1,
    hasLevel: true,
    payloadJson: JSON.stringify({ startLevel: 1, hasStartLevel: true }),
    schemaVersion: 1,
  };
}

let keys: { privateKey: CryptoKey; getKey: jose.JWTVerifyGetKey } | null = null;

export async function testKeys() {
  if (keys) return keys;
  const pair = await jose.generateKeyPair("RS256");
  const jwk = await jose.exportJWK(pair.publicKey);
  jwk.kid = "test-kid";
  jwk.use = "sig";
  jwk.alg = "RS256";
  keys = {
    privateKey: pair.privateKey,
    getKey: jose.createLocalJWKSet({ keys: [jwk] }),
  };
  return keys;
}

export async function firebaseToken(
  sub: string,
  options: { iss?: string; aud?: string; expPast?: boolean; extra?: Record<string, unknown> } = {}
): Promise<string> {
  const { privateKey } = await testKeys();
  const now = Math.floor(Date.now() / 1000);
  const jwt = new jose.SignJWT({ ...options.extra })
    .setProtectedHeader({ alg: "RS256", kid: "test-kid" })
    .setSubject(sub)
    .setIssuer(options.iss ?? `https://securetoken.google.com/${PROJECT_ID}`)
    .setAudience(options.aud ?? PROJECT_ID)
    .setIssuedAt(now)
    .setExpirationTime(options.expPast ? now - 120 : now + 3600);
  return jwt.sign(privateKey);
}

export async function tokenWithOtherKey(sub: string): Promise<string> {
  const other = await jose.generateKeyPair("RS256");
  return new jose.SignJWT({})
    .setProtectedHeader({ alg: "RS256", kid: "test-kid" })
    .setSubject(sub)
    .setIssuer(`https://securetoken.google.com/${PROJECT_ID}`)
    .setAudience(PROJECT_ID)
    .setIssuedAt()
    .setExpirationTime("1h")
    .sign(other.privateKey);
}

export function createEnv(): Env & { SAVES: MemoryR2; DB: MemoryD1 } {
  return {
    SAVES: new MemoryR2() as unknown as R2Bucket & MemoryR2,
    DB: new MemoryD1() as unknown as D1Database & MemoryD1,
    FIREBASE_PROJECT_ID: PROJECT_ID,
    SESSION_SECRET,
    ALLOWED_ORIGINS: "http://localhost:8888",
  } as Env & { SAVES: MemoryR2; DB: MemoryD1 };
}

export async function api(
  env: Env,
  method: string,
  path: string,
  options: { token?: string; cookie?: string; body?: unknown; json?: unknown } = {}
): Promise<{ status: number; json: any; headers: Headers }> {
  const { getKey } = await testKeys();
  const headers: Record<string, string> = { "Content-Type": "application/json" };
  if (options.token) headers.Authorization = `Bearer ${options.token}`;
  if (options.cookie) headers.Cookie = options.cookie;
  const request = new Request(`https://example.com${path}`, {
    method,
    headers,
    body: options.json !== undefined ? JSON.stringify(options.json) : options.body,
  });
  const response = await handleRequest(request, env, getKey);
  const text = await response.text();
  let parsed: any = null;
  try {
    parsed = text ? JSON.parse(text) : null;
  } catch {
    parsed = text;
  }
  return { status: response.status, json: parsed, headers: response.headers };
}
