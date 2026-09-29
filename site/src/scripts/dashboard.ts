import type { EventRow, SessionRow } from "./api-types";
import {
  clearReturnFromSignIn,
  fetchMeEvents,
  fetchMeSessions,
  fetchMeSummary,
  redirectToSignIn,
} from "./auth";
import {
  forgetSignedInRole,
  rememberSignedInRole,
} from "../config/signed-in-role";
import { byId } from "./dom";
import { gameLabel } from "../data/games";

const statusEl = byId("data-status");

const LOAD_FAILED =
  "Your progress couldn't be loaded. Check your internet connection, then reload the page.";
const sessionsEl = byId("stat-sessions");
const eventsEl = byId("stat-events");
const minutesEl = byId("stat-minutes");
const sessionRowsEl = byId("session-rows");
const eventRowsEl = byId("event-rows");

/**
 * The gameplay fields the Unity client writes into `payload_json`, across all
 * event types. Every field is optional: each event type carries a subset, and
 * older builds may omit fields.
 */
interface EventPayload {
  firstColor?: string;
  secondColor?: string;
  resultColor?: string;
  targetColor?: string;
  isMatch?: boolean;
  noteIndex?: number;
  noteType?: string;
  grade?: string | number;
  timingError?: number;
  wasPressed?: boolean;
  hitGrades?: unknown;
  attempts?: number;
  notesMissedWithoutTap?: number;
  noteCount?: number;
  failedMixCount?: number;
  xogoldAwarded?: number;
  optionCount?: number;
  variant?: number;
  easyMode?: boolean;
  delta?: number;
  reason?: string;
  xogoldAfter?: number;
  result?: string;
  durationSec?: number;
}

function eventTypeLabel(eventType: string | null): string {
  if (!eventType) return "";
  return eventType.replace(/_/g, " ").replace(/\b\w/g, (c) => c.toUpperCase());
}

function platformLabel(platform: string): string {
  return platform === "vr" ? "VR headset" : "Browser";
}

function formatWhen(iso: string | null): string {
  if (!iso) return "—";
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) {
    return iso;
  }
  return new Intl.DateTimeFormat("en", {
    dateStyle: "medium",
    timeStyle: "short",
  }).format(date);
}

function formatMinutes(durationSec: number | null | undefined): string {
  if (durationSec === null || durationSec === undefined) {
    return "—";
  }
  return String(Math.round((durationSec / 60) * 10) / 10);
}

function formatLevelRange(
  startLevel: number | null | undefined,
  endLevel: number | null | undefined,
): string {
  if (startLevel === null && endLevel === null) {
    return "—";
  }
  const start =
    startLevel === null || startLevel === undefined ? "—" : String(startLevel);
  const end =
    endLevel === null || endLevel === undefined ? "—" : String(endLevel);
  return `${start} → ${end}`;
}

function sessionStatus(session: SessionRow): { label: string; ok: boolean } {
  if (!session.ended_at) {
    return { label: "In progress", ok: false };
  }
  if (session.result === "abandoned") {
    return { label: "Abandoned", ok: false };
  }
  return { label: "Completed", ok: true };
}

function cell(text: string): HTMLTableCellElement {
  const td = document.createElement("td");
  td.textContent = text;
  return td;
}

function tag(text: string, ok: boolean): HTMLSpanElement {
  const span = document.createElement("span");
  span.className = ok ? "tag tag-ok" : "tag";
  span.textContent = text;
  return span;
}

/**
 * A single full-width row saying why a table is empty. The table keeps its
 * headers, so a screen reader user still hears what would be listed here.
 */
function emptyRow(columns: number, text: string): HTMLTableRowElement {
  const tr = document.createElement("tr");
  const td = cell(text);
  td.colSpan = columns;
  td.className = "empty-row";
  tr.appendChild(td);
  return tr;
}

function renderSessions(sessions: SessionRow[]): void {
  sessionRowsEl.replaceChildren();
  if (!sessions.length) {
    sessionRowsEl.appendChild(
      emptyRow(6, "No sessions yet. They appear here after you play a game."),
    );
    return;
  }
  for (const session of sessions) {
    const tr = document.createElement("tr");
    tr.appendChild(cell(formatWhen(session.started_at)));

    const platformTd = document.createElement("td");
    platformTd.appendChild(
      tag(platformLabel(session.platform), session.platform === "vr"),
    );
    tr.appendChild(platformTd);

    tr.appendChild(cell(gameLabel(session.game)));
    tr.appendChild(cell(formatMinutes(session.duration_sec)));
    tr.appendChild(
      cell(formatLevelRange(session.start_level, session.end_level)),
    );

    const statusTd = document.createElement("td");
    const status = sessionStatus(session);
    statusTd.appendChild(tag(status.label, status.ok));
    tr.appendChild(statusTd);

    sessionRowsEl.appendChild(tr);
  }
}

const EVENTS_SHOWN = 40;

function parsePayload(evt: EventRow): EventPayload | null {
  if (!evt.payload_json) return null;
  try {
    return JSON.parse(evt.payload_json) as EventPayload;
  } catch {
    return null;
  }
}

/** Short, event-type-specific summary of the raw payload fields we actually collect. */
function payloadSummary(evt: EventRow): string {
  const p = parsePayload(evt);
  if (!p) return "";

  switch (evt.event_type) {
    case "mash_attempt":
      return (
        `${p.firstColor || "?"} + ${p.secondColor || "?"} → ${p.resultColor || "?"}` +
        ` (target ${p.targetColor || "?"}) — ${p.isMatch ? "match" : "no match"}`
      );
    case "cafe_note_hit":
      return (
        `note ${p.noteIndex ?? "?"} (${p.noteType || "?"}) — grade ${p.grade ?? "?"}` +
        `, timing error ${typeof p.timingError === "number" ? p.timingError.toFixed(2) : "?"}` +
        (p.wasPressed === false ? " (missed, not pressed)" : "")
      );
    case "level_completed":
      if (typeof p.hitGrades !== "undefined") {
        return `${p.attempts ?? "?"} attempts, ${p.notesMissedWithoutTap ?? 0} missed, notes ${p.noteCount ?? "?"}`;
      }
      return (
        `${p.attempts ?? "?"} attempts` +
        (p.failedMixCount ? `, ${p.failedMixCount} failed mixes` : "") +
        (p.xogoldAwarded ? `, +${p.xogoldAwarded} xogold` : "")
      );
    case "level_started":
      return typeof p.optionCount !== "undefined"
        ? `target ${p.targetColor || "?"}, ${p.optionCount} options`
        : `variant ${p.variant ?? 0}${p.easyMode ? ", easy mode" : ""}`;
    case "xogold_changed":
      return `${(p.delta ?? 0) > 0 ? "+" : ""}${p.delta ?? "?"} (${p.reason || "?"}), balance ${p.xogoldAfter ?? "?"}`;
    case "session_ended":
      return `${p.result || "?"}, ${typeof p.durationSec === "number" ? p.durationSec.toFixed(0) + "s" : "?"}`;
    default:
      return "";
  }
}

function renderEvents(events: EventRow[]): void {
  eventRowsEl.replaceChildren();
  if (!events.length) {
    eventRowsEl.appendChild(
      emptyRow(
        5,
        "Nothing recorded yet. Each move you make in a game is listed here.",
      ),
    );
    return;
  }
  for (const evt of events.slice(0, EVENTS_SHOWN)) {
    const tr = document.createElement("tr");
    tr.appendChild(cell(formatWhen(evt.timestamp)));
    tr.appendChild(cell(gameLabel(evt.game)));
    tr.appendChild(cell(eventTypeLabel(evt.event_type)));
    tr.appendChild(
      cell(
        evt.level === null || evt.level === undefined ? "—" : String(evt.level),
      ),
    );
    tr.appendChild(cell(payloadSummary(evt)));
    eventRowsEl.appendChild(tr);
  }
}

function totalMinutes(sessions: SessionRow[]): number {
  const total = sessions.reduce(
    (sum, s) => sum + (typeof s.duration_sec === "number" ? s.duration_sec : 0),
    0,
  );
  return Math.round(total / 60);
}

async function boot(): Promise<void> {
  let summaryResult;
  try {
    summaryResult = await fetchMeSummary();
  } catch {
    statusEl.textContent = LOAD_FAILED;
    return;
  }

  if (summaryResult.status === 401) {
    forgetSignedInRole("player");
    if (redirectToSignIn("dashboard")) {
      statusEl.textContent = "You're not signed in. Taking you to sign in…";
      return;
    }
    statusEl.textContent =
      "You signed in, but this browser isn't keeping you signed in. " +
      "Allow cookies for this site, then sign in again from your account page.";
    return;
  }
  clearReturnFromSignIn();
  rememberSignedInRole("player");

  const summary = summaryResult.body;
  if (summaryResult.status !== 200 || !summary) {
    statusEl.textContent = LOAD_FAILED;
    return;
  }

  const [sessionsResult, eventsResult] = await Promise.all([
    fetchMeSessions(),
    fetchMeEvents(),
  ]);
  if (
    sessionsResult.status !== 200 ||
    !sessionsResult.body ||
    eventsResult.status !== 200 ||
    !eventsResult.body
  ) {
    statusEl.textContent = LOAD_FAILED;
    return;
  }
  const sessions = sessionsResult.body.sessions;
  const events = eventsResult.body.events;

  sessionsEl.textContent = String(summary.sessionCount ?? sessions.length);
  eventsEl.textContent = String(summary.eventCount ?? events.length);
  minutesEl.textContent = String(totalMinutes(sessions));

  renderSessions(sessions);
  renderEvents(events);

  statusEl.textContent = sessions.length
    ? `Showing your ${plural(sessions.length, "most recent session")} and ` +
      `${plural(Math.min(events.length, EVENTS_SHOWN), "most recent game event")}.`
    : "You haven't played yet. Your sessions will appear here after your first game.";
}

function plural(count: number, noun: string): string {
  return count === 1 ? `1 ${noun}` : `${count} ${noun}s`;
}

boot().catch((error: unknown) => {
  console.error("Dashboard failed to load:", error);
  statusEl.textContent = LOAD_FAILED;
});
