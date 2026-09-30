/*
  The Headsets section on an account page (src/components/HeadsetsSection.astro)
  for either account type: list, and remove with an in-place "are you sure".
  The account page script shows it once signed in and hides it on sign-out.
*/
import type { OwnedDevice, Role } from "./api-types";
import { listHeadsets, removeHeadset } from "./device-links";
import { byId, type StatusKind } from "./dom";
import { formatWhen } from "./format";

const section = byId("headsets");
const statusEl = byId("headsets-status");
const emptyEl = byId("headsets-empty");
const listEl = byId<HTMLUListElement>("headsets-list");

const LOAD_FAILED =
  "Your headsets couldn't be loaded. Reload the page to try again.";
const REMOVE_FAILED =
  "That didn't go through. Check your internet connection and try again.";

function setStatus(text: string, kind: StatusKind = ""): void {
  statusEl.textContent = text;
  statusEl.className = "note" + (kind ? ` auth-banner-${kind}` : "");
}

function announce(text: string, kind: StatusKind): void {
  setStatus(text, kind);
  statusEl.focus();
}

function showEmptyIfNone(): void {
  const none = listEl.children.length === 0;
  emptyEl.hidden = !none;
  listEl.hidden = none;
}

function button(
  text: string,
  className: string,
  spoken: string,
): HTMLButtonElement {
  const b = document.createElement("button");
  b.type = "button";
  b.className = `btn ${className}`;
  b.textContent = text;
  // The spoken name starts with the visible text (WCAG 2.5.3) and says which headset.
  b.setAttribute("aria-label", `${text} ${spoken}`);
  return b;
}

function render(role: Role, devices: OwnedDevice[]): void {
  listEl.replaceChildren();
  for (const device of devices) {
    const li = document.createElement("li");
    const info = document.createElement("div");
    info.className = "entity-info";
    const name = document.createElement("span");
    name.className = "entity-name";
    name.textContent = device.name;
    const meta = document.createElement("span");
    meta.className = "entity-meta";
    const lastUsed = formatWhen(device.lastSeenAt);
    meta.textContent = lastUsed ? `Last used ${lastUsed}` : "Linked";
    info.append(name, meta);

    const actions = document.createElement("div");
    actions.className = "entity-actions";
    const remove = button("Remove", "btn-ghost", device.name);
    actions.append(remove);

    remove.addEventListener("click", () => {
      // Ask in place before removing.
      const question = document.createElement("span");
      question.className = "entity-meta";
      question.textContent = `Remove ${device.name}? It will be signed out.`;
      const confirm = button("Remove", "btn-danger", `${device.name}, confirm`);
      const keep = button("Keep", "btn-ghost", device.name);
      actions.replaceChildren(question, confirm, keep);
      confirm.focus();
      keep.addEventListener("click", () => {
        actions.replaceChildren(remove);
        remove.focus();
      });
      confirm.addEventListener("click", () => {
        void onRemove(role, device, li, [confirm, keep]);
      });
    });

    li.append(info, actions);
    listEl.appendChild(li);
  }
  showEmptyIfNone();
}

async function onRemove(
  role: Role,
  device: OwnedDevice,
  row: HTMLLIElement,
  buttons: HTMLButtonElement[],
): Promise<void> {
  for (const b of buttons) b.disabled = true;
  try {
    const result = await removeHeadset(role, device.deviceId);
    if (result.status === 200) {
      row.remove();
      showEmptyIfNone();
      announce(`${device.name} was removed and signed out.`, "ok");
      return;
    }
    if (result.status === 401) {
      announce(
        "You've been signed out. Sign in again to remove a headset.",
        "error",
      );
      return;
    }
    if (result.status === 400) {
      announce(
        "That headset was already removed, so the list has been updated.",
        "error",
      );
      await load(role, { quiet: true });
      return;
    }
    announce(REMOVE_FAILED, "error");
  } catch {
    announce(REMOVE_FAILED, "error");
  } finally {
    for (const b of buttons) b.disabled = false;
  }
}

async function load(role: Role, { quiet = false } = {}): Promise<void> {
  if (!quiet) setStatus("Checking for headsets…");
  try {
    const result = await listHeadsets(role);
    if (result.status === 401) {
      hideHeadsets();
      return;
    }
    if (result.status !== 200 || !result.body) {
      setStatus(LOAD_FAILED, "error");
      return;
    }
    if (!quiet) setStatus("");
    render(role, result.body.devices);
  } catch {
    setStatus(LOAD_FAILED, "error");
  }
}

export async function showHeadsets(role: Role): Promise<void> {
  section.hidden = false;
  await load(role);
}

export function hideHeadsets(): void {
  section.hidden = true;
  listEl.replaceChildren();
  setStatus("");
}
