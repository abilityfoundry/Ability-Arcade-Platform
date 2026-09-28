import {
  exchangeFirebaseIdTokenForCaretaker,
  getTrackedPendingRequests,
  listCaretakerPlayers,
  logout,
  redirectIfPlayerSignedIn,
  redirectToCaretakerAccountOnce,
  watchAuth,
} from "./caretaker-auth";
import { byId, maybeById, type StatusKind } from "./dom";
import { deriveDisplayNameFromEmail } from "./session-exchange";

const statusEl = byId("page-status");
const signedInEl = byId("signed-in");
const headingEl = byId("welcome-heading");
const statPlayersEl = byId("stat-players");
const statPendingEl = byId("stat-pending");
const navLogoutButton = maybeById<HTMLButtonElement>("nav-logout");

function setStatus(text: string, kind: StatusKind = ""): void {
  statusEl.textContent = text;
  statusEl.className =
    "note auth-banner" + (kind ? ` auth-banner-${kind}` : "");
}

watchAuth(async (user) => {
  if (!user) {
    if (redirectToCaretakerAccountOnce("caretaker-dashboard")) return;
    setStatus(
      "You're not signed in as a Caretaker. Sign in from your Caretaker account page.",
      "error",
    );
    return;
  }

  setStatus("Checking that you're signed in…");
  try {
    const session = await exchangeFirebaseIdTokenForCaretaker(user);
    const displayName =
      deriveDisplayNameFromEmail(user.email) || user.email || "";
    headingEl.textContent = displayName
      ? `Welcome, ${displayName}`
      : "Your dashboard";
    signedInEl.hidden = false;
    setStatus("");

    statPendingEl.textContent = String(
      getTrackedPendingRequests(session.caretakerId).length,
    );

    const playersResult = await listCaretakerPlayers();
    if (playersResult.status === 200) {
      statPlayersEl.textContent = String(
        (playersResult.body?.players || []).length,
      );
    } else {
      statPlayersEl.textContent = "—";
    }
  } catch (error) {
    if (await redirectIfPlayerSignedIn()) return;
    setStatus(
      (error instanceof Error && error.message) ||
        "You couldn't be signed in just now. Try again in a moment.",
      "error",
    );
  }
});

if (navLogoutButton) {
  navLogoutButton.addEventListener("click", async () => {
    navLogoutButton.disabled = true;
    try {
      await logout();
    } finally {
      navLogoutButton.disabled = false;
    }
  });
}
