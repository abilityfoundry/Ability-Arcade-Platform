/**
 * The five built-in avatars, the "arcade badges": a white symbol on a
 * strong colour, each a different shape. The number is what the API stores
 * ({ kind: "preset", preset }); the companion app and the headset ship the
 * same five pictures under the same numbers, so a number must always mean
 * the same picture. The label is its spoken name in the picker.
 */
export interface AvatarPreset {
  preset: number;
  label: string;
  src: string;
}

export const AVATAR_PRESETS: readonly AvatarPreset[] = [
  { preset: 1, label: "Game controller", src: "/avatars/preset-1.svg" },
  { preset: 2, label: "Music notes", src: "/avatars/preset-2.svg" },
  { preset: 3, label: "Flower", src: "/avatars/preset-3.svg" },
  { preset: 4, label: "Rocket", src: "/avatars/preset-4.svg" },
  { preset: 5, label: "Star", src: "/avatars/preset-5.svg" },
];

/** Shown for an account with no avatar. */
export const NO_AVATAR_SRC = "/avatars/none.svg";
