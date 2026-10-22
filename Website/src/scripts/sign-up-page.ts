/*
  Runs a sign-up page (src/components/SignUpFlow.astro) for one account type.
  The page passes its own role's `signUp` (from auth.ts or caretaker-auth.ts)
  and where to go when the account is ready.

  Whatever state someone arrives in, the page picks up from there:
    no Firebase sign-in        → the email and password form
    signed in, email unverified → "check your email"
    signed in and verified      → create the account and move on
  So the same page finishes a sign-up that was interrupted, including after
  someone opens the verification link and lands back here.
*/
import type { User } from "firebase/auth";
import { accountProblem } from "./account-problems";
import { signUpErrorMessage } from "./auth-errors";
import { apiErrorCode } from "./session-exchange";
import type { SignUp } from "./sign-up";
import { byId, type StatusKind } from "./dom";

const MIN_PASSWORD_LENGTH = 8;
/** How long "Send the email again" stays off after a send, so it isn't pressed repeatedly. */
const RESEND_PAUSE_MS = 30_000;

type Step = "details" | "verify" | "working";

export function runSignUpPage(signUp: SignUp, destination: string): void {
  const statusEl = byId("sign-up-status");
  const fix = byId("sign-up-fix");
  const fixLink = byId<HTMLAnchorElement>("sign-up-fix-link");
  const steps: Record<Step, HTMLElement> = {
    details: byId("step-details"),
    verify: byId("step-verify"),
    working: byId("step-working"),
  };
  const headings: Record<Step, HTMLElement> = {
    details: byId("details-heading"),
    verify: byId("verify-heading"),
    working: byId("working-heading"),
  };
  const form = byId<HTMLFormElement>("sign-up-form");
  const emailInput = byId<HTMLInputElement>("email");
  const passwordInput = byId<HTMLInputElement>("password");
  const showPassword = byId<HTMLInputElement>("show-password");
  const createButton = byId<HTMLButtonElement>("create-button");
  const verifyEmail = byId("verify-email");
  const verifiedButton = byId<HTMLButtonElement>("verified-button");
  const resendButton = byId<HTMLButtonElement>("resend-button");
  const differentEmailButton = byId<HTMLButtonElement>(
    "different-email-button",
  );
  const retryButton = byId<HTMLButtonElement>("retry-button");

  let current: Step | null = null;
  /** True while the form is signing in, which reports the user itself. */
  let busy = false;
  /** The user whose next step is being worked out, so it runs once at a time. */
  let resuming: string | null = null;

  function setStatus(text: string, kind: StatusKind): void {
    fix.hidden = true;
    statusEl.textContent = text;
    statusEl.className =
      "note auth-banner" + (kind ? ` auth-banner-${kind}` : "");
  }

  /** ACCESSIBILITY: focused as well as announced, so it's heard at once. */
  function showError(text: string): void {
    setStatus(text, "error");
    statusEl.focus();
  }

  /** Shows one step. Focus moves to its heading only when the step changes. */
  function show(step: Step): void {
    for (const [name, el] of Object.entries(steps)) {
      el.hidden = name !== step;
    }
    if (current !== null && current !== step) headings[step].focus();
    current = step;
  }

  function showVerify(user: User): void {
    verifyEmail.textContent = user.email ?? "your email address";
    show("verify");
  }

  /** Creates the account and moves on, or explains what's in the way. */
  async function finish(user: User): Promise<void> {
    show("working");
    retryButton.hidden = true;
    setStatus("Setting up your account…", "");
    try {
      await signUp.finish(user);
      setStatus("Your account is ready.", "ok");
      window.location.assign(destination);
    } catch (error) {
      const code = apiErrorCode(error);
      if (code === "email_unverified") {
        showVerify(user);
        showError(
          "Your email address isn't verified yet. Open the link in the email we sent you, then select I've opened the link.",
        );
        return;
      }
      const problem = accountProblem(error, signUp.role);
      if (problem && code === "role_conflict") {
        show("details");
        showError(problem.message);
        fixLink.href = problem.link.href;
        fixLink.textContent = problem.link.label;
        fix.hidden = false;
        return;
      }
      console.error("Sign-up failed:", error);
      retryButton.hidden = false;
      showError(
        "Your account couldn't be set up just now. Check your internet connection, then select Try again.",
      );
    }
  }

  /** Decides the step for whoever is signed in to Firebase right now. */
  async function resume(user: User | null): Promise<void> {
    if (user && resuming === user.uid) return;
    resuming = user?.uid ?? null;
    try {
      await decide(user);
    } finally {
      resuming = null;
    }
  }

  async function decide(user: User | null): Promise<void> {
    if (!user) {
      show("details");
      setStatus(
        "Create your account with your email address and a password.",
        "",
      );
      return;
    }
    let verified = user.emailVerified;
    if (!verified) {
      try {
        // The verification link is opened in another tab or on another
        // device, so ask Firebase rather than trusting the cached user.
        verified = await signUp.refreshVerified(user);
      } catch {
        verified = false;
      }
    }
    if (verified) {
      await finish(user);
    } else {
      showVerify(user);
      setStatus("Almost done: confirm your email address.", "");
    }
  }

  function pauseResend(): void {
    resendButton.disabled = true;
    window.setTimeout(() => {
      resendButton.disabled = false;
    }, RESEND_PAUSE_MS);
  }

  signUp.watchUser((user) => {
    if (busy) return;
    void resume(user);
  });

  showPassword.addEventListener("change", () => {
    passwordInput.type = showPassword.checked ? "text" : "password";
  });

  form.addEventListener("submit", async (event) => {
    event.preventDefault();
    const email = emailInput.value.trim();
    const password = passwordInput.value;
    if (!emailInput.checkValidity() || !email) {
      showError("Enter your email address, then create your account.");
      emailInput.focus();
      return;
    }
    if (password.length < MIN_PASSWORD_LENGTH) {
      showError(
        "Choose a longer password: at least 8 characters. A short phrase is easy to remember.",
      );
      passwordInput.focus();
      return;
    }

    busy = true;
    createButton.disabled = true;
    setStatus("Creating your account…", "");
    try {
      const { user, created } = await signUp.createOrSignIn(email, password);
      passwordInput.value = "";
      if (created) {
        await signUp.sendVerification(user);
        pauseResend();
      }
      busy = false;
      await resume(user);
    } catch (error) {
      busy = false;
      showError(signUpErrorMessage(error));
    } finally {
      createButton.disabled = false;
    }
  });

  verifiedButton.addEventListener("click", async () => {
    verifiedButton.disabled = true;
    try {
      const user = signUp.currentUser();
      if (!user) {
        show("details");
        return;
      }
      if (await signUp.refreshVerified(user)) {
        await finish(user);
      } else {
        showError(
          "Your email address isn't verified yet. Open the link in the email we sent you, then try again.",
        );
      }
    } catch (error) {
      showError(signUpErrorMessage(error));
    } finally {
      verifiedButton.disabled = false;
    }
  });

  resendButton.addEventListener("click", async () => {
    const user = signUp.currentUser();
    if (!user) return;
    pauseResend();
    try {
      await signUp.sendVerification(user);
      setStatus(`We sent the email again to ${user.email ?? "you"}.`, "ok");
    } catch (error) {
      showError(signUpErrorMessage(error));
    }
  });

  differentEmailButton.addEventListener("click", async () => {
    await signUp.signOut();
    emailInput.value = "";
    show("details");
    setStatus("Enter the email address you want to use.", "");
  });

  retryButton.addEventListener("click", async () => {
    const user = signUp.currentUser();
    if (user) await finish(user);
    else show("details");
  });
}
