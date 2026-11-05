import { describe, expect, it } from "vitest";
import { eventSummary } from "../src/scripts/event-summary";

function summary(game: string, event_type: string, payload: object): string {
  return eventSummary({
    game,
    event_type,
    payload_json: JSON.stringify(payload),
  });
}

describe("eventSummary", () => {
  it("summarizes a Cloudy Garden level from its own fields", () => {
    expect(
      summary("cloudy_garden", "level_completed", {
        attempts: 5,
        rainMisses: 2,
        flowersInLevel: 3,
      }),
    ).toBe("5 attempts, 2 missed, 3 flowers");
    expect(
      summary("cloudy_garden", "level_started", { flowersInLevel: 3 }),
    ).toBe("3 flowers");
  });

  it("still reads rainAttempts from older Cloudy Garden builds", () => {
    expect(
      summary("cloudy_garden", "level_completed", {
        rainAttempts: 4,
        rainMisses: 1,
        flowersInLevel: 2,
      }),
    ).toBe("4 attempts, 1 missed, 2 flowers");
  });

  it("keeps the Monster Mash and Music Cafe summaries", () => {
    expect(
      summary("monster_mash", "level_completed", {
        attempts: 3,
        failedMixCount: 1,
        xogoldAwarded: 10,
      }),
    ).toBe("3 attempts, 1 failed mixes, +10 xogold");
    expect(
      summary("monster_mash", "level_started", {
        targetColor: "Purple",
        optionCount: 4,
      }),
    ).toBe("target Purple, 4 options");
    expect(
      summary("music_cafe", "level_completed", {
        attempts: 7,
        hitGrades: [],
        notesMissedWithoutTap: 2,
        noteCount: 9,
      }),
    ).toBe("7 attempts, 2 missed, notes 9");
    expect(
      summary("music_cafe", "level_started", { variant: 1, easyMode: true }),
    ).toBe("variant 1, easy mode");
  });

  it("returns nothing for a payload it cannot read", () => {
    expect(
      eventSummary({
        game: "cloudy_garden",
        event_type: "level_completed",
        payload_json: "not json",
      }),
    ).toBe("");
  });
});
