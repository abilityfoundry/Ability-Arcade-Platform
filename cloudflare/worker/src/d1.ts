import type { Env } from "./constants";
import { helperFields, type ValidatedEvent, type ValidatedSession } from "./validate";

export async function upsertPlayer(
  env: Env,
  playerId: string,
  nowIso: string,
  platform?: string | null,
  game?: string | null
): Promise<void> {
  await env.DB.prepare(
    `INSERT INTO players (player_id, created_at, last_seen_at, last_platform, last_game)
     VALUES (?, ?, ?, ?, ?)
     ON CONFLICT(player_id) DO UPDATE SET
       last_seen_at = excluded.last_seen_at,
       last_platform = COALESCE(excluded.last_platform, players.last_platform),
       last_game = COALESCE(excluded.last_game, players.last_game)`
  )
    .bind(playerId, nowIso, nowIso, platform ?? null, game ?? null)
    .run();
}

export interface SessionIngestResult {
  sessionId: string;
  status: "inserted" | "updated" | "unchanged";
}

export async function upsertSession(
  env: Env,
  playerId: string,
  session: ValidatedSession,
  nowIso: string
): Promise<SessionIngestResult> {
  const existing = await env.DB.prepare(
    `SELECT session_id, player_id, started_at, ended_at, duration_sec, start_level, end_level, result, app_version, schema_version, game, platform
     FROM sessions WHERE session_id = ?`
  )
    .bind(session.sessionId)
    .first<{
      session_id: string;
      player_id: string;
      started_at: string;
      ended_at: string | null;
      duration_sec: number | null;
      start_level: number | null;
      end_level: number | null;
      result: string | null;
      app_version: string | null;
      schema_version: number;
      game: string;
      platform: string;
    }>();

  if (existing && existing.player_id !== playerId) {
    throw new Error("session_id belongs to another player");
  }

  if (!existing) {
    await env.DB.prepare(
      `INSERT INTO sessions (
        session_id, player_id, game, platform, started_at, ended_at, duration_sec,
        start_level, end_level, result, app_version, schema_version, received_at, updated_at
      ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`
    )
      .bind(
        session.sessionId,
        playerId,
        session.game,
        session.platform,
        session.startedAt,
        session.endedAt,
        session.durationSec,
        session.startLevel,
        session.endLevel,
        session.result,
        session.appVersion,
        session.schemaVersion,
        nowIso,
        nowIso
      )
      .run();
    return { sessionId: session.sessionId, status: "inserted" };
  }

  const same =
    existing.started_at === session.startedAt &&
    existing.ended_at === session.endedAt &&
    existing.duration_sec === session.durationSec &&
    existing.start_level === session.startLevel &&
    existing.end_level === session.endLevel &&
    existing.result === session.result &&
    existing.app_version === session.appVersion &&
    existing.game === session.game &&
    existing.platform === session.platform;

  if (same) {
    return { sessionId: session.sessionId, status: "unchanged" };
  }

  await env.DB.prepare(
    `UPDATE sessions SET
      game = ?, platform = ?, started_at = ?, ended_at = ?, duration_sec = ?,
      start_level = ?, end_level = ?, result = ?, app_version = ?, schema_version = ?,
      updated_at = ?
     WHERE session_id = ? AND player_id = ?`
  )
    .bind(
      session.game,
      session.platform,
      session.startedAt,
      session.endedAt,
      session.durationSec,
      session.startLevel,
      session.endLevel,
      session.result,
      session.appVersion,
      session.schemaVersion,
      nowIso,
      session.sessionId,
      playerId
    )
    .run();
  return { sessionId: session.sessionId, status: "updated" };
}

export interface EventIngestResult {
  eventId: string;
  status: "inserted" | "duplicate";
}

export async function insertEvent(
  env: Env,
  playerId: string,
  event: ValidatedEvent,
  nowIso: string
): Promise<EventIngestResult> {
  const session = await env.DB.prepare(
    `SELECT session_id, player_id FROM sessions WHERE session_id = ?`
  )
    .bind(event.sessionId)
    .first<{ session_id: string; player_id: string }>();

  if (!session || session.player_id !== playerId) {
    throw new EventSessionError("event sessionId does not belong to the authenticated player.");
  }

  const existingEvent = await env.DB.prepare(
    `SELECT event_id, player_id FROM gameplay_events WHERE event_id = ?`
  )
    .bind(event.eventId)
    .first<{ event_id: string; player_id: string }>();
  if (existingEvent) {
    if (existingEvent.player_id !== playerId) {
      throw new EventSessionError("event_id belongs to another player");
    }
    return { eventId: event.eventId, status: "duplicate" };
  }

  const helpers = helperFields(event.payload);
  await env.DB.prepare(
    `INSERT INTO gameplay_events (
      event_id, player_id, session_id, timestamp, game, platform, event_type, level,
      schema_version, payload_json, duration_sec, attempts, score, distance, received_at
    ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`
  )
    .bind(
      event.eventId,
      playerId,
      event.sessionId,
      event.timestamp,
      event.game,
      event.platform,
      event.eventType,
      event.level,
      event.schemaVersion,
      event.payloadJson,
      helpers.durationSec,
      helpers.attempts,
      helpers.score,
      helpers.distance,
      nowIso
    )
    .run();
  return { eventId: event.eventId, status: "inserted" };
}

export class EventSessionError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "EventSessionError";
  }
}

export async function listSessions(env: Env, playerId: string, limit = 50) {
  return env.DB.prepare(
    `SELECT session_id, player_id, game, platform, started_at, ended_at, duration_sec,
            start_level, end_level, result, app_version, schema_version, received_at, updated_at
     FROM sessions WHERE player_id = ? ORDER BY started_at DESC LIMIT ?`
  )
    .bind(playerId, limit)
    .all();
}

export async function listEvents(env: Env, playerId: string, limit = 100) {
  return env.DB.prepare(
    `SELECT event_id, player_id, session_id, timestamp, game, platform, event_type, level,
            schema_version, payload_json, duration_sec, attempts, score, distance, received_at
     FROM gameplay_events WHERE player_id = ? ORDER BY timestamp DESC LIMIT ?`
  )
    .bind(playerId, limit)
    .all();
}

export async function playerSummary(env: Env, playerId: string) {
  const player = await env.DB.prepare(
    `SELECT player_id, created_at, last_seen_at, last_platform, last_game FROM players WHERE player_id = ?`
  )
    .bind(playerId)
    .first();

  const counts = await env.DB.prepare(
    `SELECT
       (SELECT COUNT(*) FROM sessions WHERE player_id = ?) AS session_count,
       (SELECT COUNT(*) FROM gameplay_events WHERE player_id = ?) AS event_count,
       (SELECT COUNT(*) FROM sessions WHERE player_id = ? AND ended_at IS NULL) AS open_session_count`
  )
    .bind(playerId, playerId, playerId)
    .first<{ session_count: number; event_count: number; open_session_count: number }>();

  const lastSession = await env.DB.prepare(
    `SELECT session_id, game, platform, started_at, ended_at FROM sessions
     WHERE player_id = ? ORDER BY started_at DESC LIMIT 1`
  )
    .bind(playerId)
    .first();

  return {
    player,
    sessionCount: counts?.session_count ?? 0,
    eventCount: counts?.event_count ?? 0,
    openSessionCount: counts?.open_session_count ?? 0,
    lastSession,
  };
}
