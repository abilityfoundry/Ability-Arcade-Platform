/** Check the loader named by this build, including Unity's content-hashed names. */
export async function hasWebGlBuild(
  fetchImpl: typeof fetch = fetch,
): Promise<boolean> {
  try {
    const response = await fetchImpl("/game/index.html", { cache: "no-store" });
    if (!response.ok) return false;
    const html = await response.text();
    if (!/createUnityInstance|unity-canvas/.test(html)) return false;
    const loader = html.match(
      /\bvar\s+loaderUrl\s*=\s*buildUrl\s*\+\s*["']\/([a-zA-Z0-9._-]+\.loader\.js)["']/,
    );
    if (!loader) return false;
    const loaderResponse = await fetchImpl(`/game/Build/${loader[1]}`, {
      method: "HEAD",
      cache: "no-store",
    });
    return loaderResponse.ok;
  } catch {
    return false;
  }
}
