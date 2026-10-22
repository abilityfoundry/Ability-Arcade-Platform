/*
  /delete-account: after a deletion, the page becomes a status screen until
  the deletion has finished, by the receipt the account page left. Checks
  every 5 seconds while the page is open; the deletion carries on whether
  or not it is.
*/
import {
  fetchDeletionStatus,
  forgetReceipt,
  storedReceipt,
} from "./account-deletion";
import { byId } from "./dom";

const heading = byId("deletion-heading");
const panel = byId("deletion-status");
const title = byId("deletion-status-title");
const text = byId("deletion-status-text");
const home = byId("deletion-home");
const info = byId("deletion-info");

function showDeleting(): void {
  document.title = "Your account is being deleted — Ability Arcade";
  heading.textContent = "Your account is being deleted";
  panel.dataset.state = "deleting";
  title.textContent = "Deleting your account";
  text.textContent =
    "You're signed out, and the account can't be used any more. Removing everything is taking longer than usual, and it carries on by itself. You can close this page; it changes here when it's finished.";
  home.hidden = true;
  info.hidden = true;
  panel.hidden = false;
}

function showDeleted(): void {
  document.title = "Your account was deleted — Ability Arcade";
  heading.textContent = "Your account was deleted";
  panel.dataset.state = "deleted";
  title.textContent = "All done";
  text.textContent =
    "Everything in it has been removed. Thank you for playing Ability Arcade.";
  home.hidden = false;
  info.hidden = true;
  panel.hidden = false;
}

function focusHeading(): void {
  heading.setAttribute("tabindex", "-1");
  heading.focus();
}

async function follow(receipt: string): Promise<void> {
  for (;;) {
    try {
      const result = await fetchDeletionStatus(receipt);
      if (result.body?.status === "deleted") {
        forgetReceipt();
        showDeleted();
        return;
      }
      if (result.status === 404) {
        // Finished long ago (records are kept 30 days) or never existed.
        forgetReceipt();
        panel.hidden = true;
        info.hidden = false;
        heading.textContent = "Delete your account";
        return;
      }
    } catch {
      // Try again on the next round.
    }
    await new Promise((resolve) => setTimeout(resolve, 5000));
  }
}

const status = new URLSearchParams(window.location.search).get("status");
const receipt = storedReceipt();
if (status === "deleted") {
  forgetReceipt();
  showDeleted();
  focusHeading();
} else if (receipt) {
  showDeleting();
  if (status === "started") focusHeading();
  void follow(receipt);
}
