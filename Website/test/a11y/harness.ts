/*
  Shared setup for the browser suite. See documentation/README-Testing.md.

  Every test runs offline: the only thing it can reach is the local build on
  port 8099. /v1 and Firebase are answered from test/fixtures/api.ts, so the
  suite never touches the real API, a real account, or real player data.
*/
import AxeBuilder from "@axe-core/playwright";
import { expect, type Page, type Route } from "@playwright/test";
import {
  SIGNED_IN_ROLE_KEY,
  signedInFlagKey,
} from "../../src/config/signed-in-role";

const ORIGIN = "http://localhost:8099";

/*
  Every WCAG 2.x A and AA rule, including 2.2. pa11y's axe runner stops at
  2.1, which is why this suite exists alongside it.
*/
const WCAG_TAGS = [
  "wcag2a",
  "wcag2aa",
  "wcag21a",
  "wcag21aa",
  "wcag22aa",
  "best-practice",
];

export type Theme = "light" | "dark";

type Json = Record<string, unknown>;
type Reply = { status?: number; json: unknown };
/** A non-JSON reply, such as an avatar photo. */
type FileReply = { status?: number; contentType: string; body: string };

/** A /v1 path (with method) mapped to the fake response it gets. */
export type ApiFixtures = Record<string, Reply | FileReply>;

const json = (route: Route, { status = 200, json }: Reply) =>
  route.fulfill({
    status,
    contentType: "application/json",
    body: JSON.stringify(json),
  });

/**
 * Blocks everything except the local build, then answers /v1 from `api`.
 *
 * A /v1 request with no fixture gets a 501 and is recorded in the returned
 * `unplanned` list, which each test asserts is empty: a test must say what
 * the API returns, never fall through to a default.
 */
export async function offline(
  page: Page,
  api: ApiFixtures = {},
): Promise<{ unplanned: string[] }> {
  const unplanned: string[] = [];
  await page.route(
    (url) => url.origin !== ORIGIN,
    (route) => route.abort("blockedbyclient"),
  );

  await page.route(`${ORIGIN}/v1/**`, (route) => {
    const url = new URL(route.request().url());
    const key = `${route.request().method()} ${url.pathname}`;
    const reply = api[key];
    if (!reply) {
      unplanned.push(key);
      return json(route, {
        status: 501,
        json: { error: "no_fixture", message: `No fixture for ${key}` },
      });
    }
    if ("body" in reply) {
      const { status = 200, contentType, body } = reply;
      return route.fulfill({ status, contentType, body });
    }
    return json(route, reply);
  });

  return { unplanned };
}

/* --- Firebase ------------------------------------------------------------- */

const base64url = (value: Json) =>
  Buffer.from(JSON.stringify(value)).toString("base64url");

/** An unsigned ID token with the claims the Firebase SDK reads. */
function fakeIdToken(email: string, uid: string, verified = true): string {
  const now = Math.floor(Date.now() / 1000);
  const payload = {
    iss: "https://securetoken.google.com/ability-foundry",
    aud: "ability-foundry",
    auth_time: now,
    user_id: uid,
    sub: uid,
    iat: now,
    exp: now + 3600,
    email,
    email_verified: verified,
    firebase: { identities: { email: [email] }, sign_in_provider: "password" },
  };
  return `${base64url({ alg: "none", typ: "JWT" })}.${base64url(payload)}.sig`;
}

const firebaseError = (route: Route, message: string) =>
  json(route, {
    status: 400,
    json: { error: { code: 400, message, errors: [] } },
  });

export interface FakeFirebase {
  /** Marks the email verified, as opening the verification link would. */
  verify(): void;
  /** How many verification emails the page asked Firebase to send. */
  verificationEmails(): number;
  /** How many requests reached Firebase at all. */
  calls(): number;
}

/**
 * Answers the Firebase Auth REST calls the SDK makes for email/password
 * sign-in and sign-up.
 *
 * - `accept: false` rejects the password the way Firebase does.
 * - `existing: false` means the email has no Firebase sign-in yet, so
 *   sign-up creates one; `existing: true` (the default) makes sign-up report
 *   the email as taken.
 * - `verified: false` starts with an unverified email; call `verify()` to
 *   verify it mid-test.
 */
export async function fakeFirebase(
  page: Page,
  {
    email,
    accept = true,
    existing = true,
    verified = true,
  }: {
    email: string;
    accept?: boolean;
    existing?: boolean;
    verified?: boolean;
  },
): Promise<FakeFirebase> {
  const uid = `uid_${email.split("@")[0].replace(/\W/g, "")}`;
  const state = { verified, emails: 0, calls: 0 };
  const signedIn = () => ({
    localId: uid,
    email,
    displayName: "",
    idToken: fakeIdToken(email, uid, state.verified),
    refreshToken: "fake-refresh-token",
    expiresIn: "3600",
  });

  await page.route("https://identitytoolkit.googleapis.com/**", (route) => {
    state.calls++;
    const { pathname } = new URL(route.request().url());
    if (pathname.endsWith("accounts:signInWithPassword")) {
      if (!accept) return firebaseError(route, "INVALID_LOGIN_CREDENTIALS");
      return json(route, {
        json: {
          kind: "identitytoolkit#VerifyPasswordResponse",
          registered: true,
          ...signedIn(),
        },
      });
    }
    if (pathname.endsWith("accounts:signUp")) {
      if (existing) return firebaseError(route, "EMAIL_EXISTS");
      return json(route, {
        json: { kind: "identitytoolkit#SignupNewUserResponse", ...signedIn() },
      });
    }
    if (pathname.endsWith("accounts:sendOobCode")) {
      state.emails++;
      return json(route, {
        json: { kind: "identitytoolkit#GetOobConfirmationCodeResponse", email },
      });
    }
    if (pathname.endsWith("accounts:lookup")) {
      return json(route, {
        json: {
          users: [
            {
              localId: uid,
              email,
              emailVerified: state.verified,
              providerUserInfo: [
                {
                  providerId: "password",
                  email,
                  federatedId: email,
                  rawId: email,
                },
              ],
              lastLoginAt: String(Date.now()),
              createdAt: String(Date.now()),
            },
          ],
        },
      });
    }
    return route.abort("blockedbyclient");
  });

  // getIdToken(true) refreshes through the Secure Token API.
  await page.route("https://securetoken.googleapis.com/**", (route) => {
    state.calls++;
    return json(route, {
      json: {
        access_token: fakeIdToken(email, uid, state.verified),
        expires_in: "3600",
        token_type: "Bearer",
        refresh_token: "fake-refresh-token",
        id_token: fakeIdToken(email, uid, state.verified),
        user_id: uid,
        project_id: "ability-foundry",
      },
    });
  });

  return {
    verify: () => {
      state.verified = true;
    },
    verificationEmails: () => state.emails,
    calls: () => state.calls,
  };
}

/**
 * Signs in through the real account page and form, so the Firebase user is
 * stored exactly as it would be for a visitor. Pages visited afterwards in the
 * same test see a signed-in user.
 */
export async function signIn(page: Page, accountPath: string, email: string) {
  await page.goto(accountPath);
  await page.getByLabel("Email").fill(email);
  await page
    .getByLabel("Password", { exact: true })
    .fill("not-a-real-password");
  await page.getByRole("button", { name: "Sign in" }).click();
  await expect(page.locator("#signed-in")).toBeVisible();
}

/**
 * Marks `role` as signed in on this browser before any page script runs, as
 * a real sign-in would. Signed-in pages check this before first paint and
 * send anyone else to sign in, so a test that opens one directly needs it.
 */
export async function markSignedIn(page: Page, role: "player" | "caretaker") {
  // Init scripts run on every page load. Marking only on the first keeps a
  // later "forget" (a 401, a sign-out) from being undone by the next page.
  await page.addInitScript(
    ([flagKey, roleKey, value]) => {
      if (sessionStorage.getItem("test-marked-signed-in")) return;
      sessionStorage.setItem("test-marked-signed-in", "1");
      localStorage.setItem(flagKey, "1");
      localStorage.setItem(roleKey, value);
    },
    [signedInFlagKey(role), SIGNED_IN_ROLE_KEY, role],
  );
}

/* --- Theme, audit, reflow ----------------------------------------------- */

/** Switches theme through the real footer control, as a visitor would. */
export async function useTheme(page: Page, theme: Theme) {
  const current = await page.locator("html").getAttribute("data-theme");
  if (current === theme) return;
  await page
    .locator(`[data-theme-toggle] label:has(input[value="${theme}"])`)
    .click();
  await expect(page.locator("html")).toHaveAttribute("data-theme", theme);
}

/** Runs axe with every WCAG 2.x A/AA tag and fails with a readable list. */
export async function expectNoAxeViolations(page: Page) {
  const results = await new AxeBuilder({ page }).withTags(WCAG_TAGS).analyze();
  const summary = results.violations.map(
    (v) =>
      `${v.id} (${v.impact}): ${v.help}\n` +
      v.nodes.map((n) => `    ${n.target.join(" ")}`).join("\n"),
  );
  expect(summary, summary.join("\n")).toEqual([]);
}

/**
 * WCAG 1.4.10: at 320 CSS px wide the page must not scroll sideways. Data
 * tables are exempt and scroll inside their own box, which doesn't widen the
 * page, so this measures the document.
 */
export async function expectNoHorizontalScroll(page: Page) {
  const overflow = await page.evaluate(
    () =>
      document.documentElement.scrollWidth -
      document.documentElement.clientWidth,
  );
  expect(overflow, "page scrolls sideways at this width").toBeLessThanOrEqual(
    0,
  );
}

export const REFLOW_VIEWPORT = { width: 320, height: 800 };
