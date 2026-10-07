import * as jose from 'jose';
import type { Env } from './constants';

/**
 * Firebase Admin capabilities over REST: look up a Firebase user by email, and
 * the access tokens push notifications use (delivery.ts).
 * Cloudflare Workers can't run the Node `firebase-admin` SDK, so this talks
 * to the same REST API that SDK wraps directly — a JWT-bearer OAuth2
 * exchange against a service account, then one Identity Toolkit call.
 *
 * These are the only things this project uses Admin-level Firebase access for.
 * ID token verification (the Worker's normal auth path) still goes through
 * the public JWKS in auth.ts and never touches this file.
 */

export interface GoogleAuthDeps {
	fetchImpl?: typeof fetch;
	now?: () => number;
}

function normalizePrivateKeyPem(pem: string): string {
	return pem.includes('\\n') ? pem.replace(/\\n/g, '\n') : pem;
}

export const SCOPE_IDENTITY_TOOLKIT = 'https://www.googleapis.com/auth/identitytoolkit';
export const SCOPE_FIREBASE_MESSAGING = 'https://www.googleapis.com/auth/firebase.messaging';

/**
 * Google access tokens, one per scope, kept until 5 minutes before they
 * expire. Concurrent callers share one refresh. Each scope gets its own
 * token, so a token for looking up users can't send pushes, and the reverse.
 */
const tokenCache = new Map<string, { token: string; expiresAtMs: number }>();
const refreshing = new Map<string, Promise<string>>();
const REFRESH_MARGIN_MS = 5 * 60 * 1000;

/** For tests: forget cached tokens. */
export function resetGoogleTokenCache(): void {
	tokenCache.clear();
	refreshing.clear();
}

export async function getGoogleAccessToken(
	env: Env,
	deps: GoogleAuthDeps,
	scope: string = SCOPE_IDENTITY_TOOLKIT,
): Promise<string> {
	if (!env.FIREBASE_SERVICE_ACCOUNT_EMAIL || !env.FIREBASE_SERVICE_ACCOUNT_PRIVATE_KEY) {
		throw new Error(
			'FIREBASE_SERVICE_ACCOUNT_EMAIL / FIREBASE_SERVICE_ACCOUNT_PRIVATE_KEY are not configured.',
		);
	}
	const cacheKey = `${env.FIREBASE_SERVICE_ACCOUNT_EMAIL} ${scope}`;
	const nowMs = (deps.now ?? Date.now)();
	const cached = tokenCache.get(cacheKey);
	if (cached && cached.expiresAtMs - REFRESH_MARGIN_MS > nowMs) return cached.token;

	const inFlight = refreshing.get(cacheKey);
	if (inFlight) return inFlight;
	const refresh = exchangeForAccessToken(env, deps, scope, nowMs)
		.then(({ token, expiresInSec }) => {
			tokenCache.set(cacheKey, { token, expiresAtMs: nowMs + expiresInSec * 1000 });
			return token;
		})
		.finally(() => refreshing.delete(cacheKey));
	refreshing.set(cacheKey, refresh);
	return refresh;
}

async function exchangeForAccessToken(
	env: Env,
	deps: GoogleAuthDeps,
	scope: string,
	nowMs: number,
): Promise<{ token: string; expiresInSec: number }> {
	const fetchImpl = deps.fetchImpl ?? fetch;
	const nowSec = Math.floor(nowMs / 1000);
	const key = await jose.importPKCS8(
		normalizePrivateKeyPem(env.FIREBASE_SERVICE_ACCOUNT_PRIVATE_KEY as string),
		'RS256',
	);
	const email = env.FIREBASE_SERVICE_ACCOUNT_EMAIL as string;
	const assertion = await new jose.SignJWT({ scope })
		.setProtectedHeader({ alg: 'RS256' })
		.setIssuer(email)
		.setSubject(email)
		.setAudience('https://oauth2.googleapis.com/token')
		.setIssuedAt(nowSec)
		.setExpirationTime(nowSec + 3600)
		.sign(key);

	const response = await fetchImpl('https://oauth2.googleapis.com/token', {
		method: 'POST',
		headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
		body: new URLSearchParams({
			grant_type: 'urn:ietf:params:oauth:grant-type:jwt-bearer',
			assertion,
		}),
		signal: AbortSignal.timeout(10_000),
	});
	if (!response.ok) {
		throw new Error(`Google OAuth token exchange failed (${response.status}).`);
	}
	const data = (await response.json()) as { access_token?: string; expires_in?: number };
	if (!data.access_token) {
		throw new Error('Google OAuth token exchange returned no access_token.');
	}
	return {
		token: data.access_token,
		expiresInSec: typeof data.expires_in === 'number' ? data.expires_in : 3600,
	};
}

export interface FirebaseUserByEmail {
	uid: string;
	emailVerified: boolean;
}

/** The Firebase user with `email` (UID and whether the email is verified), or null. */
export async function getFirebaseUserByEmail(
	env: Env,
	email: string,
	deps: GoogleAuthDeps = {},
): Promise<FirebaseUserByEmail | null> {
	const fetchImpl = deps.fetchImpl ?? fetch;
	const accessToken = await getGoogleAccessToken(env, deps);

	const response = await fetchImpl(
		`https://identitytoolkit.googleapis.com/v1/projects/${env.FIREBASE_PROJECT_ID}/accounts:lookup`,
		{
			method: 'POST',
			headers: {
				Authorization: `Bearer ${accessToken}`,
				'Content-Type': 'application/json',
			},
			body: JSON.stringify({ email: [email] }),
		},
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

/**
 * Deletes the Firebase user with this UID (Identity Toolkit accounts:delete,
 * by UID only, never by email). A user that doesn't exist counts as deleted,
 * so a retry after a lost response succeeds. Any other failure throws an
 * error whose message is a code safe to store: FIREBASE_DELETE_<status>.
 */
export async function deleteFirebaseUser(env: Env, uid: string, deps: GoogleAuthDeps = {}): Promise<void> {
	const fetchImpl = deps.fetchImpl ?? fetch;
	const accessToken = await getGoogleAccessToken(env, deps);
	const response = await fetchImpl(
		`https://identitytoolkit.googleapis.com/v1/projects/${env.FIREBASE_PROJECT_ID}/accounts:delete`,
		{
			method: 'POST',
			headers: {
				Authorization: `Bearer ${accessToken}`,
				'Content-Type': 'application/json',
			},
			body: JSON.stringify({ localId: uid, targetProjectId: env.FIREBASE_PROJECT_ID }),
			signal: AbortSignal.timeout(10_000),
		},
	);
	if (response.ok) return;
	const text = await response.text().catch(() => '');
	if (response.status === 400 && text.includes('USER_NOT_FOUND')) return;
	throw new Error(`FIREBASE_DELETE_${response.status}`);
}
