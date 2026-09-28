/** Single source for the game catalog: the Games page and dashboard labels both read this. */
export type Platform = "vr" | "web";

export interface Game {
  /** Matches the `game` field the Unity client sends to the API. */
  id: string;
  name: string;
  /** How the game is played with a switch, e.g. "One tap" or "Multi-react". */
  inputStyle: string;
  blurb: string;
  platforms: Platform[];
}

export const GAMES: Game[] = [
  {
    id: "monster_mash",
    name: "Monster Mash",
    inputStyle: "Regular",
    blurb:
      "Mix coloured jellies to match a target potion. Cause and effect, no wrong combination.",
    platforms: ["vr", "web"],
  },
  {
    id: "music_cafe",
    name: "Music Café",
    inputStyle: "One tap",
    blurb:
      "Press as notes reach the target. Timing practice that does not feel like drill work.",
    platforms: ["vr", "web"],
  },
  {
    id: "cloudy_garden",
    name: "Cloudy Garden",
    inputStyle: "Regular",
    blurb:
      "Steer clouds, make it rain, watch the garden bloom. Unhurried attention.",
    platforms: ["vr"],
  },
  {
    id: "endless_runner",
    name: "Endless Runner",
    inputStyle: "Multi-react",
    blurb: "Jump, change lane, or shoot. Reaction time on a rail.",
    platforms: ["vr"],
  },
  {
    id: "world_tour",
    name: "World Tour",
    inputStyle: "Explore",
    blurb: "Street View panoramas and a guessing game. Headset-only for now.",
    platforms: ["vr"],
  },
];

export function gameLabel(gameId: string | null | undefined): string {
  return GAMES.find((g) => g.id === gameId)?.name ?? gameId ?? "";
}
