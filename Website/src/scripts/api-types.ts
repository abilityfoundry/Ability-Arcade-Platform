/*
  Response shapes for the API Worker's /v1 endpoints, as the page scripts read
  them. Each type names the handler it mirrors in Server/cloudflare/worker/src/, so a
  change there has an obvious counterpart here. They are hand-kept copies,
  not imports, because the Worker is a separate package with its own build.
*/

/** Every fetch helper returns the HTTP status alongside the parsed body. */
export interface ApiResult<T> {
  status: number;
  /** Validated success data only. */
  body: T | null;
  error?: ApiError;
  raw?: string;
}

/** http.ts errorResponse(): `{ error: code, message }`. */
export interface ApiError {
  error: string;
  message: string;
}

/** The two account types. An account has exactly one, chosen at sign-up. */
export type Role = "player" | "caretaker";

/**
 * avatars.ts avatarOf: one of the built-in pictures (1-5), an uploaded photo
 * (its URL is on this origin), or none.
 */
export type Avatar =
  { kind: "preset"; preset: number } | { kind: "photo"; url: string } | null;

/** avatars.ts PUT and DELETE responses. */
export interface AvatarResult {
  avatar: Avatar;
}

/** handlers.ts handleGetAccount → accounts.ts accountProfile. */
export interface AccountProfile {
  accountId: string;
  role: Role;
  email: string | null;
  displayName: string | null;
  avatar: Avatar;
}

/** handlers.ts handleCreateAccount (sign-up): 201 created, 200 already registered. */
export interface AccountCreated {
  accountId: string;
  role: Role;
}

/** handlers.ts handleAuthSession. */
export interface PlayerSession {
  playerId: string;
  expiresInSec: number;
}

/** handlers.ts handleCaretakerAuthSession. */
export interface CaretakerSession {
  caretakerId: string;
  expiresInSec: number;
}

/** save.ts handleGetSave. `save` is null until the game first syncs. */
export interface MeSave {
  playerId: string;
  save: unknown | null;
  etag?: string;
  updatedAt?: string;
}

/** handlers.ts handleMeSummary → d1.ts playerSummary. */
export interface MeSummary {
  playerId: string;
  sessionCount?: number;
  eventCount?: number;
  openSessionCount?: number;
}

/** One row of d1.ts listSessions. */
export interface SessionRow {
  session_id: string;
  game: string;
  platform: string;
  started_at: string | null;
  ended_at: string | null;
  duration_sec: number | null;
  start_level: number | null;
  end_level: number | null;
  result: string | null;
}

/** handlers.ts handleMeSessions. */
export interface MeSessions {
  sessions: SessionRow[];
}

/** One row of d1.ts listEvents. */
export interface EventRow {
  event_id: string;
  timestamp: string | null;
  game: string;
  event_type: string;
  level: number | null;
  payload_json: string | null;
}

/** handlers.ts handleMeEvents. */
export interface MeEvents {
  events: EventRow[];
}

/** caretakerBindings.ts handleListCaretakerPlayers. */
export interface CaretakerPlayer {
  playerId: string;
  email: string | null;
  displayName: string | null;
  avatar: Avatar;
  linkedAt: string;
  playerCreatedAt: string | null;
  lastSeenAt: string | null;
  lastPlatform: string | null;
  lastGame: string | null;
}

export interface CaretakerPlayers {
  players: CaretakerPlayer[];
}

/** caretakerBindings.ts handleListMyCaretakerRequests: one pending request. */
export interface CaretakerRequest {
  requestId: string;
  status: "pending";
  createdAt: string;
  caretaker: {
    caretakerId: string;
    email: string | null;
    displayName: string | null;
    avatar: Avatar;
  };
}

export interface CaretakerRequests {
  requests: CaretakerRequest[];
}

/** caretakerBindings.ts create/cancel/approve/reject responses. */
export interface PlayerRequestResult {
  requestId: string;
  status: "pending" | "approved" | "rejected" | "cancelled";
}

/** Generic `{ ok: true }` (logout, remove player). */
export interface OkResult {
  ok: boolean;
}

/** devices.ts previewAuthorization: a headset waiting to be linked. Never a secret. */
export interface DeviceAuthorizationPreview {
  userCode: string;
  deviceName: string;
  createdAt: string;
  expiresAt: string;
}

/** deviceHandlers.ts answer: the result of approving or denying a code. */
export interface DeviceAnswer {
  status: "approved" | "denied";
}

/** devices.ts listOwnedDevices. */
export interface OwnedDevice {
  deviceId: string;
  name: string;
  createdAt: string;
  lastSeenAt: string;
}

export interface OwnedDevices {
  devices: OwnedDevice[];
}

/** tasks.ts Task, as the Caretaker's list returns it (with the Player's name). */
export interface CaretakerTask {
  taskId: string;
  playerId: string;
  playerDisplayName: string | null;
  category: string;
  text: string;
  details: string | null;
  status: "open" | "done";
  source: "headset" | "app" | "website";
  createdBy: "player" | "caretaker";
  createdByMe: boolean;
  createdAt: string;
  doneAt: string | null;
  revision: number;
}

/** GET /v1/caretaker/tasks. */
export interface CaretakerTasks {
  tasks: CaretakerTask[];
  nextCursor: string | null;
}

/** POST …/tasks/{taskId}/done. */
export interface TaskResult {
  task: { taskId: string; status: "open" | "done"; revision: number };
}

/** One session in progress.ts playerProgress. */
export interface ProgressSession {
  game: string;
  platform: string;
  started_at: string;
  duration_sec: number | null;
}

/**
 * One finished level in progress.ts playerProgress, with the numbers its
 * game records when a level is finished. A number the game doesn't record is null.
 */
export interface ProgressLevel {
  game: string;
  timestamp: string;
  level: number | null;
  duration_sec: number | null;
  attempts: number | null;
  failed_mix_count: number | null;
  note_count: number | null;
  notes_missed: number | null;
  rain_hits: number | null;
  rain_misses: number | null;
  flowers_in_level: number | null;
  flowers_watered: number | null;
}

/** GET /v1/me/progress and GET /v1/caretaker/players/{playerId}/progress. */
export interface PlayerProgress {
  playerId: string;
  days: number;
  since: string;
  sessions: ProgressSession[];
  levels: ProgressLevel[];
}
