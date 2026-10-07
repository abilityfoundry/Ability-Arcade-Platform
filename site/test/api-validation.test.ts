import { describe, expect, it } from "vitest";
import {
  isCaretakerPlayers,
  isCaretakerSession,
  isMeEvents,
  isMeSave,
  isMeSessions,
  isMeSummary,
  isOkResult,
  isPlayerRequestResult,
  isPlayerSession,
  isCaretakerRequests,
} from "../src/scripts/api-validation";

const sessionRow = {
  session_id: "s1",
  game: "cafe",
  platform: "web",
  started_at: "2026-09-28",
  ended_at: null,
  duration_sec: null,
  start_level: 1,
  end_level: null,
  result: null,
};
const eventRow = {
  event_id: "e1",
  timestamp: "2026-09-28",
  game: "cafe",
  event_type: "level_started",
  level: 1,
  payload_json: "{}",
};
const linkedPlayer = {
  playerId: "p1",
  email: null,
  displayName: null,
  avatar: null,
  linkedAt: "2026-09-28",
  playerCreatedAt: null,
  lastSeenAt: null,
  lastPlatform: null,
  lastGame: null,
};
const cases = [
  {
    name: "Player session",
    check: isPlayerSession,
    valid: { playerId: "p1", expiresInSec: 3600 },
    invalid: { playerId: "", expiresInSec: 3600 },
  },
  {
    name: "Caretaker session",
    check: isCaretakerSession,
    valid: { caretakerId: "c1", expiresInSec: 3600 },
    invalid: { caretakerId: "c1", expiresInSec: 0 },
  },
  {
    name: "save",
    check: isMeSave,
    valid: { playerId: "p1", save: null },
    invalid: { playerId: "p1" },
  },
  {
    name: "summary",
    check: isMeSummary,
    valid: { playerId: "p1", sessionCount: 0 },
    invalid: { playerId: "p1", sessionCount: "0" },
  },
  {
    name: "sessions",
    check: isMeSessions,
    valid: { sessions: [sessionRow] },
    invalid: { sessions: [{ ...sessionRow, duration_sec: "1" }] },
  },
  {
    name: "events",
    check: isMeEvents,
    valid: { events: [eventRow] },
    invalid: { events: [{ ...eventRow, payload_json: {} }] },
  },
  {
    name: "players",
    check: isCaretakerPlayers,
    valid: { players: [linkedPlayer] },
    invalid: { players: [{ ...linkedPlayer, playerId: null }] },
  },
  {
    name: "request result",
    check: isPlayerRequestResult,
    valid: { requestId: "r1", status: "pending" },
    invalid: { requestId: "r1", status: "unknown" },
  },
  {
    name: "OK",
    check: isOkResult,
    valid: { ok: true },
    invalid: { ok: "true" },
  },
  {
    name: "Caretaker requests",
    check: isCaretakerRequests,
    valid: {
      requests: [
        {
          requestId: "r1",
          status: "pending",
          createdAt: "2026-09-27T12:00:00.000Z",
          caretaker: {
            caretakerId: "c1",
            email: null,
            displayName: null,
            avatar: { kind: "preset", preset: 1 },
          },
        },
      ],
    },
    invalid: {
      requests: [
        {
          requestId: "r1",
          status: "pending",
          createdAt: "2026-09-27T12:00:00.000Z",
          caretaker: { email: null, displayName: null },
        },
      ],
    },
  },
];

describe.each(cases)("$name validation", ({ check, valid, invalid }) => {
  it("accepts the API shape", () => expect(check(valid)).toBe(true));
  it("rejects a malformed field", () => expect(check(invalid)).toBe(false));
  it.each([null, [], {}, "text", 123])(
    "rejects an unrelated response %j",
    (value) => expect(check(value)).toBe(false),
  );
});

it("accepts empty list responses", () => {
  expect(isMeSessions({ sessions: [] })).toBe(true);
  expect(isMeEvents({ events: [] })).toBe(true);
  expect(isCaretakerPlayers({ players: [] })).toBe(true);
  expect(isCaretakerRequests({ requests: [] })).toBe(true);
});
