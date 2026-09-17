import { clearAccountRedirectGuard, fetchMeEvents, fetchMeSessions, fetchMeSummary, redirectToAccountOnce } from "./auth.js";

const statusEl = document.getElementById("data-status");
const sessionsEl = document.getElementById("stat-sessions");
const eventsEl = document.getElementById("stat-events");
const minutesEl = document.getElementById("stat-minutes");
const sessionRowsEl = document.getElementById("session-rows");
const eventRowsEl = document.getElementById("event-rows");

const GAME_LABELS = {
  monster_mash: "Monster Mash",
  music_cafe: "Music Café",
  cloudy_garden: "Cloudy Garden",
  endless_runner: "Endless Runner",
};

function gameLabel(gameId) {
  return GAME_LABELS[gameId] || gameId || "";
}

function eventTypeLabel(eventType) {
  if (!eventType) return "";
  return eventType.replace(/_/g, " ").replace(/\b\w/g, (c) => c.toUpperCase());
}

function platformLabel(platform) {
  return platform === "vr" ? "VR" : "2D Web";
}

function formatWhen(iso) {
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

function formatMinutes(durationSec) {
  if (durationSec === null || durationSec === undefined) {
    return "—";
  }
  return String(Math.round((durationSec / 60) * 10) / 10);
}

function formatLevelRange(startLevel, endLevel) {
  if (startLevel === null && endLevel === null) {
    return "—";
  }
  const start = startLevel === null || startLevel === undefined ? "—" : String(startLevel);
  const end = endLevel === null || endLevel === undefined ? "—" : String(endLevel);
  return `${start} → ${end}`;
}

function sessionStatus(session) {
  if (!session.ended_at) {
    return { label: "In progress", ok: false };
  }
  if (session.result === "abandoned") {
    return { label: "Abandoned", ok: false };
  }
  return { label: "Completed", ok: true };
}

function cell(text) {
  const td = document.createElement("td");
  td.textContent = text;
  return td;
}

function tag(text, ok) {
  const span = document.createElement("span");
  span.className = ok ? "tag tag-ok" : "tag";
  span.textContent = text;
  return span;
}

function renderSessions(sessions) {
  sessionRowsEl.replaceChildren();
  for (const session of sessions) {
    const tr = document.createElement("tr");
    tr.appendChild(cell(formatWhen(session.started_at)));

    const platformTd = document.createElement("td");
    platformTd.appendChild(tag(platformLabel(session.platform), session.platform === "vr"));
    tr.appendChild(platformTd);

    tr.appendChild(cell(gameLabel(session.game)));
    tr.appendChild(cell(formatMinutes(session.duration_sec)));
    tr.appendChild(cell(formatLevelRange(session.start_level, session.end_level)));

    const statusTd = document.createElement("td");
    const status = sessionStatus(session);
    statusTd.appendChild(tag(status.label, status.ok));
    tr.appendChild(statusTd);

    sessionRowsEl.appendChild(tr);
  }
}

const EVENTS_SHOWN = 40;

function parsePayload(evt) {
  if (!evt.payload_json) return null;
  try {
    return JSON.parse(evt.payload_json);
  } catch {
    return null;
  }
}

/** Short, event-type-specific summary of the raw payload fields we actually collect. */
function payloadSummary(evt) {
  const p = parsePayload(evt);
  if (!p) return "";

  switch (evt.event_type) {
    case "mash_attempt":
      return `${p.firstColor || "?"} + ${p.secondColor || "?"} → ${p.resultColor || "?"}` +
        ` (target ${p.targetColor || "?"}) — ${p.isMatch ? "match" : "no match"}`;
    case "cafe_note_hit":
      return `note ${p.noteIndex ?? "?"} (${p.noteType || "?"}) — grade ${p.grade ?? "?"}` +
        `, timing error ${typeof p.timingError === "number" ? p.timingError.toFixed(2) : "?"}` +
        (p.wasPressed === false ? " (missed, not pressed)" : "");
    case "level_completed":
      if (typeof p.hitGrades !== "undefined") {
        return `${p.attempts ?? "?"} attempts, ${p.notesMissedWithoutTap ?? 0} missed, notes ${p.noteCount ?? "?"}`;
      }
      return `${p.attempts ?? "?"} attempts` +
        (p.failedMixCount ? `, ${p.failedMixCount} failed mixes` : "") +
        (p.xogoldAwarded ? `, +${p.xogoldAwarded} xogold` : "");
    case "level_started":
      return typeof p.optionCount !== "undefined"
        ? `target ${p.targetColor || "?"}, ${p.optionCount} options`
        : `variant ${p.variant ?? 0}${p.easyMode ? ", easy mode" : ""}`;
    case "xogold_changed":
      return `${p.delta > 0 ? "+" : ""}${p.delta ?? "?"} (${p.reason || "?"}), balance ${p.xogoldAfter ?? "?"}`;
    case "session_ended":
      return `${p.result || "?"}, ${typeof p.durationSec === "number" ? p.durationSec.toFixed(0) + "s" : "?"}`;
    default:
      return "";
  }
}

function renderEvents(events) {
  eventRowsEl.replaceChildren();
  for (const evt of events.slice(0, EVENTS_SHOWN)) {
    const tr = document.createElement("tr");
    tr.appendChild(cell(formatWhen(evt.timestamp)));
    tr.appendChild(cell(gameLabel(evt.game)));
    tr.appendChild(cell(eventTypeLabel(evt.event_type)));
    tr.appendChild(cell(evt.level === null || evt.level === undefined ? "—" : String(evt.level)));
    tr.appendChild(cell(payloadSummary(evt)));
    eventRowsEl.appendChild(tr);
  }
}

function totalMinutes(sessions) {
  const total = sessions.reduce((sum, s) => sum + (typeof s.duration_sec === "number" ? s.duration_sec : 0), 0);
  return Math.round(total / 60);
}

async function boot() {
  let summaryResult;
  try {
    summaryResult = await fetchMeSummary();
  } catch (error) {
    statusEl.textContent = error.message || String(error);
    return;
  }

  if (summaryResult.status === 401) {
    if (redirectToAccountOnce("dashboard.html")) {
      statusEl.textContent = "Not signed in. Redirecting to Account…";
      return;
    }
    statusEl.textContent =
      "Still not authenticated after returning from Account. This browser is likely blocking the " +
      "cross-site Worker session cookie (third-party cookies / Safari / Incognito). See Account for details.";
    return;
  }
  clearAccountRedirectGuard();

  if (summaryResult.status !== 200) {
    statusEl.textContent = `GET /v1/me/summary failed (${summaryResult.status}).`;
    return;
  }

  const [sessionsResult, eventsResult] = await Promise.all([fetchMeSessions(), fetchMeEvents()]);
  const sessions = sessionsResult.status === 200 && sessionsResult.body ? sessionsResult.body.sessions || [] : [];
  const events = eventsResult.status === 200 && eventsResult.body ? eventsResult.body.events || [] : [];

  sessionsEl.textContent = String(summaryResult.body.sessionCount ?? sessions.length);
  eventsEl.textContent = String(summaryResult.body.eventCount ?? events.length);
  minutesEl.textContent = String(totalMinutes(sessions));

  renderSessions(sessions);
  renderEvents(events);

  const shownEvents = Math.min(events.length, EVENTS_SHOWN);
  statusEl.textContent = `Signed in as ${summaryResult.body.playerId}. Showing ${sessions.length} most recent session(s) ` +
    `and ${shownEvents} of the ${events.length} most recently fetched event(s) (${summaryResult.body.eventCount ?? "?"} total).`;
}

boot().catch((error) => {
  statusEl.textContent = error.message || String(error);
});
