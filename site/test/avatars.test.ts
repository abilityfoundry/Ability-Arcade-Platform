/*
  Avatars on the website, without a browser: which square of a photo is
  kept, how the encoder falls back and steps down in quality to fit the
  API's limit, which picture each avatar shows, and the requests that
  change it.
*/
import { afterEach, describe, expect, it, vi } from "vitest";
import {
  AVATAR_MAX_BYTES,
  AvatarPhotoError,
  centreSquare,
  encodeAvatar,
} from "../src/scripts/avatar-image";
import {
  avatarSrc,
  removeAvatar,
  saveAvatarPreset,
  uploadAvatarPhoto,
} from "../src/scripts/avatars";
import { AVATAR_PRESETS, NO_AVATAR_SRC } from "../src/config/avatars";
import { isAvatar } from "../src/scripts/api-validation";

vi.mock("../src/scripts/config", () => ({ workerUrl: (path: string) => path }));
afterEach(() => vi.unstubAllGlobals());

const blob = (type: string, size: number) =>
  new Blob([new Uint8Array(size)], { type });

describe("centreSquare", () => {
  it.each([
    [3000, 2000, { sx: 500, sy: 0, side: 2000 }],
    [2000, 3000, { sx: 0, sy: 500, side: 2000 }],
    [256, 256, { sx: 0, sy: 0, side: 256 }],
    [101, 100, { sx: 0, sy: 0, side: 100 }],
  ])("%i×%i keeps %j", (w, h, square) => {
    expect(centreSquare(w, h)).toEqual(square);
  });
});

describe("encodeAvatar", () => {
  it("uses WebP when the browser encodes it", async () => {
    const encode = vi.fn(async (type: string) => blob(type, 20_000));
    const out = await encodeAvatar(encode);
    expect(out.type).toBe("image/webp");
    expect(encode).toHaveBeenCalledTimes(1);
  });

  it("falls back to JPEG when the browser quietly returns PNG for WebP", async () => {
    const encode = vi.fn(async (type: string) =>
      blob(type === "image/webp" ? "image/png" : type, 20_000),
    );
    const out = await encodeAvatar(encode);
    expect(out.type).toBe("image/jpeg");
    expect(encode.mock.calls.map((c) => c[0])).toEqual([
      "image/webp",
      "image/jpeg",
    ]);
  });

  it("lowers the quality until the file fits the limit", async () => {
    const encode = vi.fn(async (type: string, quality: number) =>
      blob(type, quality > 0.6 ? AVATAR_MAX_BYTES + 1 : AVATAR_MAX_BYTES),
    );
    const out = await encodeAvatar(encode);
    expect(out.size).toBe(AVATAR_MAX_BYTES);
    expect(encode.mock.calls.map((c) => c[1])).toEqual([0.85, 0.7, 0.55]);
  });

  it("gives up with a message when nothing fits", async () => {
    await expect(
      encodeAvatar(async (type) => blob(type, AVATAR_MAX_BYTES + 1)),
    ).rejects.toBeInstanceOf(AvatarPhotoError);
    await expect(encodeAvatar(async () => null)).rejects.toBeInstanceOf(
      AvatarPhotoError,
    );
  });
});

describe("avatarSrc", () => {
  it("shows the built-in picture, the photo, or the placeholder", () => {
    expect(avatarSrc({ kind: "preset", preset: 3 })).toBe(
      "/avatars/preset-3.svg",
    );
    expect(avatarSrc({ kind: "photo", url: "/v1/avatars/abc" })).toBe(
      "/v1/avatars/abc",
    );
    expect(avatarSrc(null)).toBe(NO_AVATAR_SRC);
    expect(avatarSrc({ kind: "preset", preset: 9 })).toBe(NO_AVATAR_SRC);
  });

  it("has five built-in pictures, numbered 1-5, each with a spoken name", () => {
    expect(AVATAR_PRESETS.map((p) => p.preset)).toEqual([1, 2, 3, 4, 5]);
    for (const p of AVATAR_PRESETS) {
      expect(p.label.length).toBeGreaterThan(0);
      expect(p.src).toBe(`/avatars/preset-${p.preset}.svg`);
    }
  });
});

describe("isAvatar", () => {
  it.each([
    null,
    { kind: "preset", preset: 1 },
    { kind: "preset", preset: 5 },
    { kind: "photo", url: "/v1/avatars/abc" },
  ])("accepts %j", (value) => expect(isAvatar(value)).toBe(true));

  it.each([
    undefined,
    { kind: "preset", preset: 0 },
    { kind: "preset", preset: 6 },
    { kind: "preset", preset: "2" },
    { kind: "photo", url: "https://elsewhere.example/x.png" },
    { kind: "other" },
  ])("refuses %j", (value) => expect(isAvatar(value)).toBe(false));
});

describe("requests", () => {
  function stubFetch(body: unknown = { avatar: null }, status = 200) {
    const fetchMock = vi.fn(
      async () => new Response(JSON.stringify(body), { status }),
    );
    vi.stubGlobal("fetch", fetchMock);
    return fetchMock;
  }

  it("a Player saves a built-in picture as JSON, with the session cookie", async () => {
    const fetchMock = stubFetch({ avatar: { kind: "preset", preset: 2 } });
    const result = await saveAvatarPreset("player", 2);
    expect(result.body?.avatar).toEqual({ kind: "preset", preset: 2 });
    expect(fetchMock).toHaveBeenCalledWith("/v1/me/avatar", {
      method: "PUT",
      credentials: "include",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ preset: 2 }),
    });
  });

  it("a Caretaker uploads a photo with its own type", async () => {
    const fetchMock = stubFetch();
    const photo = blob("image/webp", 100);
    await uploadAvatarPhoto("caretaker", photo);
    expect(fetchMock).toHaveBeenCalledWith("/v1/caretaker/avatar", {
      method: "PUT",
      credentials: "include",
      headers: { "Content-Type": "image/webp" },
      body: photo,
    });
  });

  it("removes, and passes the API's error through", async () => {
    const fetchMock = stubFetch(
      { error: "image_too_large", message: "Too big." },
      413,
    );
    const result = await removeAvatar("player");
    expect(fetchMock).toHaveBeenCalledWith("/v1/me/avatar", {
      method: "DELETE",
      credentials: "include",
    });
    expect(result.status).toBe(413);
    expect(result.error?.message).toBe("Too big.");
  });
});
