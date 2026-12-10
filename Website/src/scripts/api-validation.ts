import type {
  AccountCreated,
  AccountProfile,
  Avatar,
  AvatarResult,
  CaretakerTasks,
  TaskResult,
  DeviceAnswer,
  DeviceAuthorizationPreview,
  OwnedDevices,
  ApiError,
  CaretakerPlayers,
  CaretakerSession,
  MeEvents,
  MeSave,
  MeSessions,
  MeSummary,
  OkResult,
  CaretakerRequests,
  PlayerRequestResult,
  PlayerProgress,
  PlayerSession,
} from "./api-types";

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

const isString = (value: unknown): value is string => typeof value === "string";
const isNumber = (value: unknown): value is number =>
  typeof value === "number" && Number.isFinite(value);
const nullableString = (value: unknown) => value === null || isString(value);
const nullableNumber = (value: unknown) => value === null || isNumber(value);
const optionalString = (value: unknown) =>
  value === undefined || isString(value);
const optionalNumber = (value: unknown) =>
  value === undefined || isNumber(value);
const nonemptyString = (value: unknown) =>
  isString(value) && value.trim().length > 0;
const validExpiry = (value: unknown) => isNumber(value) && value > 0;

export function isApiError(value: unknown): value is ApiError {
  return isRecord(value) && isString(value.error) && isString(value.message);
}

export function isAvatar(value: unknown): value is Avatar {
  if (value === null) return true;
  if (!isRecord(value)) return false;
  if (value.kind === "preset")
    return (
      Number.isInteger(value.preset) &&
      (value.preset as number) >= 1 &&
      (value.preset as number) <= 5
    );
  return (
    value.kind === "photo" &&
    isString(value.url) &&
    value.url.startsWith("/v1/avatars/")
  );
}

export function isAvatarResult(value: unknown): value is AvatarResult {
  return isRecord(value) && isAvatar(value.avatar);
}

export function isAccountProfile(value: unknown): value is AccountProfile {
  return (
    isRecord(value) &&
    nonemptyString(value.accountId) &&
    (value.role === "player" || value.role === "caretaker") &&
    nullableString(value.email) &&
    nullableString(value.displayName) &&
    isAvatar(value.avatar)
  );
}

export function isAccountCreated(value: unknown): value is AccountCreated {
  return (
    isRecord(value) &&
    nonemptyString(value.accountId) &&
    (value.role === "player" || value.role === "caretaker")
  );
}

export function isPlayerSession(value: unknown): value is PlayerSession {
  return (
    isRecord(value) &&
    nonemptyString(value.playerId) &&
    validExpiry(value.expiresInSec)
  );
}

export function isCaretakerSession(value: unknown): value is CaretakerSession {
  return (
    isRecord(value) &&
    nonemptyString(value.caretakerId) &&
    validExpiry(value.expiresInSec)
  );
}

export function isMeSave(value: unknown): value is MeSave {
  return (
    isRecord(value) &&
    nonemptyString(value.playerId) &&
    "save" in value &&
    optionalString(value.etag) &&
    optionalString(value.updatedAt)
  );
}

export function isMeSummary(value: unknown): value is MeSummary {
  return (
    isRecord(value) &&
    nonemptyString(value.playerId) &&
    optionalNumber(value.sessionCount) &&
    optionalNumber(value.eventCount) &&
    optionalNumber(value.openSessionCount)
  );
}

export function isMeSessions(value: unknown): value is MeSessions {
  return (
    isRecord(value) &&
    Array.isArray(value.sessions) &&
    value.sessions.every(
      (row: unknown) =>
        isRecord(row) &&
        isString(row.session_id) &&
        isString(row.game) &&
        isString(row.platform) &&
        nullableString(row.started_at) &&
        nullableString(row.ended_at) &&
        nullableNumber(row.duration_sec) &&
        nullableNumber(row.start_level) &&
        nullableNumber(row.end_level) &&
        nullableString(row.result),
    )
  );
}

export function isMeEvents(value: unknown): value is MeEvents {
  return (
    isRecord(value) &&
    Array.isArray(value.events) &&
    value.events.every(
      (row: unknown) =>
        isRecord(row) &&
        isString(row.event_id) &&
        nullableString(row.timestamp) &&
        isString(row.game) &&
        isString(row.event_type) &&
        nullableNumber(row.level) &&
        nullableString(row.payload_json),
    )
  );
}

export function isCaretakerPlayers(value: unknown): value is CaretakerPlayers {
  return (
    isRecord(value) &&
    Array.isArray(value.players) &&
    value.players.every(
      (row: unknown) =>
        isRecord(row) &&
        nonemptyString(row.playerId) &&
        nullableString(row.email) &&
        nullableString(row.displayName) &&
        isAvatar(row.avatar) &&
        isString(row.linkedAt) &&
        nullableString(row.playerCreatedAt) &&
        nullableString(row.lastSeenAt) &&
        nullableString(row.lastPlatform) &&
        nullableString(row.lastGame),
    )
  );
}

export function isPlayerRequestResult(
  value: unknown,
): value is PlayerRequestResult {
  return (
    isRecord(value) &&
    nonemptyString(value.requestId) &&
    isString(value.status) &&
    ["pending", "approved", "rejected", "cancelled"].includes(value.status)
  );
}

export function isOkResult(value: unknown): value is OkResult {
  return isRecord(value) && value.ok === true;
}

export function isCaretakerRequests(
  value: unknown,
): value is CaretakerRequests {
  return (
    isRecord(value) &&
    Array.isArray(value.requests) &&
    value.requests.every(
      (row: unknown) =>
        isRecord(row) &&
        nonemptyString(row.requestId) &&
        row.status === "pending" &&
        isString(row.createdAt) &&
        isRecord(row.caretaker) &&
        nonemptyString(row.caretaker.caretakerId) &&
        nullableString(row.caretaker.email) &&
        nullableString(row.caretaker.displayName) &&
        isAvatar(row.caretaker.avatar),
    )
  );
}

export function isDeviceAuthorizationPreview(
  value: unknown,
): value is DeviceAuthorizationPreview {
  return (
    isRecord(value) &&
    nonemptyString(value.userCode) &&
    nonemptyString(value.deviceName) &&
    isString(value.createdAt) &&
    isString(value.expiresAt)
  );
}

export function isDeviceAnswer(value: unknown): value is DeviceAnswer {
  return (
    isRecord(value) &&
    (value.status === "approved" || value.status === "denied")
  );
}

export function isOwnedDevices(value: unknown): value is OwnedDevices {
  return (
    isRecord(value) &&
    Array.isArray(value.devices) &&
    value.devices.every(
      (d) =>
        isRecord(d) &&
        nonemptyString(d.deviceId) &&
        nonemptyString(d.name) &&
        isString(d.createdAt) &&
        isString(d.lastSeenAt),
    )
  );
}

export function isCaretakerTasks(value: unknown): value is CaretakerTasks {
  return (
    isRecord(value) &&
    (value.nextCursor === null || isString(value.nextCursor)) &&
    Array.isArray(value.tasks) &&
    value.tasks.every(
      (t) =>
        isRecord(t) &&
        nonemptyString(t.taskId) &&
        nonemptyString(t.playerId) &&
        nullableString(t.playerDisplayName) &&
        isString(t.category) &&
        nonemptyString(t.text) &&
        nullableString(t.details) &&
        (t.status === "open" || t.status === "done") &&
        isString(t.createdAt) &&
        isNumber(t.revision),
    )
  );
}

export function isTaskResult(value: unknown): value is TaskResult {
  return (
    isRecord(value) &&
    isRecord(value.task) &&
    nonemptyString(value.task.taskId) &&
    (value.task.status === "open" || value.task.status === "done") &&
    isNumber(value.task.revision)
  );
}

const PROGRESS_LEVEL_NUMBERS = [
  "level",
  "duration_sec",
  "attempts",
  "failed_mix_count",
  "note_count",
  "notes_missed",
  "rain_hits",
  "rain_misses",
  "flowers_in_level",
  "flowers_watered",
] as const;

export function isPlayerProgress(value: unknown): value is PlayerProgress {
  return (
    isRecord(value) &&
    nonemptyString(value.playerId) &&
    isNumber(value.days) &&
    isString(value.since) &&
    Array.isArray(value.sessions) &&
    value.sessions.every(
      (row: unknown) =>
        isRecord(row) &&
        isString(row.game) &&
        isString(row.platform) &&
        isString(row.started_at) &&
        nullableNumber(row.duration_sec),
    ) &&
    Array.isArray(value.levels) &&
    value.levels.every(
      (row: unknown) =>
        isRecord(row) &&
        isString(row.game) &&
        isString(row.timestamp) &&
        PROGRESS_LEVEL_NUMBERS.every((key) => nullableNumber(row[key])),
    )
  );
}
