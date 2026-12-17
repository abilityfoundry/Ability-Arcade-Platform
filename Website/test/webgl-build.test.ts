import { describe, expect, it, vi } from "vitest";
import { hasWebGlBuild } from "../src/scripts/webgl-build";

function buildHtml(loader: string): string {
  return `<canvas id="unity-canvas"></canvas><script>var loaderUrl = buildUrl + "/${loader}";</script>`;
}

describe("WebGL build availability", () => {
  it.each(["game.loader.js", "a1234567890b.loader.js"])(
    "checks the actual loader %s without depending on a previous build",
    async (loader) => {
      const fetchImpl = vi
        .fn<typeof fetch>()
        .mockResolvedValueOnce(new Response(buildHtml(loader)))
        .mockResolvedValueOnce(new Response(null, { status: 200 }));
      expect(await hasWebGlBuild(fetchImpl)).toBe(true);
      expect(fetchImpl).toHaveBeenNthCalledWith(2, `/game/Build/${loader}`, {
        method: "HEAD",
        cache: "no-store",
      });
    },
  );

  it("rejects a missing HTML build", async () => {
    const fetchImpl = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(new Response(null, { status: 404 }));
    expect(await hasWebGlBuild(fetchImpl)).toBe(false);
    expect(fetchImpl).toHaveBeenCalledTimes(1);
  });

  it("rejects a missing current loader even if the page exists", async () => {
    const fetchImpl = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(new Response(buildHtml("abc.loader.js")))
      .mockResolvedValueOnce(new Response(null, { status: 404 }));
    expect(await hasWebGlBuild(fetchImpl)).toBe(false);
  });

  it.each([
    "../escape.loader.js",
    "https://example.com/game.loader.js",
    "{{{ LOADER_FILENAME }}}",
  ])("does not request an invalid loader path %s", async (loader) => {
    const fetchImpl = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(new Response(buildHtml(loader)));
    expect(await hasWebGlBuild(fetchImpl)).toBe(false);
    expect(fetchImpl).toHaveBeenCalledTimes(1);
  });

  it("handles an unavailable server", async () => {
    const fetchImpl = vi
      .fn<typeof fetch>()
      .mockRejectedValue(new Error("offline"));
    expect(await hasWebGlBuild(fetchImpl)).toBe(false);
  });
});
