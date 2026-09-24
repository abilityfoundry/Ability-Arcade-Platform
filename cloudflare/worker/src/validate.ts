import {
  EVENT_PAYLOAD_MAX_CHARS,
  EVENT_TYPES,
  GAMES,
  PLATFORMS,
  SAVE_MAX_BYTES,
  SESSION_RESULTS,
  type EventType,
  type GameId,
  type PlatformId,
} from "./constants";

export class ValidationError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "ValidationError";
  }
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function asString(value: unknown, field: string): string {
  if (typeof value !== "string" || !value.trim()) {
    throw new ValidationError(`${field} must be a non-empty string.`);
  }
  return value;
}

function optionalString(value: unknown, field: string): string | null {
  if (value === undefined || value === null || value === "") return null;
  if (typeof value !== "string") {
    throw new ValidationError(`${field} must be a string.`);
  }
  return value;
}

function asInt(value: unknown, field: string): number {
  if (typeof value !== "number" || !Number.isFinite(value) || !Number.isInteger(value)) {
    throw new ValidationError(`${field} must be an integer.`);
  }
  return value;
}

function asNumber(value: unknown, field: string): number {
  if (typeof value !== "number" || !Number.isFinite(value)) {
    throw new ValidationError(`${field} must be a number.`);
  }
  return value;
}

function asIso(value: unknown, field: string): string {
  const raw = asString(value, field);
  if (Number.isNaN(Date.parse(raw))) {
    throw new ValidationError(`${field} must be an ISO-8601 timestamp.`);
  }
  return raw;
}

function optionalIso(value: unknown, field: string): string | null {
  if (value === undefined || value === null || value === "") return null;
  return asIso(value, field);
}

export function asGame(value: unknown, field = "game"): GameId {
  const game = asString(value, field);
  if (!(GAMES as readonly string[]).includes(game)) {
    throw new ValidationError(`${field} is not a supported game.`);
  }
  return game as GameId;
}

export function asPlatform(value: unknown, field = "platform"): PlatformId {
  const platform = asString(value, field);
  if (!(PLATFORMS as readonly string[]).includes(platform)) {
    throw new ValidationError(`${field} is not a supported platform.`);
  }
  return platform as PlatformId;
}

export function asEventType(value: unknown, field = "eventType"): EventType {
  const type = asString(value, field);
  if (!(EVENT_TYPES as readonly string[]).includes(type)) {
    throw new ValidationError(`${field} is not a supported event type.`);
  }
  return type as EventType;
}

export interface ValidatedPlayerSave {
  schemaVersion: number;
  playerId: string;
  createdAt: string;
  updatedAt: string;
  lastPlayedAt: string;
  lastPlatform: PlatformId;
  lastGame: string;
  xogold: number;
  unlockedItemIds: string[];
  games: Record<string, unknown>;
  settings: Record<string, unknown>;
  inputCalibration: Record<string, unknown>;
  canonical: Record<string, unknown>;
}

function asStringArray(value: unknown, field: string): string[] {
  if (value === undefined || value === null) return [];
  if (!Array.isArray(value) || value.some((item) => typeof item !== "string")) {
    throw new ValidationError(`${field} must be an array of strings.`);
  }
  return value;
}

const SUPPORTED_SCHEMA_VERSIONS = new Set([1, 2]);

function assertSupportedSchemaVersion(schemaVersion: number): void {
  if (!SUPPORTED_SCHEMA_VERSIONS.has(schemaVersion)) {
    throw new ValidationError("schemaVersion must be 1 or 2.");
  }
}

export function validatePlayerSave(value: unknown): ValidatedPlayerSave {
  if (!isRecord(value)) throw new ValidationError("save must be an object.");
  const schemaVersion = asInt(value.schemaVersion, "schemaVersion");
  assertSupportedSchemaVersion(schemaVersion);
  if (!isRecord(value.games)) {
    throw new ValidationError("games must be an object.");
  }
  if (!isRecord(value.settings)) {
    throw new ValidationError("settings must be an object.");
  }
  if (!isRecord(value.inputCalibration)) {
    throw new ValidationError("inputCalibration must be an object.");
  }

  const lastGame = value.lastGame === undefined || value.lastGame === null ? "" : asStringAllowEmpty(value.lastGame, "lastGame");
  const lastPlayedAt =
    value.lastPlayedAt === undefined || value.lastPlayedAt === null || value.lastPlayedAt === ""
      ? asIso(value.updatedAt, "updatedAt")
      : asIso(value.lastPlayedAt, "lastPlayedAt");

  const canonical: Record<string, unknown> = { ...value };
  const playerId = asString(value.playerId, "playerId");
  const updatedAt = asIso(value.updatedAt, "updatedAt");
  const createdAt =
    value.createdAt === undefined || value.createdAt === null || value.createdAt === ""
      ? updatedAt
      : asIso(value.createdAt, "createdAt");
  const lastPlatform = asPlatform(value.lastPlatform, "lastPlatform");

  canonical.schemaVersion = schemaVersion;
  canonical.playerId = playerId;
  canonical.createdAt = createdAt;
  canonical.updatedAt = updatedAt;
  canonical.lastPlayedAt = lastPlayedAt;
  canonical.lastPlatform = lastPlatform;
  canonical.lastGame = lastGame;
  canonical.xogold = asInt(value.xogold, "xogold");
  canonical.unlockedItemIds = asStringArray(value.unlockedItemIds, "unlockedItemIds");
  canonical.games = value.games;
  canonical.settings = value.settings;
  canonical.inputCalibration = value.inputCalibration;

  return {
    schemaVersion,
    playerId,
    createdAt,
    updatedAt,
    lastPlayedAt,
    lastPlatform,
    lastGame,
    xogold: canonical.xogold as number,
    unlockedItemIds: canonical.unlockedItemIds as string[],
    games: value.games,
    settings: value.settings,
    inputCalibration: value.inputCalibration,
    canonical,
  };
}

function asStringAllowEmpty(value: unknown, field: string): string {
  if (typeof value !== "string") {
    throw new ValidationError(`${field} must be a string.`);
  }
  return value;
}

export interface ValidatedSession {
  sessionId: string;
  playerId: string;
  game: GameId;
  platform: PlatformId;
  startedAt: string;
  endedAt: string | null;
  durationSec: number | null;
  startLevel: number | null;
  endLevel: number | null;
  result: string | null;
  appVersion: string | null;
  schemaVersion: number;
}

function optionalFlaggedInt(
  value: Record<string, unknown>,
  field: string,
  flagField: string
): number | null {
  const flag = value[flagField];
  if (flag === false) return null;
  if (value[field] === undefined || value[field] === null) {
    return flag === true ? asInt(value[field], field) : null;
  }
  if (typeof value[field] === "number" && value[field] === 0 && flag !== true) {
    return flag === false || flag === undefined ? null : asInt(value[field], field);
  }
  return asInt(value[field], field);
}

function optionalDuration(value: Record<string, unknown>): number | null {
  if (value.hasDuration === false) return null;
  if (value.durationSec === undefined || value.durationSec === null) return null;
  const n = asNumber(value.durationSec, "durationSec");
  if (n === 0 && value.hasDuration !== true) return null;
  return n;
}

export function validateSession(value: unknown): ValidatedSession {
  if (!isRecord(value)) throw new ValidationError("session must be an object.");
  const result = optionalString(value.result, "result");
  if (result && !(SESSION_RESULTS as readonly string[]).includes(result)) {
    throw new ValidationError("result must be abandoned or ended.");
  }
  const schemaVersion = value.schemaVersion === undefined ? 1 : asInt(value.schemaVersion, "schemaVersion");
  assertSupportedSchemaVersion(schemaVersion);
  return {
    sessionId: asString(value.sessionId, "sessionId"),
    playerId: asString(value.playerId, "playerId"),
    game: asGame(value.game),
    platform: asPlatform(value.platform),
    startedAt: asIso(value.startedAt, "startedAt"),
    endedAt: optionalIso(value.endedAt, "endedAt"),
    durationSec: optionalDuration(value),
    startLevel: optionalFlaggedInt(value, "startLevel", "hasStartLevel"),
    endLevel: optionalFlaggedInt(value, "endLevel", "hasEndLevel"),
    result,
    appVersion: optionalString(value.appVersion, "appVersion"),
    schemaVersion,
  };
}

export interface ValidatedEvent {
  eventId: string;
  playerId: string;
  sessionId: string;
  timestamp: string;
  game: GameId;
  platform: PlatformId;
  eventType: EventType;
  level: number | null;
  schemaVersion: number;
  payload: Record<string, unknown>;
  payloadJson: string;
}

function parsePayload(value: unknown): Record<string, unknown> {
  if (value === undefined || value === null) return {};
  if (typeof value === "string") {
    if (value.length > EVENT_PAYLOAD_MAX_CHARS) {
      throw new ValidationError("payloadJson exceeds size limit.");
    }
    if (!value.trim()) return {};
    let parsed: unknown;
    try {
      parsed = JSON.parse(value);
    } catch {
      throw new ValidationError("payloadJson must be valid JSON.");
    }
    if (!isRecord(parsed)) {
      throw new ValidationError("payloadJson must be a JSON object.");
    }
    return parsed;
  }
  if (!isRecord(value)) {
    throw new ValidationError("payload must be an object.");
  }
  return value;
}

export function validateEvent(value: unknown): ValidatedEvent {
  if (!isRecord(value)) throw new ValidationError("event must be an object.");
  const schemaVersion = value.schemaVersion === undefined ? 1 : asInt(value.schemaVersion, "schemaVersion");
  assertSupportedSchemaVersion(schemaVersion);
  const payload = parsePayload(value.payloadJson ?? value.payload);
  const payloadJson = JSON.stringify(payload);
  if (payloadJson.length > EVENT_PAYLOAD_MAX_CHARS) {
    throw new ValidationError("payload exceeds size limit.");
  }
  return {
    eventId: asString(value.eventId, "eventId"),
    playerId: asString(value.playerId, "playerId"),
    sessionId: asString(value.sessionId, "sessionId"),
    timestamp: asIso(value.timestamp, "timestamp"),
    game: asGame(value.game),
    platform: asPlatform(value.platform),
    eventType: asEventType(value.eventType),
    level: optionalFlaggedInt(value, "level", "hasLevel"),
    schemaVersion,
    payload,
    payloadJson,
  };
}

export function enforceSaveSize(raw: string): void {
  const bytes = new TextEncoder().encode(raw).length;
  if (bytes > SAVE_MAX_BYTES) {
    throw new ValidationError(`PlayerSave exceeds ${SAVE_MAX_BYTES} bytes.`);
  }
}

export function helperFields(payload: Record<string, unknown>): {
  durationSec: number | null;
  attempts: number | null;
  score: number | null;
  distance: number | null;
} {
  return {
    durationSec: typeof payload.durationSec === "number" && Number.isFinite(payload.durationSec) ? payload.durationSec : null,
    attempts: typeof payload.attempts === "number" && Number.isInteger(payload.attempts) ? payload.attempts : null,
    score: typeof payload.score === "number" && Number.isInteger(payload.score) ? payload.score : null,
    distance: typeof payload.distance === "number" && Number.isInteger(payload.distance) ? payload.distance : null,
  };
}
