import { refreshTasks, startTasks, stopTasks } from "./caretaker-tasks";
import type { ApiResult, CaretakerPlayer } from "./api-types";
import { avatarImage } from "./avatars";
import {
  cancelPlayerRequest,
  clearCaretakerReturnFromSignIn,
  createPlayerRequest,
  exchangeFirebaseIdTokenForCaretaker,
  fetchPlayerProgress,
  getTrackedPendingRequests,
  listCaretakerPlayers,
  redirectIfPlayerSignedIn,
  redirectToCaretakerSignIn,
  removeCaretakerPlayer,
  trackPendingRequest,
  untrackPendingRequest,
  watchAuth,
  type TrackedPendingRequest,
} from "./caretaker-auth";
import { forgetSignedInRole } from "../config/signed-in-role";
import { byId, type StatusKind } from "./dom";
import { formatWhen } from "./format";
import { renderProgress } from "./progress-charts";

const statusEl = byId("page-status");
const signedInEl = byId("signed-in");

const addForm = byId<HTMLFormElement>("add-player-form");
const emailInput = byId<HTMLInputElement>("player-email");
const addButton = byId<HTMLButtonElement>("add-player-button");
const addStatusEl = byId("add-player-status");

const playersEmptyEl = byId("players-empty");
const playersListEl = byId("players-list");
const pendingEmptyEl = byId("pending-empty");
const pendingListEl = byId("pending-list");

/** Set once the Caretaker session is confirmed; the page is hidden until then. */
let caretakerId = "";

function setStatus(text: string, kind: StatusKind = ""): void {
  statusEl.textContent = text;
  statusEl.className =
    "note auth-banner" + (kind ? ` auth-banner-${kind}` : "");
}

function setAddStatus(text: string, kind: StatusKind = ""): void {
  addStatusEl.textContent = text;
  addStatusEl.className = "note" + (kind ? ` auth-banner-${kind}` : "");
}

function friendlyError(result: ApiResult<unknown>, fallback: string): string {
  const message = result.error?.message;
  return typeof message === "string" && message ? message : fallback;
}

function messageOr(error: unknown, fallback: string): string {
  return (error instanceof Error && error.message) || fallback;
}

function renderPlayers(players: CaretakerPlayer[]): void {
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
    const metaParts: string[] = [];
    // The email is the name when there's no display name; don't repeat it.
    if (player.email && player.displayName) metaParts.push(player.email);
    if (player.lastPlatform)
      metaParts.push(
        `Last played ${player.lastPlatform === "vr" ? "in the VR headset" : "in the browser"}`,
      );
    meta.textContent = metaParts.join(". ") || "Hasn't played yet";
    info.append(name, meta);
    const who = document.createElement("div");
    who.className = "entity-who";
    who.append(avatarImage(player.avatar), info);

    const actions = document.createElement("div");
    actions.className = "entity-actions";
    const removeButton = document.createElement("button");
    removeButton.type = "button";
    removeButton.className = "btn btn-danger";
    removeButton.textContent = "Remove";
    // The visible word plus whose row it is, so a list of controls read out
    // of context still says which player each button removes.
    removeButton.setAttribute(
      "aria-label",
      `Remove ${player.displayName || player.email || "this player"}`,
    );
    removeButton.addEventListener("click", () =>
      onRemovePlayer(player, removeButton),
    );
    const playerName = player.displayName || player.email || "this player";
    const panel = document.createElement("div");
    panel.className = "player-progress";
    panel.id = `progress-${player.playerId}`;
    panel.hidden = true;
    const progressButton = document.createElement("button");
    progressButton.type = "button";
    progressButton.className = "btn btn-ghost";
    progressButton.textContent = "Progress";
    progressButton.setAttribute("aria-label", `Progress of ${playerName}`);
    progressButton.setAttribute("aria-expanded", "false");
    progressButton.setAttribute("aria-controls", panel.id);
    progressButton.addEventListener("click", () =>
      toggleProgress(player.playerId, progressButton, panel),
    );
    actions.append(progressButton, removeButton);

    li.append(who, actions, panel);
    playersListEl.appendChild(li);
  }
}

/** Opens or closes a player's charts, loading them fresh each time they open. */
async function toggleProgress(
  playerId: string,
  button: HTMLButtonElement,
  panel: HTMLElement,
): Promise<void> {
  const open = button.getAttribute("aria-expanded") !== "true";
  button.setAttribute("aria-expanded", String(open));
  panel.hidden = !open;
  if (!open) return;
  panel.textContent = "Loading…";
  try {
    const result = await fetchPlayerProgress(playerId);
    if (result.status !== 200 || !result.body) throw new Error();
    if (!renderProgress(panel, result.body, 3)) {
      panel.textContent = "No games played in the last 90 days.";
    }
  } catch {
    panel.textContent = "The charts couldn't be loaded. Try again in a moment.";
  }
}

function renderPending(): void {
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
    cancelButton.textContent = "Cancel request";
    cancelButton.setAttribute("aria-label", `Cancel request to ${req.email}`);
    cancelButton.addEventListener("click", () =>
      onCancelRequest(req, cancelButton),
    );
    actions.append(tag, cancelButton);

    li.append(info, actions);
    pendingListEl.appendChild(li);
  }
}

async function loadPlayers(): Promise<void> {
  const result = await listCaretakerPlayers();
  if (result.status === 200) {
    renderPlayers(result.body?.players || []);
  }
}

/**
 * Reloads the list after a remove or cancel has already succeeded. Never
 * throws: a failure here must not be reported as the change itself failing,
 * because the change was saved.
 */
async function refreshPlayersAfterChange(): Promise<void> {
  try {
    await loadPlayers();
  } catch {
    setStatus(
      "Your change was saved, but the player list couldn’t be refreshed. Reload the page to see it.",
      "error",
    );
  }
}

function resetButton(button: HTMLButtonElement, label: string): void {
  button.disabled = false;
  button.classList.remove("is-loading");
  button.textContent = label;
}

async function onRemovePlayer(
  player: CaretakerPlayer,
  button: HTMLButtonElement,
): Promise<void> {
  const label = player.displayName || player.email || "this Player";
  if (
    !window.confirm(
      `Remove ${label}? This only removes your connection to them. Their account and progress aren't affected.`,
    )
  ) {
    return;
  }
  button.disabled = true;
  button.classList.add("is-loading");
  button.textContent = "Removing…";
  try {
    const result = await removeCaretakerPlayer(player.playerId);
    if (result.status === 200) {
      await refreshPlayersAfterChange();
      // Their requests leave this list too: the link was what gave access.
      await refreshTasks();
    } else {
      window.alert(
        friendlyError(
          result,
          "This player couldn't be removed. Try again in a moment.",
        ),
      );
      resetButton(button, "Remove");
    }
  } catch {
    window.alert("This player couldn't be removed. Try again in a moment.");
    resetButton(button, "Remove");
  }
}

async function onCancelRequest(
  req: TrackedPendingRequest,
  button: HTMLButtonElement,
): Promise<void> {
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
      await refreshPlayersAfterChange();
    } else {
      window.alert(
        friendlyError(
          result,
          "This request couldn't be cancelled. Try again in a moment.",
        ),
      );
      resetButton(button, "Cancel request");
    }
  } catch {
    window.alert("This request couldn't be cancelled. Try again in a moment.");
    resetButton(button, "Cancel request");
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
    if ((result.status === 200 || result.status === 201) && result.body) {
      trackPendingRequest(caretakerId, result.body.requestId, email);
      renderPending();
      setAddStatus(
        result.status === 201
          ? "Request sent. The player can approve it from their account page."
          : "You've already sent this player a request. It's waiting for them to approve it.",
        "ok",
      );
      emailInput.value = "";
    } else {
      setAddStatus(
        friendlyError(
          result,
          "That request couldn't be sent. Check the email address and try again.",
        ),
        "error",
      );
    }
  } catch (error) {
    setAddStatus(
      messageOr(
        error,
        "That request couldn't be sent. Check the email address and try again.",
      ),
      "error",
    );
  } finally {
    resetButton(addButton, "Send request");
  }
});

watchAuth(async (user) => {
  if (!user) {
    forgetSignedInRole("caretaker");
    stopTasks();
    if (redirectToCaretakerSignIn("caretaker-players")) return;
    setStatus(
      "You signed in, but this browser isn't keeping you signed in. Allow cookies and site data for this site, then sign in again from your Caretaker account page.",
      "error",
    );
    return;
  }

  setStatus("Checking that you're signed in…");
  try {
    const session = await exchangeFirebaseIdTokenForCaretaker(user);
    clearCaretakerReturnFromSignIn();
    caretakerId = session.caretakerId;
    signedInEl.hidden = false;
    setStatus("");
    renderPending();
    await loadPlayers();
    await startTasks();
  } catch (error) {
    // The Firebase user is signed in, but exchanging for a Caretaker Worker
    // session failed — most likely this is actually a Player. Send them to
    // the Player experience instead of showing a Caretaker error.
    if (await redirectIfPlayerSignedIn()) return;
    setStatus(
      messageOr(
        error,
        "You couldn't be signed in just now. Try again in a moment.",
      ),
      "error",
    );
  }
});
