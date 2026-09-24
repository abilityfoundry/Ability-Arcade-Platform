import {
  exchangeFirebaseIdTokenForCaretaker,
  getTrackedPendingRequests,
  listCaretakerPlayers,
  logout,
  redirectIfPlayerSignedIn,
  redirectToCaretakerAccountOnce,
  watchAuth,
} from "./caretaker-auth.js";
import { deriveDisplayNameFromEmail } from "./session-exchange.js";

const statusEl = document.getElementById("page-status");
const signedInEl = document.getElementById("signed-in");
const headingEl = document.getElementById("welcome-heading");
const statPlayersEl = document.getElementById("stat-players");
const statPendingEl = document.getElementById("stat-pending");
const navLogoutButton = document.getElementById("nav-logout");

function setStatus(text, kind) {
  statusEl.textContent = text;
  statusEl.className = "note auth-banner" + (kind ? ` auth-banner-${kind}` : "");
}

watchAuth(async (user) => {
  if (!user) {
    if (redirectToCaretakerAccountOnce("caretaker-dashboard")) return;
    setStatus("Not signed in as a Caretaker. Sign in on Account first.", "error");
    return;
  }

  setStatus("Confirming Caretaker session…");
  try {
    const session = await exchangeFirebaseIdTokenForCaretaker(user);
    const displayName = deriveDisplayNameFromEmail(user.email) || user.email || "";
    headingEl.textContent = displayName ? `Welcome, ${displayName}` : "Caretaker Dashboard";
    signedInEl.hidden = false;
    setStatus("");

    statPendingEl.textContent = String(getTrackedPendingRequests(session.caretakerId).length);

    const playersResult = await listCaretakerPlayers();
    if (playersResult.status === 200) {
      statPlayersEl.textContent = String((playersResult.body.players || []).length);
    } else {
      statPlayersEl.textContent = "—";
    }
  } catch (error) {
    if (await redirectIfPlayerSignedIn()) return;
    setStatus(error.message || "Could not confirm your Caretaker session.", "error");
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
