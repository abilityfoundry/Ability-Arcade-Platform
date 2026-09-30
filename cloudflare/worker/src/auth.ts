import * as jose from 'jose';
import { CARETAKER_COOKIE_NAME, COOKIE_MAX_AGE_SEC, COOKIE_NAME, type Env } from './constants';
import { lookupAccountById, requireRole, resolveAccount, type Role } from './accounts';
import { ACCESS_TOKEN_PREFIX, authenticateAccessToken, DeviceError } from './devices';
import { ValidationError } from './validate';

export interface AuthContext {
	playerId: string;
	/** How the Player was authenticated: Firebase token, session cookie, or a headset's access token. */
	source: 'bearer' | 'cookie' | 'device';
}

export interface AuthOptions {
	/**
	 * Accept a headset's access token. Only gameplay routes (saves, sync, the
	 * Player's own history) pass this: a headset is never a full Player, so it
	 * can't approve links, manage headsets or change the account.
	 */
	allowDevice?: boolean;
}

/** The bearer token on a request, or "". */
export function bearerFrom(request: Request): string {
	const header = request.headers.get('Authorization') || '';
	return header.toLowerCase().startsWith('bearer ') ? header.slice(7).trim() : '';
}

/** Headset credentials and access tokens carry an "aad_" prefix; Firebase JWTs never do. */
export function isDeviceToken(token: string): boolean {
	return token.startsWith('aad_');
}

function refuseDeviceToken(): never {
	throw new DeviceError('device_not_allowed', 'A headset can’t do this. Use the website or the app.');
}

export interface CaretakerAuthContext {
	caretakerId: string;
	/** Firebase token (the companion app) or session cookie (website). */
	source: 'bearer' | 'cookie';
}

function firebaseIssuer(projectId: string): string {
	return `https://securetoken.google.com/${projectId}`;
}

function jwksUrl(projectId: string): string {
	return `https://www.googleapis.com/service_accounts/v1/jwk/securetoken@system.gserviceaccount.com`;
}

export async function verifyFirebaseIdToken(
	token: string,
	projectId: string,
	getKey?: jose.JWTVerifyGetKey,
): Promise<{ sub: string; email?: string; emailVerified: boolean; authTime?: number }> {
	if (!token || token.split('.').length !== 3) {
		throw new AuthError('invalid_token', 'Malformed Firebase ID token.');
	}

	const key = getKey ?? jose.createRemoteJWKSet(new URL(jwksUrl(projectId)));

	let payload: jose.JWTPayload;
	try {
		const verified = await jose.jwtVerify(token, key, {
			issuer: firebaseIssuer(projectId),
			audience: projectId,
			algorithms: ['RS256'],
			clockTolerance: 30,
		});
		payload = verified.payload;
	} catch (err) {
		const message = err instanceof Error ? err.message : 'Token verification failed.';
		throw new AuthError('invalid_token', message);
	}

	const sub = typeof payload.sub === 'string' ? payload.sub.trim() : '';
	if (!sub) {
		throw new AuthError('invalid_token', 'Token is missing sub.');
	}

	if (payload.auth_time !== undefined && typeof payload.auth_time !== 'number') {
		throw new AuthError('invalid_token', 'Token has an invalid auth_time.');
	}

	const email = typeof payload.email === 'string' ? payload.email.trim() : undefined;
	const emailVerified = payload.email_verified === true;

	const authTime = typeof payload.auth_time === 'number' ? payload.auth_time : undefined;
	return { sub, email: email || undefined, emailVerified, authTime };
}

export class AuthError extends Error {
	constructor(
		public readonly code: 'invalid_token' | 'unauthorized' | 'missing_secret',
		message: string,
	) {
		super(message);
		this.name = 'AuthError';
	}
}

function encoder(): TextEncoder {
	return new TextEncoder();
}

async function hmacKey(secret: string): Promise<CryptoKey> {
	return crypto.subtle.importKey('raw', encoder().encode(secret), { name: 'HMAC', hash: 'SHA-256' }, false, [
		'sign',
		'verify',
	]);
}

function b64url(bytes: Uint8Array): string {
	let bin = '';
	for (const b of bytes) bin += String.fromCharCode(b);
	return btoa(bin).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/g, '');
}

function fromB64url(value: string): Uint8Array {
	const padded = value.replace(/-/g, '+').replace(/_/g, '/') + '==='.slice((value.length + 3) % 4);
	const bin = atob(padded);
	const out = new Uint8Array(bin.length);
	for (let i = 0; i < bin.length; i++) out[i] = bin.charCodeAt(i);
	return out;
}

/**
 * A signed session cookie value: the account ID, its role and an expiry.
 * The role is signed in, so a Player session can't be replayed as a
 * Caretaker one by renaming the cookie; requests still check the account.
 */
export async function issueSessionCookieValue(
	accountId: string,
	role: Role,
	secret: string,
	nowMs = Date.now(),
	ttlSec = COOKIE_MAX_AGE_SEC,
): Promise<string> {
	if (!secret) throw new AuthError('missing_secret', 'SESSION_SECRET is not configured.');
	const exp = Math.floor(nowMs / 1000) + ttlSec;
	const payload = JSON.stringify({ sub: accountId, role, exp });
	const payloadB64 = b64url(encoder().encode(payload));
	const key = await hmacKey(secret);
	const sig = new Uint8Array(await crypto.subtle.sign('HMAC', key, encoder().encode(payloadB64)));
	return `${payloadB64}.${b64url(sig)}`;
}

export async function verifySessionCookieValue(
	value: string,
	secret: string,
	nowMs = Date.now(),
): Promise<{ sub: string; role: Role }> {
	if (!secret) throw new AuthError('missing_secret', 'SESSION_SECRET is not configured.');
	const parts = value.split('.');
	if (parts.length !== 2) {
		throw new AuthError('invalid_token', 'Malformed session cookie.');
	}
	const [payloadB64, sigB64] = parts;
	const key = await hmacKey(secret);
	const expected = new Uint8Array(await crypto.subtle.sign('HMAC', key, encoder().encode(payloadB64)));
	const actual = fromB64url(sigB64);
	if (expected.length !== actual.length || !timingSafeEqual(expected, actual)) {
		throw new AuthError('invalid_token', 'Invalid session cookie signature.');
	}
	let parsed: { sub?: unknown; role?: unknown; exp?: unknown };
	try {
		parsed = JSON.parse(new TextDecoder().decode(fromB64url(payloadB64)));
	} catch {
		throw new AuthError('invalid_token', 'Malformed session cookie payload.');
	}
	if (typeof parsed.sub !== 'string' || !parsed.sub.trim()) {
		throw new AuthError('invalid_token', 'Session cookie is missing sub.');
	}
	if (parsed.role !== 'player' && parsed.role !== 'caretaker') {
		throw new AuthError('invalid_token', 'Session cookie is missing its role.');
	}
	if (typeof parsed.exp !== 'number' || parsed.exp <= Math.floor(nowMs / 1000)) {
		throw new AuthError('invalid_token', 'Session cookie expired.');
	}
	return { sub: parsed.sub, role: parsed.role };
}

function timingSafeEqual(a: Uint8Array, b: Uint8Array): boolean {
	if (a.length !== b.length) return false;
	let diff = 0;
	for (let i = 0; i < a.length; i++) diff |= a[i] ^ b[i];
	return diff === 0;
}

export function parseCookie(header: string | null, name: string): string | null {
	if (!header) return null;
	for (const part of header.split(';')) {
		const idx = part.indexOf('=');
		if (idx < 0) continue;
		const key = part.slice(0, idx).trim();
		if (key === name) return part.slice(idx + 1).trim();
	}
	return null;
}

export function sessionSetCookie(value: string, secure: boolean, cookieName: string = COOKIE_NAME): string {
	const parts = [
		`${cookieName}=${value}`,
		'Path=/',
		'HttpOnly',
		'SameSite=Lax',
		`Max-Age=${COOKIE_MAX_AGE_SEC}`,
	];
	if (secure) parts.push('Secure');
	return parts.join('; ');
}

export function sessionClearCookie(secure: boolean, cookieName: string = COOKIE_NAME): string {
	const parts = [`${cookieName}=`, 'Path=/', 'HttpOnly', 'SameSite=Lax', 'Max-Age=0'];
	if (secure) parts.push('Secure');
	return parts.join('; ');
}

/**
 * Verifies a session cookie for `role` and checks the account still exists
 * with that role. A cookie of the other role, or for a removed account, is
 * refused as an invalid session.
 */
async function authenticateSessionCookie(cookie: string, role: Role, env: Env): Promise<string> {
	const session = await verifySessionCookieValue(cookie, env.SESSION_SECRET);
	if (session.role !== role) {
		throw new AuthError('invalid_token', 'Session is not valid for this account type.');
	}
	const account = await lookupAccountById(env, session.sub);
	if (!account || account.role !== role) {
		throw new AuthError('invalid_token', 'Session is no longer valid.');
	}
	return account.accountId;
}

/**
 * Authenticates a Player: a Firebase ID token (headset, desktop) or the
 * Player session cookie (website). Three steps, kept separate: authenticate
 * the identity, resolve its account (never creating one), then require the
 * Player role.
 */
export async function authenticateRequest(
	request: Request,
	env: Env,
	getKey?: jose.JWTVerifyGetKey,
	options: AuthOptions = {},
): Promise<AuthContext> {
	const bearer = bearerFrom(request);
	if (bearer && isDeviceToken(bearer)) {
		// The prefix only picks the parser; a malformed headset token is refused,
		// never retried as a Firebase token.
		if (!options.allowDevice || !bearer.startsWith(ACCESS_TOKEN_PREFIX)) refuseDeviceToken();
		const { playerId } = await authenticateAccessToken(env, bearer);
		return { playerId, source: 'device' };
	}
	if (bearer) {
		const { sub, email } = await verifyFirebaseIdToken(bearer, env.FIREBASE_PROJECT_ID, getKey);
		const account = await resolveAccount(env, sub, email);
		requireRole(account, 'player');
		return { playerId: account.accountId, source: 'bearer' };
	}

	const cookie = parseCookie(request.headers.get('Cookie'), COOKIE_NAME);
	if (cookie) {
		const playerId = await authenticateSessionCookie(cookie, 'player', env);
		return { playerId, source: 'cookie' };
	}

	throw new AuthError('unauthorized', 'Missing Authorization bearer token or session cookie.');
}

/**
 * Authenticates a Caretaker: a Firebase ID token (the companion app) or the
 * Caretaker session cookie (website). The same three steps as
 * authenticateRequest: authenticate the identity, resolve its account (never
 * creating one), then require the Caretaker role. A token takes precedence
 * over a cookie sent with it.
 */
export async function authenticateCaretakerRequest(
	request: Request,
	env: Env,
	getKey?: jose.JWTVerifyGetKey,
): Promise<CaretakerAuthContext> {
	const bearer = bearerFrom(request);
	if (bearer && isDeviceToken(bearer)) refuseDeviceToken();
	if (bearer) {
		const { sub, email } = await verifyFirebaseIdToken(bearer, env.FIREBASE_PROJECT_ID, getKey);
		const account = await resolveAccount(env, sub, email);
		requireRole(account, 'caretaker');
		return { caretakerId: account.accountId, source: 'bearer' };
	}

	const cookie = parseCookie(request.headers.get('Cookie'), CARETAKER_COOKIE_NAME);
	if (!cookie) {
		throw new AuthError('unauthorized', 'Missing Authorization bearer token or Caretaker session cookie.');
	}
	const caretakerId = await authenticateSessionCookie(cookie, 'caretaker', env);
	return { caretakerId, source: 'cookie' };
}

/**
 * A playerId a client sends in a save, session or event must be the
 * authenticated Player's own account ID (or absent).
 */
export function assertSamePlayer(auth: AuthContext, clientPlayerId: unknown): void {
	if (clientPlayerId === undefined || clientPlayerId === null || clientPlayerId === '') {
		// A headset must name the Player on every upload, so data queued for one
		// Player can never be accepted under another's token.
		if (auth.source === 'device') {
			throw new ValidationError('Headset uploads must include the playerId.');
		}
		return;
	}
	if (clientPlayerId === auth.playerId) {
		return;
	}
	throw new AuthError('unauthorized', 'client playerId does not match the authenticated identity.');
}
