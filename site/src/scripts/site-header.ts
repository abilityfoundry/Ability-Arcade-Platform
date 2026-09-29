/*
  Keeps the header's account links honest on pages that can't know at build
  time who is signed in. See src/config/signed-in-role.ts for the full flow.

  Runs only where SiteHeader marks the account links for checking: public
  pages other than the two sign-in pages, whose own scripts already sign the
  visitor in or out and update the header when they do.
*/
import type { Role } from "../config/navigation";
import {
  applySignedInRole,
  forgetSignedInRole,
  isRole,
  readSignedInRole,
  SIGNED_IN_ROLE_KEY,
} from "../config/signed-in-role";
import { workerUrl } from "./config";

/** A read-only endpoint per role that answers 401 without that session. */
const SESSION_CHECK: Record<Role, string> = {
  player: "/v1/me/summary",
  caretaker: "/v1/caretaker/players",
};

async function checkSession(role: Role): Promise<void> {
  try {
    const response = await fetch(workerUrl(SESSION_CHECK[role]), {
      credentials: "include",
    });
    // Only a definite "not signed in" clears the links. A server error or a
    // dropped connection says nothing about the session, so it's left alone.
    if (response.status === 401) forgetSignedInRole(role);
  } catch {
    // Offline: keep showing what was last known.
  }
}

if (document.querySelector("[data-account-check]")) {
  const role = readSignedInRole();
  if (role) void checkSession(role);
}

// Signing in or out in another tab updates this one's header too.
window.addEventListener("storage", (event) => {
  if (event.key !== SIGNED_IN_ROLE_KEY) return;
  applySignedInRole(isRole(event.newValue) ? event.newValue : null);
});
