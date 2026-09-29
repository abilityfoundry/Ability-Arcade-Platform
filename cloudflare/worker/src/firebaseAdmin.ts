import * as jose from "jose";
import type { Env } from "./constants";

/**
 * Minimal Firebase Admin capability: look up a Firebase user by email.
 * Cloudflare Workers can't run the Node `firebase-admin` SDK, so this talks
 * to the same REST API that SDK wraps directly — a JWT-bearer OAuth2
 * exchange against a service account, then one Identity Toolkit call.
 *
 * This is the ONLY thing this project uses Admin-level Firebase access for.
 * ID token verification (the Worker's normal auth path) still goes through
 * the public JWKS in auth.ts and never touches this file.
 */

export interface GoogleAuthDeps {
  fetchImpl?: typeof fetch;
  now?: () => number;
}

function normalizePrivateKeyPem(pem: string): string {
  return pem.includes("\\n") ? pem.replace(/\\n/g, "\n") : pem;
}

async function getGoogleAccessToken(env: Env, deps: GoogleAuthDeps): Promise<string> {
  if (!env.FIREBASE_SERVICE_ACCOUNT_EMAIL || !env.FIREBASE_SERVICE_ACCOUNT_PRIVATE_KEY) {
    throw new Error(
      "FIREBASE_SERVICE_ACCOUNT_EMAIL / FIREBASE_SERVICE_ACCOUNT_PRIVATE_KEY are not configured."
    );
  }
  const fetchImpl = deps.fetchImpl ?? fetch;
  const nowMs = (deps.now ?? Date.now)();
  const nowSec = Math.floor(nowMs / 1000);

  const key = await jose.importPKCS8(
    normalizePrivateKeyPem(env.FIREBASE_SERVICE_ACCOUNT_PRIVATE_KEY),
    "RS256"
  );

  const assertion = await new jose.SignJWT({
    scope: "https://www.googleapis.com/auth/identitytoolkit",
  })
    .setProtectedHeader({ alg: "RS256" })
    .setIssuer(env.FIREBASE_SERVICE_ACCOUNT_EMAIL)
    .setSubject(env.FIREBASE_SERVICE_ACCOUNT_EMAIL)
    .setAudience("https://oauth2.googleapis.com/token")
    .setIssuedAt(nowSec)
    .setExpirationTime(nowSec + 3600)
    .sign(key);

  const response = await fetchImpl("https://oauth2.googleapis.com/token", {
    method: "POST",
    headers: { "Content-Type": "application/x-www-form-urlencoded" },
    body: new URLSearchParams({
      grant_type: "urn:ietf:params:oauth:grant-type:jwt-bearer",
      assertion,
    }),
  });
  if (!response.ok) {
    throw new Error(`Google OAuth token exchange failed (${response.status}).`);
  }
  const data = (await response.json()) as { access_token?: string };
  if (!data.access_token) {
    throw new Error("Google OAuth token exchange returned no access_token.");
  }
  return data.access_token;
}

export interface FirebaseUserByEmail {
  uid: string;
  emailVerified: boolean;
}

/** The Firebase user with `email` (UID and whether the email is verified), or null. */
export async function getFirebaseUserByEmail(
  env: Env,
  email: string,
  deps: GoogleAuthDeps = {}
): Promise<FirebaseUserByEmail | null> {
  const fetchImpl = deps.fetchImpl ?? fetch;
  const accessToken = await getGoogleAccessToken(env, deps);

  const response = await fetchImpl(
    `https://identitytoolkit.googleapis.com/v1/projects/${env.FIREBASE_PROJECT_ID}/accounts:lookup`,
    {
      method: "POST",
      headers: {
        Authorization: `Bearer ${accessToken}`,
        "Content-Type": "application/json",
      },
      body: JSON.stringify({ email: [email] }),
    }
  );
  if (!response.ok) {
    throw new Error(`Firebase user lookup failed (${response.status}).`);
  }
  const data = (await response.json()) as {
    users?: Array<{ localId: string; emailVerified?: boolean }>;
  };
  const user = data.users?.[0];
  return user ? { uid: user.localId, emailVerified: user.emailVerified === true } : null;
}
