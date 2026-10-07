/*
  Runs a headset link page (src/components/LinkFlow.astro) for one account
  type. The code can arrive in the address (?code=, from the QR code on the
  headset), or be typed. Nothing here touches Firebase: the page works for
  whoever is signed in to the site as this role.
*/
import type { Role } from "./api-types";
import {
  answerCode,
  LINK_PAGE,
  normalizeCode,
  previewCode,
} from "./device-links";
import { byId, type StatusKind } from "./dom";

type Step = "sign-in" | "code" | "confirm" | "done";

const SIGN_IN_PAGE: Record<Role, string> = {
  player: "/account",
  caretaker: "/caretaker-account",
};
const SIGN_UP_PAGE: Record<Role, string> = {
  player: "/player-sign-up",
  caretaker: "/caretaker-sign-up",
};

const RATE_LIMITED = (seconds?: number) =>
  seconds && seconds > 60
    ? `Too many codes that didn't match. Wait ${Math.ceil(seconds / 60)} minutes, then try again.`
    : "Too many tries. Wait a minute, then try again.";

export function runLinkPage(role: Role): void {
  const statusEl = byId("link-status");
  const steps: Record<Step, HTMLElement> = {
    "sign-in": byId("link-sign-in"),
    code: byId("link-code"),
    confirm: byId("link-confirm"),
    done: byId("link-done"),
  };
  const headings: Record<Step, HTMLElement> = {
    "sign-in": byId("link-sign-in-heading"),
    code: byId("link-code-heading"),
    confirm: byId("link-confirm-heading"),
    done: byId("link-done-heading"),
  };
  const signInLink = byId<HTMLAnchorElement>("link-sign-in-link");
  const signUpLink = byId<HTMLAnchorElement>("link-sign-up-link");
  const form = byId<HTMLFormElement>("link-code-form");
  const codeInput = byId<HTMLInputElement>("code");
  const codeButton = byId<HTMLButtonElement>("code-button");
  const confirmCode = byId("confirm-code");
  const confirmName = byId("confirm-name");
  const approveButton = byId<HTMLButtonElement>("approve-button");
  const denyButton = byId<HTMLButtonElement>("deny-button");
  const doneText = byId("link-done-text");
  const anotherButton = byId<HTMLButtonElement>("another-button");

  let current: Step | null = null;
  let code: string | null = null;

  function setStatus(text: string, kind: StatusKind): void {
    statusEl.textContent = text;
    statusEl.className =
      "note auth-banner" + (kind ? ` auth-banner-${kind}` : "");
  }

  function showError(text: string): void {
    setStatus(text, "error");
    statusEl.focus();
  }

  function show(step: Step): void {
    for (const [name, el] of Object.entries(steps)) el.hidden = name !== step;
    if (current !== null && current !== step) headings[step].focus();
    current = step;
  }

  /** Signed out: sign in or sign up, then come back here with the code. */
  function askToSignIn(): void {
    const back = new URLSearchParams({ next: LINK_PAGE[role] });
    if (code) back.set("code", code);
    signInLink.href = `${SIGN_IN_PAGE[role]}?${back}`;
    signUpLink.href = `${SIGN_UP_PAGE[role]}?${back}`;
    show("sign-in");
    setStatus("Sign in first, then link the headset.", "");
  }

  function showCodeStep(
    message = "Enter the code shown on the headset.",
  ): void {
    codeInput.value = code ?? "";
    show("code");
    setStatus(message, "");
  }

  /** Looks the code up and shows what approving it would do. */
  async function lookUp(): Promise<void> {
    if (!code) {
      showCodeStep();
      return;
    }
    setStatus("Looking up the code…", "");
    let result;
    try {
      result = await previewCode(role, code);
    } catch {
      showCodeStep();
      showError(
        "The code couldn't be checked just now. Check your internet connection and try again.",
      );
      return;
    }
    if (result.status === 401) return askToSignIn();
    if (result.status === 429) {
      showCodeStep();
      return showError(RATE_LIMITED(result.retryAfterSec));
    }
    if (result.status === 409 && result.error?.error === "role_conflict") {
      show("code");
      return showError(
        role === "player"
          ? "You're signed in as a Caretaker. Use the Caretaker link page instead."
          : "You're signed in as a Player. Use the Player link page instead.",
      );
    }
    if (result.status !== 200 || !result.body) {
      showCodeStep();
      return showError(
        result.error?.message ??
          "That code doesn't match a headset waiting to be linked. Check it, or get a new code on the headset.",
      );
    }
    confirmCode.textContent = result.body.userCode;
    confirmName.textContent = result.body.deviceName;
    show("confirm");
    setStatus("Check the code matches the one on the headset.", "");
  }

  async function answer(choice: "approve" | "deny"): Promise<void> {
    if (!code) return showCodeStep();
    approveButton.disabled = true;
    denyButton.disabled = true;
    setStatus(choice === "approve" ? "Linking the headset…" : "Declining…", "");
    try {
      const result = await answerCode(role, code, choice);
      if (result.status === 401) return askToSignIn();
      if (result.status === 429)
        return showError(RATE_LIMITED(result.retryAfterSec));
      if (result.status !== 200 || !result.body) {
        code = null;
        showCodeStep();
        return showError(
          result.status === 409 || result.status === 404
            ? "This code has already been answered or has expired. Get a new code on the headset."
            : "The headset couldn't be linked just now. Try again in a moment.",
        );
      }
      const approved = result.body.status === "approved";
      headings.done.textContent = approved
        ? "Headset linked"
        : "Headset not linked";
      doneText.textContent = approved
        ? "Go back to the headset. It will be ready in a few seconds."
        : "The headset won't be linked. If that was a mistake, get a new code on the headset.";
      code = null;
      history.replaceState(null, "", window.location.pathname);
      show("done");
      setStatus(
        approved ? "Headset linked." : "Headset not linked.",
        approved ? "ok" : "",
      );
    } catch {
      showError(
        "The headset couldn't be linked just now. Check your internet connection and try again.",
      );
    } finally {
      approveButton.disabled = false;
      denyButton.disabled = false;
    }
  }

  form.addEventListener("submit", (event) => {
    event.preventDefault();
    const typed = normalizeCode(codeInput.value);
    if (!typed) {
      showError("Enter the 8 letters shown on the headset, like BCDF-GHJK.");
      codeInput.focus();
      return;
    }
    code = typed;
    codeButton.disabled = true;
    void lookUp().finally(() => {
      codeButton.disabled = false;
    });
  });
  approveButton.addEventListener("click", () => void answer("approve"));
  denyButton.addEventListener("click", () => void answer("deny"));
  anotherButton.addEventListener("click", () => {
    code = null;
    showCodeStep();
  });

  code = normalizeCode(new URLSearchParams(window.location.search).get("code"));
  void lookUp();
}
