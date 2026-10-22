/*
  "What your players need" on the Caretaker's Your players page: open tasks
  from every Player the Caretaker supports, newest first, each with Done.
  Most are requests a Player raised on the headset ("I'm thirsty").

  There are no push notifications yet, so the list refreshes when the tab
  comes back into view and every 30 seconds while it's visible. It says a
  request was sent, never that it was seen.

  Only the Caretaker session cookie is used; this module never loads
  Firebase.
*/
import type { CaretakerTask } from "./api-types";
import { isCaretakerTasks, isTaskResult } from "./api-validation";
import { workerUrl } from "./config";
import { byId, type StatusKind } from "./dom";
import { formatWhen } from "./format";
import { readApiResult } from "./session-exchange";

const REFRESH_MS = 30_000;

/** Labels for the API's category keys. An unknown key shows as a general request. */
const CATEGORY_LABEL: Record<string, string> = {
  food_and_drink: "Food and drink",
  personal_care: "Personal care",
  other: "Other",
};

export function categoryLabel(key: string): string {
  return CATEGORY_LABEL[key] ?? "Request";
}

const section = byId("tasks");
const statusEl = byId("tasks-status");
const emptyEl = byId("tasks-empty");
const listEl = byId<HTMLUListElement>("tasks-list");

let timer: number | undefined;
let loading = false;

function setStatus(text: string, kind: StatusKind = ""): void {
  statusEl.textContent = text;
  statusEl.className = "note" + (kind ? ` auth-banner-${kind}` : "");
}

/** ACCESSIBILITY: the answered row is gone, so focus moves to the result. */
function announce(text: string, kind: StatusKind): void {
  setStatus(text, kind);
  statusEl.focus();
}

function showEmptyIfNone(): void {
  const none = listEl.children.length === 0;
  emptyEl.hidden = !none;
  listEl.hidden = none;
}

function whoFor(task: CaretakerTask): string {
  return task.playerDisplayName || "A player";
}

function render(tasks: CaretakerTask[]): void {
  // Keep focus where it is if the focused row is still there after a refresh.
  const focusedId = (document.activeElement as HTMLElement | null)?.dataset
    ?.taskId;
  listEl.replaceChildren();
  for (const task of tasks) {
    const li = document.createElement("li");
    const info = document.createElement("div");
    info.className = "entity-info";
    const name = document.createElement("span");
    name.className = "entity-name";
    name.textContent = `${whoFor(task)}: ${task.text}`;
    const meta = document.createElement("span");
    meta.className = "entity-meta";
    const when = formatWhen(task.createdAt);
    const from =
      task.createdBy === "caretaker"
        ? task.createdByMe
          ? "Set by you"
          : "Set by a caretaker"
        : task.source === "headset"
          ? "Sent from the headset"
          : "Sent by the player";
    meta.textContent = [categoryLabel(task.category), from, when]
      .filter(Boolean)
      .join(" · ");
    info.append(name, meta);
    if (task.details) {
      const details = document.createElement("span");
      details.className = "entity-meta";
      details.textContent = task.details;
      info.append(details);
    }

    const actions = document.createElement("div");
    actions.className = "entity-actions";
    const done = document.createElement("button");
    done.type = "button";
    done.className = "btn btn-primary";
    done.textContent = "Done";
    done.dataset.taskId = task.taskId;
    // Spoken name starts with the visible text (WCAG 2.5.3) and says which request.
    done.setAttribute("aria-label", `Done: ${whoFor(task)}, ${task.text}`);
    done.addEventListener("click", () => void onDone(task, li, done));
    actions.append(done);

    li.append(info, actions);
    listEl.appendChild(li);
    if (task.taskId === focusedId) done.focus();
  }
  showEmptyIfNone();
}

async function onDone(
  task: CaretakerTask,
  row: HTMLLIElement,
  button: HTMLButtonElement,
): Promise<void> {
  button.disabled = true;
  button.classList.add("is-loading");
  try {
    const response = await fetch(
      workerUrl(
        `/v1/caretaker/players/${encodeURIComponent(task.playerId)}/tasks/${encodeURIComponent(task.taskId)}/done`,
      ),
      {
        method: "POST",
        credentials: "include",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ revision: task.revision }),
      },
    );
    const result = await readApiResult(response, isTaskResult);
    if (result.status === 200) {
      row.remove();
      showEmptyIfNone();
      announce(`Marked done: ${whoFor(task)}, ${task.text}.`, "ok");
      return;
    }
    if (result.status === 409 || result.status === 404) {
      // Changed or removed elsewhere (another Caretaker, the Player, or the
      // link ended): show the list as it is now.
      announce(
        "That request changed while you were looking, so the list has been updated.",
        "error",
      );
      await load({ quiet: true });
      return;
    }
    if (result.status === 401) {
      announce(
        "You've been signed out. Sign in again to mark requests done.",
        "error",
      );
      return;
    }
    announce(
      "That didn't go through. Check your internet connection and try again.",
      "error",
    );
  } catch {
    announce(
      "That didn't go through. Check your internet connection and try again.",
      "error",
    );
  } finally {
    button.disabled = false;
    button.classList.remove("is-loading");
  }
}

async function load({ quiet = false } = {}): Promise<void> {
  if (loading) return;
  loading = true;
  if (!quiet) setStatus("Checking for requests…");
  try {
    const response = await fetch(workerUrl("/v1/caretaker/tasks?status=open"), {
      credentials: "include",
    });
    const result = await readApiResult(response, isCaretakerTasks);
    if (result.status === 401) {
      stopTasks();
      return;
    }
    if (result.status !== 200 || !result.body) {
      setStatus(
        "Requests couldn't be loaded. They'll be checked again shortly.",
        "error",
      );
      return;
    }
    if (!quiet) setStatus("");
    render(result.body.tasks);
  } catch {
    setStatus(
      "Requests couldn't be loaded. They'll be checked again shortly.",
      "error",
    );
  } finally {
    loading = false;
  }
}

function onVisibility(): void {
  if (document.visibilityState === "visible") void load({ quiet: true });
}

/** Shows the section and keeps it current while the tab is visible. */
export async function startTasks(): Promise<void> {
  section.hidden = false;
  await load();
  document.addEventListener("visibilitychange", onVisibility);
  timer = window.setInterval(() => {
    if (document.visibilityState === "visible") void load({ quiet: true });
  }, REFRESH_MS);
}

/** Reloads now, for example after a player was removed. */
export function refreshTasks(): Promise<void> {
  return load({ quiet: true });
}

export function stopTasks(): void {
  section.hidden = true;
  listEl.replaceChildren();
  setStatus("");
  document.removeEventListener("visibilitychange", onVisibility);
  if (timer !== undefined) window.clearInterval(timer);
  timer = undefined;
}
