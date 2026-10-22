/*
  "Requests from Caretakers" on the Player account page: the Player's side of
  a connection request. A Caretaker sends one from their Your players page;
  it waits here until the Player approves or declines it. Approving is what
  lets the Caretaker see this Player on their pages.

  account-page.ts shows the section once the Player is signed in and hides it
  when they sign out.
*/
import type { CaretakerRequest } from "./api-types";
import { avatarImage } from "./avatars";
import {
  approveCaretakerRequest,
  fetchMyCaretakerRequests,
  rejectCaretakerRequest,
} from "./auth";
import { byId, type StatusKind } from "./dom";
import { formatWhen } from "./format";

const section = byId("caretaker-requests");
const statusEl = byId("requests-status");
const emptyEl = byId("requests-empty");
const listEl = byId<HTMLUListElement>("requests-list");

const LOAD_FAILED =
  "Requests from Caretakers couldn't be loaded. Reload the page to try again.";
const ANSWER_FAILED =
  "That didn't go through. Check your internet connection and try again.";

function setStatus(text: string, kind: StatusKind = ""): void {
  statusEl.textContent = text;
  statusEl.className = "note" + (kind ? ` auth-banner-${kind}` : "");
}

/**
 * ACCESSIBILITY: after an answer the row that held the focused button is
 * gone, so focus moves to the result message. Without this, focus drops to
 * the page body and a keyboard or switch user has to start over from the top.
 */
function announce(text: string, kind: StatusKind): void {
  setStatus(text, kind);
  statusEl.focus();
}

/** Who is asking: their name, or their email, or a neutral fallback. */
function caretakerName(request: CaretakerRequest): string {
  return (
    request.caretaker.displayName || request.caretaker.email || "A Caretaker"
  );
}

/** Who a button's spoken name says it answers. */
function buttonTarget(request: CaretakerRequest): string {
  const name = caretakerName(request);
  return name === "A Caretaker" ? "this Caretaker" : name;
}

/**
 * Sets a button's visible text and its spoken name together. The spoken name
 * is the visible text plus whose request it answers, so a list of these read
 * out of context still says who each is for, and it always starts with what
 * is on screen (WCAG 2.5.3), including while it shows "Approving…".
 */
function labelButton(
  button: HTMLButtonElement,
  text: string,
  request: CaretakerRequest,
): void {
  button.textContent = text;
  button.setAttribute("aria-label", `${text} ${buttonTarget(request)}`);
}

function showEmptyIfNone(): void {
  const none = listEl.children.length === 0;
  emptyEl.hidden = !none;
  listEl.hidden = none;
}

function render(requests: CaretakerRequest[]): void {
  listEl.replaceChildren();
  for (const request of requests) {
    const name = caretakerName(request);
    const li = document.createElement("li");

    const info = document.createElement("div");
    info.className = "entity-info";
    const nameEl = document.createElement("span");
    nameEl.className = "entity-name";
    nameEl.textContent = name;
    const meta = document.createElement("span");
    meta.className = "entity-meta";
    const email =
      request.caretaker.displayName && request.caretaker.email
        ? `${request.caretaker.email} · `
        : "";
    const when = formatWhen(request.createdAt);
    meta.textContent = `${email}${when ? `Asked ${when}` : "Asked recently"}`;
    info.append(nameEl, meta);
    const who = document.createElement("div");
    who.className = "entity-who";
    who.append(avatarImage(request.caretaker.avatar), info);

    const actions = document.createElement("div");
    actions.className = "entity-actions";
    const approve = document.createElement("button");
    approve.type = "button";
    approve.className = "btn btn-primary";
    labelButton(approve, "Approve", request);
    const decline = document.createElement("button");
    decline.type = "button";
    decline.className = "btn btn-ghost";
    labelButton(decline, "Decline", request);

    const buttons = [approve, decline];
    approve.addEventListener("click", () => {
      void onAnswer(request, "approve", li, approve, buttons);
    });
    decline.addEventListener("click", () => {
      void onAnswer(request, "decline", li, decline, buttons);
    });
    actions.append(approve, decline);

    li.append(who, actions);
    listEl.appendChild(li);
  }
  showEmptyIfNone();
}

async function onAnswer(
  request: CaretakerRequest,
  choice: "approve" | "decline",
  row: HTMLLIElement,
  clicked: HTMLButtonElement,
  buttons: HTMLButtonElement[],
): Promise<void> {
  const name = caretakerName(request);
  const label = choice === "approve" ? "Approve" : "Decline";
  for (const button of buttons) button.disabled = true;
  clicked.classList.add("is-loading");
  labelButton(
    clicked,
    `${label === "Approve" ? "Approving" : "Declining"}…`,
    request,
  );

  const restore = () => {
    for (const button of buttons) button.disabled = false;
    clicked.classList.remove("is-loading");
    labelButton(clicked, label, request);
  };

  try {
    const result =
      choice === "approve"
        ? await approveCaretakerRequest(request.requestId)
        : await rejectCaretakerRequest(request.requestId);

    if (result.status === 200) {
      row.remove();
      showEmptyIfNone();
      announce(
        choice === "approve"
          ? `You're connected with ${name}. They can now see your progress.`
          : `You declined ${name}'s request. They can't see your progress.`,
        "ok",
      );
      return;
    }
    if (result.status === 401) {
      restore();
      announce(
        "You've been signed out. Sign in again to answer this request.",
        "error",
      );
      return;
    }
    if (result.status === 400 || result.status === 404) {
      // Already answered in another tab, or withdrawn by the Caretaker.
      announce(
        "That request was already answered or withdrawn, so the list has been updated.",
        "error",
      );
      await load({ quiet: true });
      return;
    }
    restore();
    announce(ANSWER_FAILED, "error");
  } catch {
    restore();
    announce(ANSWER_FAILED, "error");
  }
}

async function load({ quiet = false } = {}): Promise<void> {
  if (!quiet) setStatus("Checking for requests…");
  try {
    const result = await fetchMyCaretakerRequests();
    if (result.status === 401) {
      // Signed out mid-load: the page's own status says so.
      hideCaretakerRequests();
      return;
    }
    if (result.status !== 200 || !result.body) {
      setStatus(LOAD_FAILED, "error");
      return;
    }
    render(result.body.requests);
    if (!quiet) setStatus("");
  } catch {
    setStatus(LOAD_FAILED, "error");
  }
}

/** Shows the section and loads the signed-in Player's pending requests. */
export function showCaretakerRequests(): Promise<void> {
  section.hidden = false;
  return load();
}

export function hideCaretakerRequests(): void {
  section.hidden = true;
  listEl.replaceChildren();
  listEl.hidden = true;
  emptyEl.hidden = true;
  setStatus("");
}
