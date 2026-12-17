/*
  Synthetic API responses for the browser suite (test/a11y/). Nothing here is
  real data, and no test ever calls the real API.

  Typed against src/scripts/api-types.ts, and test/fixtures.test.ts runs each
  one through the same runtime validators the page scripts use, so a fixture
  that no longer matches what the site accepts fails there first.
*/
import type {
  AccountProfile,
  CaretakerPlayers,
  CaretakerSession,
  MeEvents,
  MeSave,
  MeSessions,
  MeSummary,
  PlayerRequestResult,
  PlayerSession,
  CaretakerRequests,
  DeviceAnswer,
  DeviceAuthorizationPreview,
  OwnedDevices,
  CaretakerTasks,
  TaskResult,
  PlayerProgress,
} from "../../src/scripts/api-types";

const PLAYER_ID = "p_test_0001";
const CARETAKER_ID = "c_test_0001";
export const PLAYER_EMAIL = "sam.player@example.com";
export const CARETAKER_EMAIL = "alex.caretaker@example.com";

/* --- The signed-in account (GET /v1/account) -------------------------------- */

/** The account pages load this for the avatar picker. */
export const playerAccount: AccountProfile = {
  accountId: PLAYER_ID,
  role: "player",
  email: PLAYER_EMAIL,
  displayName: "Sam",
  avatar: { kind: "preset", preset: 2 },
};

export const caretakerAccount: AccountProfile = {
  accountId: CARETAKER_ID,
  role: "caretaker",
  email: CARETAKER_EMAIL,
  displayName: "Alex",
  avatar: null,
};

/** A stand-in for an uploaded avatar photo, served for /v1/avatars/{id}. */
export const avatarPhoto = {
  contentType: "image/svg+xml",
  body: '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1 1"><rect width="1" height="1" fill="#6a8"/></svg>',
};

export const playerSession: PlayerSession = {
  playerId: PLAYER_ID,
  expiresInSec: 3600,
};

export const caretakerSession: CaretakerSession = {
  caretakerId: CARETAKER_ID,
  expiresInSec: 3600,
};

export const saveWithProgress: MeSave = {
  playerId: PLAYER_ID,
  save: { version: 1 },
  etag: '"abc123"',
  updatedAt: "2026-09-27T15:04:00.000Z",
};

export const saveEmpty: MeSave = { playerId: PLAYER_ID, save: null };

export const summaryPopulated: MeSummary = {
  playerId: PLAYER_ID,
  sessionCount: 3,
  eventCount: 4,
  openSessionCount: 1,
};

export const summaryEmpty: MeSummary = {
  playerId: PLAYER_ID,
  sessionCount: 0,
  eventCount: 0,
  openSessionCount: 0,
};

export const sessionsPopulated: MeSessions = {
  sessions: [
    {
      session_id: "s3",
      game: "music_cafe",
      platform: "web",
      started_at: "2026-09-27T15:00:00.000Z",
      ended_at: null,
      duration_sec: null,
      start_level: 2,
      end_level: null,
      result: null,
    },
    {
      session_id: "s2",
      game: "monster_mash",
      platform: "vr",
      started_at: "2026-09-26T10:30:00.000Z",
      ended_at: "2026-09-26T10:48:00.000Z",
      duration_sec: 1080,
      start_level: 1,
      end_level: 4,
      result: "completed",
    },
    {
      session_id: "s1",
      game: "cloudy_garden",
      platform: "vr",
      started_at: "2026-09-25T09:00:00.000Z",
      ended_at: "2026-09-25T09:05:00.000Z",
      duration_sec: 300,
      start_level: 1,
      end_level: 1,
      result: "abandoned",
    },
  ],
};

export const eventsPopulated: MeEvents = {
  events: [
    {
      event_id: "e4",
      timestamp: "2026-09-27T15:02:00.000Z",
      game: "music_cafe",
      event_type: "cafe_note_hit",
      level: 2,
      payload_json: JSON.stringify({
        noteIndex: 3,
        noteType: "tap",
        grade: "good",
        timingError: 0.12,
        wasPressed: true,
      }),
    },
    {
      event_id: "e3",
      timestamp: "2026-09-26T10:40:00.000Z",
      game: "monster_mash",
      event_type: "mash_attempt",
      level: 3,
      payload_json: JSON.stringify({
        firstColor: "red",
        secondColor: "blue",
        resultColor: "purple",
        targetColor: "purple",
        isMatch: true,
      }),
    },
    {
      event_id: "e2",
      timestamp: "2026-09-26T10:47:00.000Z",
      game: "monster_mash",
      event_type: "level_completed",
      level: 4,
      payload_json: JSON.stringify({ attempts: 5, xogoldAwarded: 10 }),
    },
    {
      event_id: "e1",
      timestamp: "2026-09-25T09:04:00.000Z",
      game: "cloudy_garden",
      event_type: "level_completed",
      level: 1,
      payload_json: JSON.stringify({
        durationSec: 180,
        attempts: 5,
        rainMisses: 1,
        flowersInLevel: 3,
      }),
    },
    {
      event_id: "e0",
      timestamp: "2026-09-25T09:01:00.000Z",
      game: "cloudy_garden",
      event_type: "level_started",
      level: 1,
      payload_json: JSON.stringify({ flowersInLevel: 3 }),
    },
  ],
};

export const sessionsEmpty: MeSessions = { sessions: [] };
export const eventsEmpty: MeEvents = { events: [] };

export const playersPopulated: CaretakerPlayers = {
  players: [
    {
      playerId: PLAYER_ID,
      email: PLAYER_EMAIL,
      displayName: "Sam",
      avatar: { kind: "preset", preset: 2 },
      linkedAt: "2026-09-20T12:00:00.000Z",
      playerCreatedAt: "2026-09-01T12:00:00.000Z",
      lastSeenAt: "2026-09-27T15:00:00.000Z",
      lastPlatform: "web",
      lastGame: "music_cafe",
    },
    {
      playerId: "p_test_0002",
      email: "jordan.player@example.com",
      displayName: null,
      avatar: null,
      linkedAt: "2026-09-21T12:00:00.000Z",
      playerCreatedAt: null,
      lastSeenAt: null,
      lastPlatform: null,
      lastGame: null,
    },
  ],
};

export const playersEmpty: CaretakerPlayers = { players: [] };

export const requestCreated: PlayerRequestResult = {
  requestId: "r_test_0001",
  status: "pending",
};

/** A Player's inbox: one Caretaker with a name, one known only by email. */
export const caretakerRequestsPopulated: CaretakerRequests = {
  requests: [
    {
      requestId: "r_test_0001",
      status: "pending",
      createdAt: "2026-09-27T15:00:00.000Z",
      caretaker: {
        caretakerId: CARETAKER_ID,
        email: CARETAKER_EMAIL,
        displayName: "Alex",
        avatar: {
          kind: "photo",
          url: "/v1/avatars/6f1c2d3e-4a5b-4c6d-8e7f-8091a2b3c4d5",
        },
      },
    },
    {
      requestId: "r_test_0002",
      status: "pending",
      createdAt: "2026-09-26T09:30:00.000Z",
      caretaker: {
        caretakerId: "c_test_0002",
        email: "robin.caretaker@example.com",
        displayName: null,
        avatar: null,
      },
    },
  ],
};

export const caretakerRequestsEmpty: CaretakerRequests = { requests: [] };

export const requestApproved: PlayerRequestResult = {
  requestId: "r_test_0001",
  status: "approved",
};

export const requestRejected: PlayerRequestResult = {
  requestId: "r_test_0001",
  status: "rejected",
};

/** http.ts errorResponse() shape. */
export const apiError = (error: string, message: string) => ({
  error,
  message,
});

/* --- Headsets ------------------------------------------------------------ */

export const HEADSET_CODE = "BCDF-GHJK";

export const devicePreview: DeviceAuthorizationPreview = {
  userCode: HEADSET_CODE,
  deviceName: "Quest 3",
  createdAt: "2026-10-01T12:00:00.000Z",
  expiresAt: "2026-10-01T12:10:00.000Z",
};

export const deviceApproved: DeviceAnswer = { status: "approved" };
export const deviceDenied: DeviceAnswer = { status: "denied" };

export const devicesPopulated: OwnedDevices = {
  devices: [
    {
      deviceId: "device-1",
      name: "Living room Quest",
      createdAt: "2026-09-20T10:00:00.000Z",
      lastSeenAt: "2026-09-30T18:30:00.000Z",
    },
    {
      deviceId: "device-2",
      name: "Clinic headset 2",
      createdAt: "2026-09-21T09:00:00.000Z",
      lastSeenAt: "2026-09-29T14:00:00.000Z",
    },
  ],
};

export const devicesEmpty: OwnedDevices = { devices: [] };

/* --- Tasks ---------------------------------------------------------------- */

export const caretakerTasksPopulated: CaretakerTasks = {
  tasks: [
    {
      taskId: "00000000-0000-4000-8000-000000000001",
      playerId: PLAYER_ID,
      playerDisplayName: "Sam",
      category: "food_and_drink",
      text: "I'm thirsty",
      details: "Cold water, please",
      status: "open",
      source: "headset",
      createdBy: "player",
      createdByMe: false,
      createdAt: "2026-10-01T15:02:00.000Z",
      doneAt: null,
      revision: 1,
    },
    {
      taskId: "00000000-0000-4000-8000-000000000002",
      playerId: PLAYER_ID,
      playerDisplayName: "Sam",
      category: "other",
      text: "Stretch break at 3pm",
      details: null,
      status: "open",
      source: "website",
      createdBy: "caretaker",
      createdByMe: true,
      createdAt: "2026-10-01T13:00:00.000Z",
      doneAt: null,
      revision: 1,
    },
  ],
  nextCursor: null,
};

export const caretakerTasksEmpty: CaretakerTasks = {
  tasks: [],
  nextCursor: null,
};

export const taskDone: TaskResult = {
  task: {
    taskId: "00000000-0000-4000-8000-000000000001",
    status: "done",
    revision: 2,
  },
};

/*
  Two weeks of play ending yesterday, relative to the clock the test runs on,
  so the per-day charts always end at "today".
*/
const daysAgo = (days: number, hour = 15) => {
  const d = new Date();
  d.setDate(d.getDate() - days);
  d.setHours(hour, 0, 0, 0);
  return d.toISOString();
};

const noLevelNumbers = {
  attempts: null,
  failed_mix_count: null,
  note_count: null,
  notes_missed: null,
  rain_hits: null,
  rain_misses: null,
  flowers_in_level: null,
  flowers_watered: null,
};

const PLAYED_DAYS = [14, 12, 11, 9, 7, 6, 4, 2, 1];

export const progressPopulated: PlayerProgress = {
  playerId: PLAYER_ID,
  days: 90,
  since: daysAgo(90),
  sessions: PLAYED_DAYS.flatMap((ago, i) => [
    {
      game: "monster_mash",
      platform: "vr",
      started_at: daysAgo(ago, 10),
      duration_sec: 300 + i * 45,
    },
    {
      game: "cloudy_garden",
      platform: "web",
      started_at: daysAgo(ago, 16),
      duration_sec: 420 - i * 20,
    },
  ]),
  levels: PLAYED_DAYS.flatMap((ago, i) => [
    {
      ...noLevelNumbers,
      game: "monster_mash",
      timestamp: daysAgo(ago, 11),
      level: i + 1,
      duration_sec: 95 - i * 6,
      attempts: Math.max(1, 5 - Math.floor(i / 2)),
      failed_mix_count: Math.max(0, 3 - Math.floor(i / 3)),
    },
    {
      ...noLevelNumbers,
      game: "cloudy_garden",
      timestamp: daysAgo(ago, 17),
      level: i + 1,
      duration_sec: 120 - i * 5,
      attempts: 1,
      rain_hits: 4 + i,
      rain_misses: Math.max(0, 6 - i),
      flowers_in_level: 3 + Math.floor(i / 3),
      flowers_watered: Math.min(3 + Math.floor(i / 3), 2 + Math.floor(i / 2)),
    },
  ]),
};

export const progressEmpty: PlayerProgress = {
  playerId: PLAYER_ID,
  days: 90,
  since: daysAgo(90),
  sessions: [],
  levels: [],
};
