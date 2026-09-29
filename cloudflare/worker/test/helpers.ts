import type { Env } from "../src/constants";
import * as jose from "jose";
import { handleRequest } from "../src/index";
import type { GoogleAuthDeps } from "../src/firebaseAdmin";

export const PROJECT_ID = "ability-foundry";
export const SESSION_SECRET = "unit-test-session-secret-32bytes!";

// Throwaway 2048-bit RSA keypair, test fixture only — never used outside
// this test suite, not a real service account. Lets tests exercise the real
// JWT-bearer signing code path in firebaseAdmin.ts without any live network
// or real Google credentials.
export const TEST_SERVICE_ACCOUNT_EMAIL = "test-service-account@ability-foundry.iam.gserviceaccount.com";
export const TEST_SERVICE_ACCOUNT_PRIVATE_KEY_PEM = `-----BEGIN PRIVATE KEY-----
MIIEvQIBADANBgkqhkiG9w0BAQEFAASCBKcwggSjAgEAAoIBAQC1WXF6Xk5VYO7+
ie1TzC2AaDi70wxRkcRS31hN7q+JJ8csUfWiyA8MtztFbnsbjAuy7ZWAq9EJDVri
YHaMEGIrAvFvrmnYLPuz3KszWJK6VzuU954pksRcGfH8/4902bJvolWhseKFc0S8
+TpNZXW5eScGMGB+p2WcpyAmLwTYZzscpRS3nCQze46ckZPRg9CkwH2JoAG0fjbi
BgvZXQ2mT83aKE/YdZ7ba47i8KKrDoLJBjpsHi6kErXvIKEHovQmuf8Rph12Az15
vCulrvL6A7brrYQgeszNIzBx5oAbrQ8OoGIT6/c5MT5hKgnDH4UpKg1y9kktcbym
B215TxkTAgMBAAECggEAEz53EsewI1JCekNTqmlHyNEGeDP4oi1IOo0V10tFWFYe
xh66ZLg7FJvbD86eBLnTQf0BOOLCr2W557zZx5ozeKH60eGdvMFlQlxf1HaJN3nr
Si8OmxXGfYmJStIpvHofe8YrtRll0sh9GlqOK8lg+ToYgIkgrEACQeHgQP0LVBVO
ZAl71TJg221HWlia4HNsexypy1/YiXzQLHGH1H0wigsmszbbyD89Zj+wllwu5i26
Jps2/MlfCFQeiyszcPzHOwPNRDDyjjL5ogFJoHSYUqQ8yUfjZbJFAtDIhjTWRF+D
LBN83ghK3ZZNByvmNm/AXu3XWWf4Zq132MWoB499sQKBgQDq0BgF/ottm69KRMzm
lXbCaCweCpHaIibul6BMTMOYMKkCto2CGv/HhkXWEb/Scx8z969iz56txUcYQjJF
tHnoQcPJAeSMPePxHzJC4qVT8q4ngMdpFCA1/E0eDqp/Df4uE3uuZpVkn99X6s4j
o27at2SDjjAgRG3V8eVeIUQiQwKBgQDFtmegNeansRmraIASXrJ8QzNAXxkzd7bD
bm136jVVKwLGREDuNAbZ+7/RS1+zXS69Lq19vOpC1j/sjNwmWOnCxw1H+F+a27U3
THYnyo6lE0buPcMz2wV5o+EoYeVaSxK1MQKLKos77runNESe09fNe0eGf3pIGhH/
sHOtMthI8QKBgGn+Ownhp/B3OT4OJmvjhfMlcNyyqrnLdsV2nj4y3IvDU1dNLj1P
kKvxGW8THgKSQsCDiqDQ1XDdP0VdBDJg0DKeFRGUECWZ/l2mVlrI0hY90o00XU86
bXvRAsKRnjayC02jL84+sir0261k6V4+9Ng3tmCH+4NlQCs2APJnk8jfAoGBAImj
ilCGNaTYLb6eaUpgknDfd3aAvdKOrLUw0xR//9DiuHO+YFVz8rEeCVNy3ZTIchlR
vYWjVpJhBO9wwHIRw+rNF/nadvQfr/BnUnoxEUzqNp70cEhRWWZtJ/os7LYHPWbW
T6cCXxvB/vFP+dV4NOvfvtNrO32maJFQDbethdSBAoGATjzClRqs/S2PyQ+Qml4L
HHeZrpsYNy2ySNK+DOvVdx+NpsoYMHsX3c05ePMDjgJ/5OlH/60ME1VtOiVPZg35
urYDWxTRDF8WekM/kR3mOXaTAAoKpZZg/bmkSMxwAtJJ5Cu8nl65irV2TOM5H4Q5
Nz12fCegU6PELUCFuiETxmc=
-----END PRIVATE KEY-----`;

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

  async put(key: string, value: Parameters<R2Bucket["put"]>[1]): Promise<R2Object> {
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
  email: string | null;
  display_name: string | null;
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

type AuthIdentityRow = {
  provider: string;
  provider_uid: string;
  player_id: string;
  created_at: string;
};

type CaretakerRow = {
  caretaker_id: string;
  created_at: string;
  last_seen_at: string;
  email: string | null;
  display_name: string | null;
};

type CaretakerAuthIdentityRow = {
  provider: string;
  provider_uid: string;
  caretaker_id: string;
  created_at: string;
};

type CaretakerPlayerBindingRow = {
  caretaker_id: string;
  player_id: string;
  created_at: string;
};

type CaretakerPlayerRequestRow = {
  request_id: string;
  caretaker_id: string;
  player_id: string;
  status: "pending" | "approved" | "rejected" | "cancelled";
  created_at: string;
  responded_at: string | null;
};

export class MemoryD1 {
  players = new Map<string, PlayerRow>();
  sessions = new Map<string, SessionRow>();
  events = new Map<string, EventRow>();
  authIdentities = new Map<string, AuthIdentityRow>();
  caretakers = new Map<string, CaretakerRow>();
  caretakerAuthIdentities = new Map<string, CaretakerAuthIdentityRow>();
  caretakerPlayerBindings = new Map<string, CaretakerPlayerBindingRow>();
  caretakerPlayerRequests = new Map<string, CaretakerPlayerRequestRow>();

  prepare(sql: string): D1PreparedStatement {
    return new MemoryStatement(this, sql) as unknown as D1PreparedStatement;
  }

  /** Simulates D1's atomic batch: rolls every table back if any statement throws. */
  async batch<T = unknown>(statements: D1PreparedStatement[]): Promise<D1Result<T>[]> {
    const snapshot = {
      players: new Map(this.players),
      sessions: new Map(this.sessions),
      events: new Map(this.events),
      authIdentities: new Map(this.authIdentities),
      caretakers: new Map(this.caretakers),
      caretakerAuthIdentities: new Map(this.caretakerAuthIdentities),
      caretakerPlayerBindings: new Map(this.caretakerPlayerBindings),
      caretakerPlayerRequests: new Map(this.caretakerPlayerRequests),
    };
    try {
      const results: D1Result<T>[] = [];
      for (const stmt of statements) {
        results.push((await (stmt as unknown as MemoryStatement).run()) as D1Result<T>);
      }
      return results;
    } catch (err) {
      this.players = snapshot.players;
      this.sessions = snapshot.sessions;
      this.events = snapshot.events;
      this.authIdentities = snapshot.authIdentities;
      this.caretakers = snapshot.caretakers;
      this.caretakerAuthIdentities = snapshot.caretakerAuthIdentities;
      this.caretakerPlayerBindings = snapshot.caretakerPlayerBindings;
      this.caretakerPlayerRequests = snapshot.caretakerPlayerRequests;
      throw err;
    }
  }
}

class MemoryStatement {
  private args: unknown[] = [];
  /** Rows affected by the last execute() — only meaningful for INSERT/UPDATE/DELETE. */
  private changes = 0;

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
    return {
      success: true,
      meta: { changes: this.changes } as unknown as D1Result["meta"],
    } as D1Result;
  }

  private execute(): unknown[] {
    const sql = this.sql.replace(/\s+/g, " ").trim();
    const a = this.args;

    if (sql.startsWith("INSERT INTO players") && sql.includes("DO UPDATE SET")) {
      // d1.ts's sync upsert: (player_id, created_at, last_seen_at, last_platform, last_game).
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
          email: null,
          display_name: null,
        });
      } else {
        existing.last_seen_at = seen;
        if (platform) existing.last_platform = platform;
        if (game) existing.last_game = game;
      }
      return [];
    }

    if (sql.startsWith("INSERT INTO players") && sql.includes("DO NOTHING")) {
      // identity.ts's legacy-migration insert: (player_id, created_at,
      // last_seen_at, last_platform, last_game, email, display_name), all 7 bound.
      const playerId = String(a[0]);
      if (!this.db.players.has(playerId)) {
        this.db.players.set(playerId, {
          player_id: playerId,
          created_at: String(a[1]),
          last_seen_at: String(a[2]),
          last_platform: (a[3] as string | null) ?? null,
          last_game: (a[4] as string | null) ?? null,
          email: (a[5] as string | null) ?? null,
          display_name: (a[6] as string | null) ?? null,
        });
      }
      return [];
    }

    if (sql.startsWith("INSERT INTO players") && sql.includes("VALUES (?, ?, ?, NULL, NULL, ?, ?)")) {
      // identity.ts's fresh-player insert: (player_id, created_at,
      // last_seen_at, NULL, NULL, email, display_name) — only 5 bound params,
      // last_platform/last_game are literal NULL in the SQL.
      const playerId = String(a[0]);
      this.db.players.set(playerId, {
        player_id: playerId,
        created_at: String(a[1]),
        last_seen_at: String(a[2]),
        last_platform: null,
        last_game: null,
        email: (a[3] as string | null) ?? null,
        display_name: (a[4] as string | null) ?? null,
      });
      return [];
    }

    if (sql.startsWith("INSERT INTO players")) {
      // Plain 5-param seed with no ON CONFLICT clause (e.g. a test directly
      // seeding a legacy UID-keyed row): (player_id, created_at,
      // last_seen_at, last_platform, last_game).
      const playerId = String(a[0]);
      this.db.players.set(playerId, {
        player_id: playerId,
        created_at: String(a[1]),
        last_seen_at: String(a[2]),
        last_platform: (a[3] as string | null) ?? null,
        last_game: (a[4] as string | null) ?? null,
        email: null,
        display_name: null,
      });
      return [];
    }

    if (sql.startsWith("UPDATE players SET email = ?, display_name = COALESCE(display_name, ?)")) {
      const playerId = String(a[2]);
      const row = this.db.players.get(playerId);
      if (row) {
        row.email = String(a[0]);
        row.display_name = row.display_name ?? String(a[1]);
        this.changes = 1;
      } else {
        this.changes = 0;
      }
      return [];
    }

    if (sql.startsWith("UPDATE caretakers SET email = ?, display_name = COALESCE(display_name, ?)")) {
      const caretakerId = String(a[2]);
      const row = this.db.caretakers.get(caretakerId);
      if (row) {
        row.email = String(a[0]);
        row.display_name = row.display_name ?? String(a[1]);
        this.changes = 1;
      } else {
        this.changes = 0;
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


    if (sql.startsWith("SELECT player_id FROM auth_identities")) {
      const provider = String(a[0]);
      const uid = String(a[1]);
      const row = this.db.authIdentities.get(`${provider}:${uid}`);
      return row ? [{ player_id: row.player_id }] : [];
    }

    if (sql.startsWith("SELECT player_id FROM players WHERE player_id")) {
      const row = this.db.players.get(String(a[0]));
      return row ? [{ player_id: row.player_id }] : [];
    }

    if (sql.startsWith("SELECT created_at, last_seen_at, last_platform, last_game FROM players")) {
      const row = this.db.players.get(String(a[0]));
      return row
        ? [{
            created_at: row.created_at,
            last_seen_at: row.last_seen_at,
            last_platform: row.last_platform,
            last_game: row.last_game,
          }]
        : [];
    }

    if (sql.startsWith("INSERT INTO auth_identities")) {
      const provider = String(a[0]);
      const uid = String(a[1]);
      const playerId = String(a[2]);
      const created = String(a[3]);
      const key = `${provider}:${uid}`;
      if (this.db.authIdentities.has(key)) {
        // Simulates the real PRIMARY KEY (provider, provider_uid) constraint.
        throw new Error("UNIQUE constraint failed: auth_identities.provider, auth_identities.provider_uid");
      }
      this.db.authIdentities.set(key, {
        provider,
        provider_uid: uid,
        player_id: playerId,
        created_at: created,
      });
      return [];
    }

    if (sql.startsWith("UPDATE sessions SET player_id = ? WHERE player_id = ?")) {
      const next = String(a[0]);
      const prev = String(a[1]);
      for (const row of this.db.sessions.values()) {
        if (row.player_id === prev) row.player_id = next;
      }
      return [];
    }

    if (sql.startsWith("UPDATE gameplay_events SET player_id = ? WHERE player_id = ?")) {
      const next = String(a[0]);
      const prev = String(a[1]);
      for (const row of this.db.events.values()) {
        if (row.player_id === prev) row.player_id = next;
      }
      return [];
    }

    if (sql.startsWith("DELETE FROM players WHERE player_id = ?")) {
      this.db.players.delete(String(a[0]));
      return [];
    }

    if (sql.startsWith("SELECT caretaker_id FROM caretaker_auth_identities")) {
      const provider = String(a[0]);
      const uid = String(a[1]);
      const row = this.db.caretakerAuthIdentities.get(`${provider}:${uid}`);
      return row ? [{ caretaker_id: row.caretaker_id }] : [];
    }

    if (sql.startsWith("INSERT INTO caretakers")) {
      const caretakerId = String(a[0]);
      const created = String(a[1]);
      const seen = String(a[2]);
      this.db.caretakers.set(caretakerId, {
        caretaker_id: caretakerId,
        created_at: created,
        last_seen_at: seen,
        email: (a[3] as string | null) ?? null,
        display_name: (a[4] as string | null) ?? null,
      });
      return [];
    }

    if (sql.startsWith("INSERT INTO caretaker_auth_identities")) {
      const provider = String(a[0]);
      const uid = String(a[1]);
      const caretakerId = String(a[2]);
      const created = String(a[3]);
      const key = `${provider}:${uid}`;
      if (this.db.caretakerAuthIdentities.has(key)) {
        // Simulates the real PRIMARY KEY (provider, provider_uid) constraint.
        throw new Error(
          "UNIQUE constraint failed: caretaker_auth_identities.provider, caretaker_auth_identities.provider_uid"
        );
      }
      this.db.caretakerAuthIdentities.set(key, {
        provider,
        provider_uid: uid,
        caretaker_id: caretakerId,
        created_at: created,
      });
      return [];
    }

    if (sql.startsWith("SELECT 1 FROM caretaker_player_bindings")) {
      const caretakerId = String(a[0]);
      const playerId = String(a[1]);
      const row = this.db.caretakerPlayerBindings.get(`${caretakerId}:${playerId}`);
      return row ? [{ 1: 1 }] : [];
    }

    if (sql.startsWith("INSERT INTO caretaker_player_bindings")) {
      const caretakerId = String(a[0]);
      const playerId = String(a[1]);
      const created = String(a[2]);
      const key = `${caretakerId}:${playerId}`;
      if (this.db.caretakerPlayerBindings.has(key)) {
        // Simulates the real PRIMARY KEY (caretaker_id, player_id) constraint.
        if (sql.includes("ON CONFLICT") && sql.includes("DO NOTHING")) {
          this.changes = 0;
          return [];
        }
        throw new Error("UNIQUE constraint failed: caretaker_player_bindings.caretaker_id, caretaker_player_bindings.player_id");
      }
      this.db.caretakerPlayerBindings.set(key, {
        caretaker_id: caretakerId,
        player_id: playerId,
        created_at: created,
      });
      this.changes = 1;
      return [];
    }

    if (sql.startsWith("DELETE FROM caretaker_player_bindings")) {
      const caretakerId = String(a[0]);
      const playerId = String(a[1]);
      const key = `${caretakerId}:${playerId}`;
      if (this.db.caretakerPlayerBindings.has(key)) {
        this.db.caretakerPlayerBindings.delete(key);
        this.changes = 1;
      } else {
        this.changes = 0;
      }
      return [];
    }

    if (sql.startsWith("SELECT b.player_id, b.created_at AS linked_at")) {
      const caretakerId = String(a[0]);
      return [...this.db.caretakerPlayerBindings.values()]
        .filter((b) => b.caretaker_id === caretakerId)
        .sort((x, y) => y.created_at.localeCompare(x.created_at))
        .map((b) => {
          const player = this.db.players.get(b.player_id);
          return {
            player_id: b.player_id,
            linked_at: b.created_at,
            player_created_at: player?.created_at ?? null,
            last_seen_at: player?.last_seen_at ?? null,
            last_platform: player?.last_platform ?? null,
            last_game: player?.last_game ?? null,
            email: player?.email ?? null,
            display_name: player?.display_name ?? null,
          };
        });
    }

    if (sql.startsWith("SELECT r.request_id, r.status, r.created_at")) {
      const playerId = String(a[0]);
      return [...this.db.caretakerPlayerRequests.values()]
        .filter((r) => r.player_id === playerId && r.status === "pending")
        .sort((x, y) => y.created_at.localeCompare(x.created_at))
        .map((r) => {
          const caretaker = this.db.caretakers.get(r.caretaker_id);
          return {
            request_id: r.request_id,
            status: r.status,
            created_at: r.created_at,
            caretaker_id: r.caretaker_id,
            caretaker_email: caretaker?.email ?? null,
            caretaker_display_name: caretaker?.display_name ?? null,
          };
        });
    }

    if (sql.startsWith("SELECT request_id, caretaker_id, player_id, status, created_at, responded_at")) {
      const requestId = String(a[0]);
      const row = this.db.caretakerPlayerRequests.get(requestId);
      return row ? [row] : [];
    }

    if (sql.startsWith("UPDATE caretaker_player_requests SET status =")) {
      const statusMatch = sql.match(/SET status = '(\w+)'/);
      const newStatus = (statusMatch?.[1] ?? "") as CaretakerPlayerRequestRow["status"];
      const ownerColumn: "caretaker_id" | "player_id" = sql.includes("AND caretaker_id = ?")
        ? "caretaker_id"
        : "player_id";
      const respondedAt = String(a[0]);
      const requestId = String(a[1]);
      const ownerId = String(a[2]);
      const row = this.db.caretakerPlayerRequests.get(requestId);
      if (row && row.status === "pending" && row[ownerColumn] === ownerId) {
        row.status = newStatus;
        row.responded_at = respondedAt;
        this.changes = 1;
      } else {
        this.changes = 0;
      }
      return [];
    }

    if (sql.startsWith("SELECT request_id FROM caretaker_player_requests")) {
      const caretakerId = String(a[0]);
      const playerId = String(a[1]);
      const row = [...this.db.caretakerPlayerRequests.values()].find(
        (r) => r.caretaker_id === caretakerId && r.player_id === playerId && r.status === "pending"
      );
      return row ? [{ request_id: row.request_id }] : [];
    }

    if (sql.startsWith("INSERT INTO caretaker_player_requests")) {
      const requestId = String(a[0]);
      const caretakerId = String(a[1]);
      const playerId = String(a[2]);
      const created = String(a[3]);
      const hasPending = [...this.db.caretakerPlayerRequests.values()].some(
        (r) => r.caretaker_id === caretakerId && r.player_id === playerId && r.status === "pending"
      );
      if (hasPending) {
        // Simulates the real partial UNIQUE index on (caretaker_id, player_id)
        // WHERE status = 'pending'.
        throw new Error(
          "UNIQUE constraint failed: idx_caretaker_player_requests_pending_pair"
        );
      }
      this.db.caretakerPlayerRequests.set(requestId, {
        request_id: requestId,
        caretaker_id: caretakerId,
        player_id: playerId,
        status: "pending",
        created_at: created,
        responded_at: null,
      });
      this.changes = 1;
      return [];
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
    ALLOWED_ORIGINS: "http://localhost:4321",
    FIREBASE_SERVICE_ACCOUNT_EMAIL: TEST_SERVICE_ACCOUNT_EMAIL,
    FIREBASE_SERVICE_ACCOUNT_PRIVATE_KEY: TEST_SERVICE_ACCOUNT_PRIVATE_KEY_PEM,
  } as Env & { SAVES: MemoryR2; DB: MemoryD1 };
}

/**
 * Fakes both Google calls firebaseAdmin.ts makes (the OAuth2 token exchange,
 * then the Identity Toolkit accounts:lookup) so tests never hit the network.
 * The JWT-bearer assertion itself is still really signed/would-be-verified —
 * only the two outbound fetches are stubbed.
 */
export function mockGoogleAuthDeps(emailToUid: Record<string, string>): GoogleAuthDeps {
  return {
    fetchImpl: (async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = typeof input === "string" ? input : input.toString();
      if (url.startsWith("https://oauth2.googleapis.com/token")) {
        return new Response(JSON.stringify({ access_token: "test-access-token" }), {
          status: 200,
          headers: { "Content-Type": "application/json" },
        });
      }
      if (url.includes("identitytoolkit.googleapis.com") && url.includes("accounts:lookup")) {
        const body = JSON.parse(String(init?.body ?? "{}")) as { email?: string[] };
        const email = body.email?.[0] ?? "";
        const uid = emailToUid[email];
        return new Response(JSON.stringify({ users: uid ? [{ localId: uid }] : [] }), {
          status: 200,
          headers: { "Content-Type": "application/json" },
        });
      }
      throw new Error(`mockGoogleAuthDeps: unexpected fetch to ${url}`);
    }) as typeof fetch,
  };
}

export async function api(
  env: Env,
  method: string,
  path: string,
  options: {
    token?: string;
    cookie?: string;
    body?: BodyInit;
    json?: unknown;
    googleAuthDeps?: GoogleAuthDeps;
  } = {}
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
  const response = await handleRequest(request, env, getKey, options.googleAuthDeps);
  const text = await response.text();
  let parsed: any = null;
  try {
    parsed = text ? JSON.parse(text) : null;
  } catch {
    parsed = text;
  }
  return { status: response.status, json: parsed, headers: response.headers };
}
