/*
  /delete-account: after a deletion, shows how it's going until it has
  finished, by the receipt the account page left. Checks every 5 seconds
  while the page is open; the deletion carries on whether or not it is.
*/
import {
  fetchDeletionStatus,
  forgetReceipt,
  storedReceipt,
} from "./account-deletion";
import { byId } from "./dom";

const box = byId("deletion-progress");
const text = byId("deletion-progress-text");

const DELETING =
  "Your account is being deleted. This usually takes a few minutes; you can leave this page.";
const DELETED = "Your account was deleted.";

function show(message: string, focus: boolean): void {
  box.hidden = false;
  text.textContent = message;
  if (focus) text.focus();
}

async function follow(receipt: string): Promise<void> {
  for (;;) {
    try {
      const result = await fetchDeletionStatus(receipt);
      if (result.body?.status === "deleted") {
        forgetReceipt();
        show(DELETED, false);
        return;
      }
      if (result.status === 404) {
        forgetReceipt();
        box.hidden = true;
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
  show(DELETED, true);
} else if (receipt) {
  show(DELETING, status === "started");
  void follow(receipt);
}
