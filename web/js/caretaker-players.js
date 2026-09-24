import {
  cancelPlayerRequest,
  createPlayerRequest,
  exchangeFirebaseIdTokenForCaretaker,
  getTrackedPendingRequests,
  listCaretakerPlayers,
  logout,
  redirectIfPlayerSignedIn,
  redirectToCaretakerAccountOnce,
  removeCaretakerPlayer,
  trackPendingRequest,
  untrackPendingRequest,
  watchAuth,
} from "./caretaker-auth.js";

const statusEl = document.getElementById("page-status");
const signedInEl = document.getElementById("signed-in");
const navLogoutButton = document.getElementById("nav-logout");

const addForm = document.getElementById("add-player-form");
const emailInput = document.getElementById("player-email");
const addButton = document.getElementById("add-player-button");
const addStatusEl = document.getElementById("add-player-status");

const playersEmptyEl = document.getElementById("players-empty");
const playersListEl = document.getElementById("players-list");
const pendingEmptyEl = document.getElementById("pending-empty");
const pendingListEl = document.getElementById("pending-list");

let caretakerId = null;

function setStatus(text, kind) {
  statusEl.textContent = text;
  statusEl.className = "note auth-banner" + (kind ? ` auth-banner-${kind}` : "");
}

function setAddStatus(text, kind) {
  addStatusEl.textContent = text;
  addStatusEl.className = "note" + (kind ? ` auth-banner-${kind}` : "");
}

function friendlyError(result, fallback) {
  const message = result.body && result.body.message;
  return typeof message === "string" && message ? message : fallback;
}

function formatWhen(iso) {
  if (!iso) return "";
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return "";
  return new Intl.DateTimeFormat("en", { dateStyle: "medium", timeStyle: "short" }).format(date);
}

function cell(text) {
  const span = document.createElement("span");
  span.textContent = text;
  return span;
}

function renderPlayers(players) {
  playersListEl.replaceChildren();
  if (!players.length) {
    playersEmptyEl.hidden = false;
    playersListEl.hidden = true;
    return;
  }
  playersEmptyEl.hidden = true;
  playersListEl.hidden = false;

  for (const player of players) {
    const li = document.createElement("li");

    const info = document.createElement("div");
    info.className = "entity-info";
    const name = document.createElement("span");
    name.className = "entity-name";
    name.textContent = player.displayName || player.email || "Player";
    const meta = document.createElement("span");
    meta.className = "entity-meta";
    const metaParts = [];
    if (player.email) metaParts.push(player.email);
    if (player.lastPlatform) metaParts.push(`Last on ${player.lastPlatform === "vr" ? "VR" : "2D Web"}`);
    meta.textContent = metaParts.join(" · ") || "No activity yet";
    info.append(name, meta);

    const actions = document.createElement("div");
    actions.className = "entity-actions";
    const removeButton = document.createElement("button");
    removeButton.type = "button";
    removeButton.className = "btn btn-danger";
    removeButton.textContent = "Remove";
    removeButton.addEventListener("click", () => onRemovePlayer(player, removeButton));
    actions.appendChild(removeButton);

    li.append(info, actions);
    playersListEl.appendChild(li);
  }
}

function renderPending() {
  const pending = getTrackedPendingRequests(caretakerId);
  pendingListEl.replaceChildren();
  if (!pending.length) {
    pendingEmptyEl.hidden = false;
    pendingListEl.hidden = true;
    return;
  }
  pendingEmptyEl.hidden = true;
  pendingListEl.hidden = false;

  for (const req of pending) {
    const li = document.createElement("li");

    const info = document.createElement("div");
    info.className = "entity-info";
    const name = document.createElement("span");
    name.className = "entity-name";
    name.textContent = req.email;
    const meta = document.createElement("span");
    meta.className = "entity-meta";
    meta.textContent = `Sent ${formatWhen(req.createdAt)}`;
    info.append(name, meta);

    const actions = document.createElement("div");
    actions.className = "entity-actions";
    const tag = document.createElement("span");
    tag.className = "tag tag-pending";
    tag.textContent = "Pending";
    const cancelButton = document.createElement("button");
    cancelButton.type = "button";
    cancelButton.className = "btn btn-ghost";
    cancelButton.textContent = "Cancel";
    cancelButton.addEventListener("click", () => onCancelRequest(req, cancelButton));
    actions.append(tag, cancelButton);

    li.append(info, actions);
    pendingListEl.appendChild(li);
  }
}

async function loadPlayers() {
  const result = await listCaretakerPlayers();
  if (result.status === 200) {
    renderPlayers(result.body.players || []);
  }
}

async function onRemovePlayer(player, button) {
  const label = player.displayName || player.email || "this Player";
  if (!window.confirm(`Remove ${label}? This only removes the connection — their account and progress are not affected.`)) {
    return;
  }
  button.disabled = true;
  button.classList.add("is-loading");
  button.textContent = "Removing…";
  try {
    const result = await removeCaretakerPlayer(player.playerId);
    if (result.status === 200) {
      await loadPlayers();
    } else {
      window.alert(friendlyError(result, "Could not remove this Player. Please try again."));
      button.disabled = false;
      button.classList.remove("is-loading");
      button.textContent = "Remove";
    }
  } catch {
    window.alert("Could not remove this Player. Please try again.");
    button.disabled = false;
    button.classList.remove("is-loading");
    button.textContent = "Remove";
  }
}

async function onCancelRequest(req, button) {
  button.disabled = true;
  button.classList.add("is-loading");
  button.textContent = "Cancelling…";
  try {
    const result = await cancelPlayerRequest(req.requestId);
    // Treat "no longer pending" the same as success here — either way this
    // browser shouldn't keep showing it as an actionable pending request.
    if (result.status === 200 || result.status === 400) {
      untrackPendingRequest(caretakerId, req.requestId);
      renderPending();
      await loadPlayers();
    } else {
      window.alert(friendlyError(result, "Could not cancel this request. Please try again."));
      button.disabled = false;
      button.classList.remove("is-loading");
      button.textContent = "Cancel";
    }
  } catch {
    window.alert("Could not cancel this request. Please try again.");
    button.disabled = false;
    button.classList.remove("is-loading");
    button.textContent = "Cancel";
  }
}

addForm.addEventListener("submit", async (event) => {
  event.preventDefault();
  const email = emailInput.value.trim();
  if (!email) return;

  addButton.disabled = true;
  addButton.classList.add("is-loading");
  addButton.textContent = "Sending…";
  setAddStatus("Sending request…");

  try {
    const result = await createPlayerRequest(email);
    if (result.status === 200 || result.status === 201) {
      trackPendingRequest(caretakerId, result.body.requestId, email);
      renderPending();
      setAddStatus(
        result.status === 201 ? "Request sent. Waiting for the Player to approve it." : "Request already pending.",
        "ok"
      );
      emailInput.value = "";
    } else {
      setAddStatus(friendlyError(result, "Could not send that request."), "error");
    }
  } catch (error) {
    setAddStatus(error.message || "Could not send that request.", "error");
  } finally {
    addButton.disabled = false;
    addButton.classList.remove("is-loading");
    addButton.textContent = "Add Player";
  }
});

watchAuth(async (user) => {
  if (!user) {
    if (redirectToCaretakerAccountOnce("caretaker-players")) return;
    setStatus("Not signed in as a Caretaker. Sign in on Account first.", "error");
    return;
  }

  setStatus("Confirming Caretaker session…");
  try {
    const session = await exchangeFirebaseIdTokenForCaretaker(user);
    caretakerId = session.caretakerId;
    signedInEl.hidden = false;
    setStatus("");
    renderPending();
    await loadPlayers();
  } catch (error) {
    // The Firebase user is signed in, but exchanging for a Caretaker Worker
    // session failed — most likely this is actually a Player. Send them to
    // the Player experience instead of showing a Caretaker error.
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
