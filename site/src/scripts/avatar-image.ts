/*
  Shrinks a chosen photo in the browser before it's uploaded as an avatar.

  The API doesn't resize images; it accepts only a small square still image
  (cloudflare/worker/README.md, "Avatars"). So the page crops the photo to a
  centred square, scales it to 256×256, and encodes it as WebP, or JPEG where
  the browser can't encode WebP. Drawing it onto a canvas also drops the
  photo's metadata (including any GPS location), and createImageBitmap
  applies its EXIF orientation first, so it isn't sideways afterwards.
*/

/** Pixels on each side of an uploaded avatar. */
const AVATAR_SIDE = 256;
/** The API's upload limit (avatarImage.ts AVATAR_MAX_BYTES). */
export const AVATAR_MAX_BYTES = 128 * 1024;
/** Qualities tried in order until the file fits the limit. */
const QUALITIES = [0.85, 0.7, 0.55, 0.4];

/** The error a page shows when a photo can't be used. */
export class AvatarPhotoError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "AvatarPhotoError";
  }
}

/** The centred square to take from a width × height image. */
export function centreSquare(
  width: number,
  height: number,
): { sx: number; sy: number; side: number } {
  const side = Math.min(width, height);
  return {
    sx: Math.floor((width - side) / 2),
    sy: Math.floor((height - side) / 2),
    side,
  };
}

/** Encodes the prepared canvas as `type` at `quality`; null if it can't. */
export type Encoder = (type: string, quality: number) => Promise<Blob | null>;

/**
 * WebP if the browser encodes it (it quietly returns PNG when it can't),
 * otherwise JPEG; the highest quality that fits the limit.
 */
export async function encodeAvatar(encode: Encoder): Promise<Blob> {
  const probe = await encode("image/webp", QUALITIES[0]);
  const type = probe?.type === "image/webp" ? "image/webp" : "image/jpeg";
  for (const quality of QUALITIES) {
    const blob =
      type === "image/webp" && quality === QUALITIES[0]
        ? probe
        : await encode(type, quality);
    if (blob && blob.type === type && blob.size <= AVATAR_MAX_BYTES)
      return blob;
  }
  throw new AvatarPhotoError(
    "This photo couldn't be made small enough. Try a different photo.",
  );
}

/** The chosen file, ready to upload: square, 256×256, WebP or JPEG. */
export async function shrinkPhoto(file: Blob): Promise<Blob> {
  let bitmap: ImageBitmap;
  try {
    bitmap = await createImageBitmap(file, { imageOrientation: "from-image" });
  } catch {
    throw new AvatarPhotoError(
      "This file can't be opened as a picture here. Try a JPEG or PNG photo.",
    );
  }
  const canvas = document.createElement("canvas");
  canvas.width = AVATAR_SIDE;
  canvas.height = AVATAR_SIDE;
  const context = canvas.getContext("2d");
  if (!context) {
    bitmap.close();
    throw new AvatarPhotoError(
      "This browser can't prepare the photo. Try another browser.",
    );
  }
  // White behind a transparent picture, which JPEG can't keep.
  context.fillStyle = "#ffffff";
  context.fillRect(0, 0, AVATAR_SIDE, AVATAR_SIDE);
  context.imageSmoothingQuality = "high";
  const { sx, sy, side } = centreSquare(bitmap.width, bitmap.height);
  context.drawImage(bitmap, sx, sy, side, side, 0, 0, AVATAR_SIDE, AVATAR_SIDE);
  bitmap.close();

  return encodeAvatar(
    (type, quality) =>
      new Promise((resolve) => canvas.toBlob(resolve, type, quality)),
  );
}
