import type { EventRow, SessionRow } from "./api-types";
import {
  clearReturnFromSignIn,
  fetchMeEvents,
  fetchMeProgress,
  fetchMeSessions,
  fetchMeSummary,
  redirectToSignIn,
} from "./auth";
import {
  forgetSignedInRole,
  rememberSignedInRole,
} from "../config/signed-in-role";
import { byId } from "./dom";
import { eventSummary } from "./event-summary";
import { gameLabel } from "../data/games";
import { renderProgress } from "./progress-charts";

const statusEl = byId("data-status");

const LOAD_FAILED =
  "Your progress couldn't be loaded. Check your internet connection, then reload the page.";
const sessionsEl = byId("stat-sessions");
const eventsEl = byId("stat-events");
const minutesEl = byId("stat-minutes");
const sessionRowsEl = byId("session-rows");
const eventRowsEl = byId("event-rows");
const chartsEl = byId("progress-charts");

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

const UNFINISHED_SESSION_MS = 12 * 60 * 60 * 1000;

function sessionStatus(session: SessionRow): { label: string; ok: boolean } {
  if (!session.ended_at) {
    // A closed tab or a crash can leave a session that will never report its end.
    const startedAt = Date.parse(session.started_at ?? "");
    return Date.now() - startedAt > UNFINISHED_SESSION_MS
      ? { label: "Not finished", ok: false }
      : { label: "In progress", ok: false };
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
    tr.appendChild(cell(eventSummary(evt)));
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

  const [sessionsResult, eventsResult, progressResult] = await Promise.all([
    fetchMeSessions(),
    fetchMeEvents(),
    fetchMeProgress(),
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

  // The charts are extra: if they can't load, the tables still show.
  if (progressResult.status === 200 && progressResult.body) {
    if (!renderProgress(chartsEl, progressResult.body)) {
      chartsEl.textContent = "No games played in the last 90 days.";
    }
  } else {
    chartsEl.textContent =
      "The charts couldn't be loaded. Reload the page to try again.";
  }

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
