import type { Env } from "./constants";
import { MAX_EVENTS_PER_SYNC, MAX_SESSIONS_PER_SYNC, SYNC_MAX_BYTES } from "./constants";
import { authenticateRequest, assertSamePlayer } from "./auth";
import { EventSessionError, insertEvent, upsertPlayer, upsertSession } from "./d1";
import { putSave } from "./r2";
import {
  ValidationError,
  validateEvent,
  validatePlayerSave,
  validateSession,
  type ValidatedEvent,
  type ValidatedSession,
} from "./validate";
import { json } from "./http";
import type * as jose from "jose";

export interface SyncResultBody {
  save?: {
    status: "created" | "updated" | "conflict" | "skipped" | "rejected";
    error?: string;
    serverUpdatedAt?: string;
    serverSave?: unknown;
  };
  sessions: Array<{ sessionId: string; status: string; error?: string }>;
  events: Array<{ eventId: string; status: string; error?: string }>;
}

export async function handleSync(
  request: Request,
  env: Env,
  getKey?: jose.JWTVerifyGetKey
): Promise<Response> {
  const auth = await authenticateRequest(request, env, getKey);
  const raw = await request.text();
  if (new TextEncoder().encode(raw).length > SYNC_MAX_BYTES) {
    throw new ValidationError(`Sync payload exceeds ${SYNC_MAX_BYTES} bytes.`);
  }

  let body: unknown;
  try {
    body = JSON.parse(raw);
  } catch {
    throw new ValidationError("Request body must be JSON.");
  }
  if (!isRecord(body)) throw new ValidationError("Sync body must be an object.");

  if (body.playerId !== undefined) {
    await assertSamePlayer(env, auth, body.playerId);
  }

  const nowIso = new Date().toISOString();
  await upsertPlayer(env, auth.playerId, nowIso);

  const result: SyncResultBody = { sessions: [], events: [] };
  let saveConflict = false;

  if (body.save !== undefined && body.save !== null) {
    try {
      const save = validatePlayerSave(body.save);
      await assertSamePlayer(env, auth, save.playerId);
      const write = await putSave(env, auth.playerId, save);
      if (write.status === "conflict") {
        saveConflict = true;
        result.save = {
          status: "conflict",
          serverUpdatedAt: write.serverUpdatedAt,
          serverSave: write.serverSave,
        };
      } else {
        result.save = { status: write.status };
        await upsertPlayer(env, auth.playerId, nowIso, save.lastPlatform, save.lastGame || null);
      }
    } catch (err) {
      result.save = {
        status: "rejected",
        error: err instanceof Error ? err.message : "invalid save",
      };
    }
  } else {
    result.save = { status: "skipped" };
  }

  const sessionsRaw = body.sessions === undefined ? [] : body.sessions;
  if (!Array.isArray(sessionsRaw)) throw new ValidationError("sessions must be an array.");
  if (sessionsRaw.length > MAX_SESSIONS_PER_SYNC) {
    throw new ValidationError(`Too many sessions (max ${MAX_SESSIONS_PER_SYNC}).`);
  }

  const validSessions: ValidatedSession[] = [];
  for (const item of sessionsRaw) {
    try {
      const session = validateSession(item);
      await assertSamePlayer(env, auth, session.playerId);
      session.playerId = auth.playerId;
      validSessions.push(session);
    } catch (err) {
      result.sessions.push({
        sessionId: readId(item, "sessionId"),
        status: "rejected",
        error: err instanceof Error ? err.message : "invalid session",
      });
    }
  }

  for (const session of validSessions) {
    try {
      const ingested = await upsertSession(env, auth.playerId, session, nowIso);
      result.sessions.push({ sessionId: ingested.sessionId, status: ingested.status });
      await upsertPlayer(env, auth.playerId, nowIso, session.platform, session.game);
    } catch (err) {
      result.sessions.push({
        sessionId: session.sessionId,
        status: "rejected",
        error: err instanceof Error ? err.message : "session ingest failed",
      });
    }
  }

  const eventsRaw = body.events === undefined ? [] : body.events;
  if (!Array.isArray(eventsRaw)) throw new ValidationError("events must be an array.");
  if (eventsRaw.length > MAX_EVENTS_PER_SYNC) {
    throw new ValidationError(`Too many events (max ${MAX_EVENTS_PER_SYNC}).`);
  }

  const validEvents: ValidatedEvent[] = [];
  for (const item of eventsRaw) {
    try {
      const event = validateEvent(item);
      await assertSamePlayer(env, auth, event.playerId);
      event.playerId = auth.playerId;
      validEvents.push(event);
    } catch (err) {
      result.events.push({
        eventId: readId(item, "eventId"),
        status: "rejected",
        error: err instanceof Error ? err.message : "invalid event",
      });
    }
  }

  for (const event of validEvents) {
    try {
      const ingested = await insertEvent(env, auth.playerId, event, nowIso);
      result.events.push({ eventId: ingested.eventId, status: ingested.status });
    } catch (err) {
      result.events.push({
        eventId: event.eventId,
        status: "rejected",
        error:
          err instanceof EventSessionError
            ? err.message
            : err instanceof Error
              ? err.message
              : "event ingest failed",
      });
    }
  }

  const status = saveConflict ? 409 : 200;
  return json(result, status);
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function readId(value: unknown, field: string): string {
  if (isRecord(value) && typeof value[field] === "string") return value[field];
  return "";
}
