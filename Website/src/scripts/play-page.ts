import {
  forgetSignedInRole,
  rememberSignedInRole,
} from "../config/signed-in-role";
import { clearReturnFromSignIn, fetchMeSave, redirectToSignIn } from "./auth";
import { API_DISPLAY_URL } from "./config";
import { byId, maybeById, type StatusKind } from "./dom";
import { hasWebGlBuild } from "./webgl-build";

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
      "This link includes sign-in details, which isn't safe. Open Play from the menu instead.",
      "error",
    );
    return;
  }

  setStatus("Checking that you're signed in…");
  let result;
  try {
    result = await fetchMeSave();
  } catch (error) {
    console.error("Play failed to load:", error);
    setStatus(
      "The game couldn't be loaded. Check your internet connection, then reload the page.",
      "error",
    );
    return;
  }

  if (result.status === 401) {
    forgetSignedInRole("player");
    if (redirectToSignIn("play")) {
      setStatus("You're not signed in. Taking you to sign in…");
      return;
    }
    setStatus(
      "You signed in, but this browser isn't keeping you signed in. " +
        "Allow cookies for this site, then sign in again from your account page.",
      "error",
    );
    return;
  }
  clearReturnFromSignIn();
  rememberSignedInRole("player");

  if (result.status !== 200) {
    setStatus(
      "Your saved progress couldn't be loaded. Reload the page to try again.",
      "error",
    );
    return;
  }

  const playerId =
    result.body && result.body.playerId ? result.body.playerId : "";
  if (!playerId) {
    setStatus(
      "Your account couldn't be loaded. Sign out and sign in again.",
      "error",
    );
    return;
  }

  if (!(await hasWebGlBuild())) {
    setStatus(
      "The browser version of the game isn't available right now. You can still play in the VR headset.",
      "error",
    );
    if (missing) missing.hidden = false;
    return;
  }

  setStatus("Loading the game…", "ok");
  showPlayer();
}

byId("worker-url").textContent = API_DISPLAY_URL;
boot();
