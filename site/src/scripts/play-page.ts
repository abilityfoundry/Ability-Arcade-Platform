import {
  clearAccountRedirectGuard,
  fetchMeSave,
  redirectToAccountOnce,
} from "./auth";
import { API_DISPLAY_URL } from "./config";
import { byId, errorMessage, maybeById, type StatusKind } from "./dom";

const statusEl = maybeById("play-status");
const frame = maybeById("play-frame");
const iframe = maybeById<HTMLIFrameElement>("play-iframe");
const missing = maybeById("play-missing");

function setStatus(text: string, kind: StatusKind = ""): void {
  if (!statusEl) return;
  statusEl.textContent = text;
  statusEl.className =
    "note auth-banner" + (kind ? ` auth-banner-${kind}` : "");
}

function hasTokenInUrl(): boolean {
  return /token|idToken|uid=/i.test(location.search + location.hash);
}

async function hasWebGlBuild(): Promise<boolean> {
  try {
    // The Unity template loads data/framework/wasm from R2 (remoteAssetsUrl in
    // game/index.html); only the loader is served from this site.
    const [htmlResponse, loaderResponse] = await Promise.all([
      fetch("/game/index.html", { cache: "no-store" }),
      fetch("/game/Build/game.loader.js", {
        method: "HEAD",
        cache: "no-store",
      }),
    ]);
    if (!htmlResponse.ok || !loaderResponse.ok) return false;
    const html = await htmlResponse.text();
    return /createUnityInstance|unity-canvas/.test(html);
  } catch {
    return false;
  }
}

function showPlayer(): void {
  if (missing) missing.hidden = true;
  if (frame) frame.hidden = false;
  if (iframe && !iframe.getAttribute("src")) {
    iframe.src = "/game/";
  }
}

async function boot(): Promise<void> {
  if (hasTokenInUrl()) {
    setStatus(
      "Refusing to load Play: auth tokens must not appear in the URL.",
      "error",
    );
    return;
  }

  setStatus("Checking website Worker session…");
  let result;
  try {
    result = await fetchMeSave();
  } catch (error) {
    setStatus(errorMessage(error), "error");
    return;
  }

  if (result.status === 401) {
    if (redirectToAccountOnce("play")) {
      setStatus("Not signed in. Redirecting to Account…");
      return;
    }
    setStatus(
      "Still not authenticated after returning from Account. This browser may be blocking cookies " +
        "for this site. See Account for details.",
      "error",
    );
    return;
  }
  clearAccountRedirectGuard();

  if (result.status !== 200) {
    setStatus(`GET /v1/me/save failed (${result.status}).`, "error");
    return;
  }

  const playerId =
    result.body && result.body.playerId ? result.body.playerId : "";
  if (!playerId) {
    setStatus("Worker session did not return playerId.", "error");
    return;
  }

  if (!(await hasWebGlBuild())) {
    setStatus(
      `Signed in as ${playerId}. WebGL build is not in site/public/game/ yet. Use Unity menu Build → WebGL.`,
      "error",
    );
    if (missing) missing.hidden = false;
    return;
  }

  setStatus(`Signed in. Loading WebGL for Worker playerId ${playerId}.`, "ok");
  showPlayer();
}

byId("worker-url").textContent = API_DISPLAY_URL;
boot();
