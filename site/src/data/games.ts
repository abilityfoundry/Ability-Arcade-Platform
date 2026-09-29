/** Single source for the game catalog: the home page, the Games page and dashboard labels all read this. */
export type Platform = "vr" | "web";

export interface Screenshot {
  src: string;
  width: number;
  height: number;
  /** What the scene shows, for someone who can't see it. */
  alt: string;
}

export interface Game {
  /** Matches the `game` field the Unity client sends to the API. */
  id: string;
  name: string;
  /** How a switch drives the game, in plain words. */
  howToPlay: string;
  description: string;
  platforms: Platform[];
  screenshot: Screenshot;
}

/*
  The browser-playable games come first, so a visitor who can't use a headset
  sees what they can play straight away.
*/
export const GAMES: Game[] = [
  {
    id: "monster_mash",
    name: "Monster Mash",
    howToPlay: "Step through the jars, then select one",
    description:
      "Mix jellies to brew the potion on the order, and see what monster you make along the way. A messy chemistry set that teaches cause and effect, where no combination is a wrong answer.",
    platforms: ["vr", "web"],
    screenshot: {
      src: "/img/games/monster-mash.webp",
      width: 2200,
      height: 969,
      alt: "A laboratory bench with jars of colored jelly and a yellow monster character.",
    },
  },
  {
    id: "music_cafe",
    name: "Music Café",
    howToPlay: "One press, in time with the music",
    description:
      "Press as each note reaches the target, and the whole café answers in color and sound. Timing practice that never feels like practice, with an easy mode that slows the notes down.",
    platforms: ["vr", "web"],
    screenshot: {
      src: "/img/games/music-cafe.webp",
      width: 2200,
      height: 967,
      alt: "A café interior with musical instruments and colored targets on a counter.",
    },
  },
  {
    id: "cloudy_garden",
    name: "Cloudy Garden",
    howToPlay: "Start and stop the cloud, then make it rain",
    description:
      "Steer the clouds, make it rain, and watch the garden bloom. Calm and unhurried, it builds focus and sustained attention without any rush.",
    platforms: ["vr"],
    screenshot: {
      src: "/img/games/cloudy-garden.webp",
      width: 2200,
      height: 963,
      alt: "A garden with cartoon flowers, trees, and a small house under a bright sky.",
    },
  },
  {
    id: "endless_runner",
    name: "Endless Runner",
    howToPlay: "Different presses jump, change lane, or shoot",
    description:
      "Race down a track through changing worlds, dodging whatever comes next. Fast and genuinely tense, it sharpens reaction time and switch timing without ever feeling like drill work.",
    platforms: ["vr"],
    screenshot: {
      src: "/img/games/endless-runner.webp",
      width: 2200,
      height: 964,
      alt: "A neon running track through space, with a planet and a score display ahead.",
    },
  },
  {
    id: "world_tour",
    name: "World Tour",
    howToPlay: "Choose answers with a switch; look at an arrow to move",
    description:
      "Drop into a street corner anywhere on earth, in full 360 degrees, and work out where you are. Part travel, part guessing game, and a real workout for memory and reasoning.",
    platforms: ["vr"],
    screenshot: {
      src: "/img/games/world-tour.webp",
      width: 2200,
      height: 963,
      alt: "A 360-degree street view of a busy city crossing with shop signs.",
    },
  },
];

export function gameLabel(gameId: string | null | undefined): string {
  return GAMES.find((g) => g.id === gameId)?.name ?? gameId ?? "";
}
