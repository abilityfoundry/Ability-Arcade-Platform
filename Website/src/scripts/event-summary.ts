import type { EventRow } from "./api-types";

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
  attempts?: number;
  notesMissedWithoutTap?: number;
  noteCount?: number;
  failedMixCount?: number;
  xogoldAwarded?: number;
  optionCount?: number;
  variant?: number;
  easyMode?: boolean;
  flowersInLevel?: number;
  /** Cloudy Garden's name for `attempts` in builds before the field was unified. */
  rainAttempts?: number;
  rainMisses?: number;
  rainFrogHits?: number;
  flowersWatered?: number;
  flowerIndex?: number;
  moving?: boolean;
  levelElapsedSec?: number;
  pausedSec?: number;
  delta?: number;
  reason?: string;
  xogoldAfter?: number;
  result?: string;
  durationSec?: number;
}

function parsePayload(payloadJson: string | null): EventPayload | null {
  if (!payloadJson) return null;
  try {
    return JSON.parse(payloadJson) as EventPayload;
  } catch {
    return null;
  }
}

function seconds(value: number | undefined): string {
  return typeof value === "number" ? `${value.toFixed(0)}s` : "?";
}

function levelStartedSummary(game: string, p: EventPayload): string {
  switch (game) {
    case "monster_mash":
      return `target ${p.targetColor || "?"}, ${p.optionCount ?? "?"} options`;
    case "music_cafe":
      return `variant ${p.variant ?? 0}${p.easyMode ? ", easy mode" : ""}`;
    case "cloudy_garden":
      return `${p.flowersInLevel ?? "?"} flowers`;
    default:
      return "";
  }
}

function levelCompletedSummary(game: string, p: EventPayload): string {
  switch (game) {
    case "monster_mash":
      return (
        `${p.attempts ?? "?"} attempts` +
        (p.failedMixCount ? `, ${p.failedMixCount} failed mixes` : "") +
        (p.xogoldAwarded ? `, +${p.xogoldAwarded} xogold` : "")
      );
    case "music_cafe":
      return `${p.attempts ?? "?"} attempts, ${p.notesMissedWithoutTap ?? 0} missed, notes ${p.noteCount ?? "?"}`;
    case "cloudy_garden":
      return `${p.attempts ?? p.rainAttempts ?? "?"} attempts, ${(p.rainMisses ?? 0) + (p.rainFrogHits ?? 0)} missed, ${p.flowersInLevel ?? "?"} flowers`;
    default:
      return `${p.attempts ?? "?"} attempts`;
  }
}

/** Short, event-type-specific summary of the raw payload fields we actually collect. */
export function eventSummary(
  evt: Pick<EventRow, "game" | "event_type" | "payload_json">,
): string {
  const p = parsePayload(evt.payload_json);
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
      return levelCompletedSummary(evt.game, p);
    case "level_started":
      return levelStartedSummary(evt.game, p);
    case "level_abandoned":
      return `${p.reason || "?"}, ${p.attempts ?? 0} attempts, ${p.flowersWatered ?? 0} of ${p.flowersInLevel ?? "?"} flowers`;
    case "level_paused":
      return `${p.reason || "?"}, at ${seconds(p.levelElapsedSec)}`;
    case "level_resumed":
      return `after ${seconds(p.pausedSec)}`;
    case "garden_rain_attempt":
      return `${p.result || "?"}, ${p.flowersWatered ?? 0} flowers watered`;
    case "garden_cloud_toggle":
      return `${p.moving ? "started" : "stopped"} at ${seconds(p.levelElapsedSec)}`;
    case "garden_flower_bloomed":
      return `${p.flowersWatered ?? 0} of ${p.flowersInLevel ?? "?"} flowers, at ${seconds(p.levelElapsedSec)}`;
    case "xogold_changed":
      return `${(p.delta ?? 0) > 0 ? "+" : ""}${p.delta ?? "?"} (${p.reason || "?"}), balance ${p.xogoldAfter ?? "?"}`;
    case "session_ended":
      return `${p.result || "?"}, ${typeof p.durationSec === "number" ? p.durationSec.toFixed(0) + "s" : "?"}`;
    default:
      return "";
  }
}
