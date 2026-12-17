import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import type { Env } from '../src/constants';
import * as jose from 'jose';
import { handleRequest } from '../src/index';
import type { GoogleAuthDeps } from '../src/firebaseAdmin';
import { SqliteD1 } from './sqlite-d1';

export const PROJECT_ID = 'ability-foundry';
export const SESSION_SECRET = 'unit-test-session-secret-32bytes!';

// Throwaway 2048-bit RSA keypair, test fixture only — never used outside
// this test suite, not a real service account. Lets tests exercise the real
// JWT-bearer signing code path in firebaseAdmin.ts without any live network
// or real Google credentials.
export const TEST_SERVICE_ACCOUNT_EMAIL = 'test-service-account@ability-foundry.iam.gserviceaccount.com';
export const TEST_SERVICE_ACCOUNT_PRIVATE_KEY_PEM = `-----BEGIN PRIVATE KEY-----
MIIEvQIBADANBgkqhkiG9w0BAQEFAASCBKcwggSjAgEAAoIBAQC1WXF6Xk5VYO7+
ie1TzC2AaDi70wxRkcRS31hN7q+JJ8csUfWiyA8MtztFbnsbjAuy7ZWAq9EJDVri
YHaMEGIrAvFvrmnYLPuz3KszWJK6VzuU954pksRcGfH8/4902bJvolWhseKFc0S8
+TpNZXW5eScGMGB+p2WcpyAmLwTYZzscpRS3nCQze46ckZPRg9CkwH2JoAG0fjbi
BgvZXQ2mT83aKE/YdZ7ba47i8KKrDoLJBjpsHi6kErXvIKEHovQmuf8Rph12Az15
vCulrvL6A7brrYQgeszNIzBx5oAbrQ8OoGIT6/c5MT5hKgnDH4UpKg1y9kktcbym
B215TxkTAgMBAAECggEAEz53EsewI1JCekNTqmlHyNEGeDP4oi1IOo0V10tFWFYe
xh66ZLg7FJvbD86eBLnTQf0BOOLCr2W557zZx5ozeKH60eGdvMFlQlxf1HaJN3nr
Si8OmxXGfYmJStIpvHofe8YrtRll0sh9GlqOK8lg+ToYgIkgrEACQeHgQP0LVBVO
ZAl71TJg221HWlia4HNsexypy1/YiXzQLHGH1H0wigsmszbbyD89Zj+wllwu5i26
Jps2/MlfCFQeiyszcPzHOwPNRDDyjjL5ogFJoHSYUqQ8yUfjZbJFAtDIhjTWRF+D
LBN83ghK3ZZNByvmNm/AXu3XWWf4Zq132MWoB499sQKBgQDq0BgF/ottm69KRMzm
lXbCaCweCpHaIibul6BMTMOYMKkCto2CGv/HhkXWEb/Scx8z969iz56txUcYQjJF
tHnoQcPJAeSMPePxHzJC4qVT8q4ngMdpFCA1/E0eDqp/Df4uE3uuZpVkn99X6s4j
o27at2SDjjAgRG3V8eVeIUQiQwKBgQDFtmegNeansRmraIASXrJ8QzNAXxkzd7bD
bm136jVVKwLGREDuNAbZ+7/RS1+zXS69Lq19vOpC1j/sjNwmWOnCxw1H+F+a27U3
THYnyo6lE0buPcMz2wV5o+EoYeVaSxK1MQKLKos77runNESe09fNe0eGf3pIGhH/
sHOtMthI8QKBgGn+Ownhp/B3OT4OJmvjhfMlcNyyqrnLdsV2nj4y3IvDU1dNLj1P
kKvxGW8THgKSQsCDiqDQ1XDdP0VdBDJg0DKeFRGUECWZ/l2mVlrI0hY90o00XU86
bXvRAsKRnjayC02jL84+sir0261k6V4+9Ng3tmCH+4NlQCs2APJnk8jfAoGBAImj
ilCGNaTYLb6eaUpgknDfd3aAvdKOrLUw0xR//9DiuHO+YFVz8rEeCVNy3ZTIchlR
vYWjVpJhBO9wwHIRw+rNF/nadvQfr/BnUnoxEUzqNp70cEhRWWZtJ/os7LYHPWbW
T6cCXxvB/vFP+dV4NOvfvtNrO32maJFQDbethdSBAoGATjzClRqs/S2PyQ+Qml4L
HHeZrpsYNy2ySNK+DOvVdx+NpsoYMHsX3c05ePMDjgJ/5OlH/60ME1VtOiVPZg35
urYDWxTRDF8WekM/kR3mOXaTAAoKpZZg/bmkSMxwAtJJ5Cu8nl65irV2TOM5H4Q5
Nz12fCegU6PELUCFuiETxmc=
-----END PRIVATE KEY-----`;

interface R2Entry {
	bytes: Uint8Array;
	etag: string;
	uploaded: Date;
	httpMetadata?: R2HTTPMetadata;
	customMetadata?: Record<string, string>;
}

export class MemoryR2 {
	private store = new Map<string, R2Entry>();
	private n = 0;

	async get(key: string): Promise<R2ObjectBody | null> {
		const entry = this.store.get(key);
		if (!entry) return null;
		const bytes = entry.bytes;
		return {
			etag: entry.etag,
			httpMetadata: entry.httpMetadata,
			customMetadata: entry.customMetadata,
			get body() {
				return new Response(bytes).body;
			},
			text: async () => new TextDecoder().decode(bytes),
			arrayBuffer: async () => bytes.slice().buffer,
		} as unknown as R2ObjectBody;
	}

	async put(
		key: string,
		value: Parameters<R2Bucket['put']>[1],
		options?: R2PutOptions,
	): Promise<R2Object> {
		this.maybeFail();
		const bytes =
			typeof value === 'string'
				? new TextEncoder().encode(value)
				: new Uint8Array(await new Response(value as BodyInit).arrayBuffer());
		const etag = `"${++this.n}"`;
		this.store.set(key, {
			bytes,
			etag,
			uploaded: new Date(),
			httpMetadata: options?.httpMetadata as R2HTTPMetadata | undefined,
			customMetadata: options?.customMetadata,
		});
		return { etag } as R2Object;
	}

	/** Fails the next `failures` calls to put, list or delete (to test retries). */
	failures = 0;

	private maybeFail(): void {
		if (this.failures > 0) {
			this.failures--;
			throw new Error('R2 unavailable');
		}
	}

	async delete(keys: string | string[]): Promise<void> {
		this.maybeFail();
		for (const key of Array.isArray(keys) ? keys : [keys]) this.store.delete(key);
	}

	/** Lists by prefix, two keys per page, so paging is exercised. */
	async list(options: { prefix?: string; cursor?: string } = {}) {
		this.maybeFail();
		const keys = [...this.store.keys()].filter((k) => k.startsWith(options.prefix ?? '')).sort();
		const start = options.cursor ? Number(options.cursor) : 0;
		const page = keys.slice(start, start + 2);
		const truncated = start + 2 < keys.length;
		return {
			objects: page.map((key) => ({ key, uploaded: this.store.get(key)!.uploaded })),
			truncated,
			cursor: truncated ? String(start + 2) : undefined,
		};
	}

	/** Test helper: makes an object look older (for sweeps that spare new uploads). */
	age(key: string, ms: number): void {
		const entry = this.store.get(key);
		if (entry) entry.uploaded = new Date(entry.uploaded.getTime() - ms);
	}

	has(key: string): boolean {
		return this.store.has(key);
	}

	raw(key: string): string | undefined {
		const entry = this.store.get(key);
		return entry ? new TextDecoder().decode(entry.bytes) : undefined;
	}

	bytes(key: string): Uint8Array | undefined {
		return this.store.get(key)?.bytes;
	}

	keys(): string[] {
		return [...this.store.keys()];
	}
}

/** A test image from test/fixtures/avatars. */
export function avatarFixture(name: string): Uint8Array {
	return new Uint8Array(readFileSync(join(import.meta.dirname, 'fixtures', 'avatars', name)));
}

export function sampleSave(playerId: string, updatedAt: string, extra?: Record<string, unknown>) {
	return {
		schemaVersion: 1,
		playerId,
		createdAt: updatedAt,
		updatedAt,
		lastPlayedAt: updatedAt,
		lastPlatform: 'vr',
		lastGame: 'monster_mash',
		xogold: 3,
		unlockedItemIds: [] as string[],
		games: {
			monsterMash: { currentLevel: 1 },
			musicCafe: { currentLevel: 0, levelVariant: 0 },
			cloudyGarden: { currentLevel: 0 },
		},
		settings: { locale: 'en', ttsOn: true, arMode: false, desaturated: false, contrastEnhanced: false },
		inputCalibration: { mode: '', holdTime: 0, tapDuration: 0, canHold: true, primaryPath: '' },
		...extra,
	};
}

export function sampleSession(playerId: string, sessionId: string, ended = false) {
	return {
		sessionId,
		playerId,
		game: 'monster_mash',
		platform: 'vr',
		startedAt: '2026-09-16T10:00:00.000Z',
		endedAt: ended ? '2026-09-16T10:05:00.000Z' : '',
		durationSec: ended ? 300 : 0,
		hasDuration: ended,
		startLevel: 1,
		hasStartLevel: true,
		endLevel: ended ? 1 : 0,
		hasEndLevel: ended,
		result: ended ? 'ended' : '',
		schemaVersion: 1,
		appVersion: '0.1.0',
	};
}

export function sampleEvent(playerId: string, sessionId: string, eventId: string, type = 'session_started') {
	return {
		eventId,
		playerId,
		sessionId,
		timestamp: '2026-09-16T10:00:00.000Z',
		game: 'monster_mash',
		platform: 'vr',
		eventType: type,
		level: 1,
		hasLevel: true,
		payloadJson: JSON.stringify({ startLevel: 1, hasStartLevel: true }),
		schemaVersion: 1,
	};
}

let keys: { privateKey: CryptoKey; getKey: jose.JWTVerifyGetKey } | null = null;

export async function testKeys() {
	if (keys) return keys;
	const pair = await jose.generateKeyPair('RS256');
	const jwk = await jose.exportJWK(pair.publicKey);
	jwk.kid = 'test-kid';
	jwk.use = 'sig';
	jwk.alg = 'RS256';
	keys = {
		privateKey: pair.privateKey,
		getKey: jose.createLocalJWKSet({ keys: [jwk] }),
	};
	return keys;
}

/**
 * A stable test email for a UID that doesn't contain the UID, so tests that
 * check a Firebase UID never appears in a response aren't tripped by it.
 */
export function defaultEmail(uid: string): string {
	let hash = 2166136261;
	for (const ch of uid) hash = Math.imul(hash ^ ch.charCodeAt(0), 16777619) >>> 0;
	return `user-${hash.toString(16)}@example.com`;
}

/**
 * A Firebase ID token signed by the test key. Carries a verified email
 * (defaultEmail(sub)) unless `email` or `emailVerified` say otherwise.
 */
export async function firebaseToken(
	sub: string,
	options: {
		iss?: string;
		aud?: string;
		expPast?: boolean;
		email?: string | null;
		emailVerified?: boolean;
		extra?: Record<string, unknown>;
	} = {},
): Promise<string> {
	const { privateKey } = await testKeys();
	const now = Math.floor(Date.now() / 1000);
	const email = options.email === undefined ? defaultEmail(sub) : options.email;
	const claims: Record<string, unknown> = email
		? { email, email_verified: options.emailVerified ?? true }
		: {};
	const jwt = new jose.SignJWT({ ...claims, ...options.extra })
		.setProtectedHeader({ alg: 'RS256', kid: 'test-kid' })
		.setSubject(sub)
		.setIssuer(options.iss ?? `https://securetoken.google.com/${PROJECT_ID}`)
		.setAudience(options.aud ?? PROJECT_ID)
		.setIssuedAt(now)
		.setExpirationTime(options.expPast ? now - 120 : now + 3600);
	return jwt.sign(privateKey);
}

export async function tokenWithOtherKey(sub: string): Promise<string> {
	const other = await jose.generateKeyPair('RS256');
	return new jose.SignJWT({})
		.setProtectedHeader({ alg: 'RS256', kid: 'test-kid' })
		.setSubject(sub)
		.setIssuer(`https://securetoken.google.com/${PROJECT_ID}`)
		.setAudience(PROJECT_ID)
		.setIssuedAt()
		.setExpirationTime('1h')
		.sign(other.privateKey);
}

/** An Env whose DB is real SQLite with every migration applied. */
export function createEnv(): Env & { SAVES: MemoryR2; AVATARS: MemoryR2; DB: D1Database & SqliteD1 } {
	return {
		SAVES: new MemoryR2() as unknown as R2Bucket & MemoryR2,
		AVATARS: new MemoryR2() as unknown as R2Bucket & MemoryR2,
		DB: new SqliteD1() as unknown as D1Database & SqliteD1,
		FIREBASE_PROJECT_ID: PROJECT_ID,
		SESSION_SECRET,
		DEVICE_TOKEN_SECRET: 'unit-test-device-token-secret-32b!',
		ALLOWED_ORIGINS: 'http://localhost:4321',
		FIREBASE_SERVICE_ACCOUNT_EMAIL: TEST_SERVICE_ACCOUNT_EMAIL,
		FIREBASE_SERVICE_ACCOUNT_PRIVATE_KEY: TEST_SERVICE_ACCOUNT_PRIVATE_KEY_PEM,
	} as Env & { SAVES: MemoryR2; AVATARS: MemoryR2; DB: D1Database & SqliteD1 };
}

/**
 * Fakes both Google calls firebaseAdmin.ts makes (the OAuth2 token exchange,
 * then the Identity Toolkit accounts:lookup) so tests never hit the network.
 * The JWT-bearer assertion itself is still really signed/would-be-verified —
 * only the two outbound fetches are stubbed.
 */
/**
 * `emailToUser` maps an email to its Firebase UID (email verified) or to
 * `{ uid, emailVerified }`.
 */
export function mockGoogleAuthDeps(
	emailToUser: Record<string, string | { uid: string; emailVerified: boolean }>,
): GoogleAuthDeps {
	return {
		fetchImpl: (async (input: RequestInfo | URL, init?: RequestInit) => {
			const url = typeof input === 'string' ? input : input.toString();
			if (url.startsWith('https://oauth2.googleapis.com/token')) {
				return new Response(JSON.stringify({ access_token: 'test-access-token' }), {
					status: 200,
					headers: { 'Content-Type': 'application/json' },
				});
			}
			if (url.includes('identitytoolkit.googleapis.com') && url.includes('accounts:lookup')) {
				const body = JSON.parse(String(init?.body ?? '{}')) as { email?: string[] };
				const email = body.email?.[0] ?? '';
				const entry = emailToUser[email];
				const user = typeof entry === 'string' ? { uid: entry, emailVerified: true } : entry;
				const users = user ? [{ localId: user.uid, emailVerified: user.emailVerified }] : [];
				return new Response(JSON.stringify({ users }), {
					status: 200,
					headers: { 'Content-Type': 'application/json' },
				});
			}
			throw new Error(`mockGoogleAuthDeps: unexpected fetch to ${url}`);
		}) as typeof fetch,
	};
}

export async function api(
	env: Env,
	method: string,
	path: string,
	options: {
		token?: string;
		cookie?: string;
		body?: BodyInit;
		json?: unknown;
		headers?: Record<string, string>;
		googleAuthDeps?: GoogleAuthDeps;
	} = {},
): Promise<{ status: number; json: any; headers: Headers; bytes: Uint8Array }> {
	const { getKey } = await testKeys();
	const headers: Record<string, string> = { 'Content-Type': 'application/json', ...options.headers };
	if (options.token) headers.Authorization = `Bearer ${options.token}`;
	if (options.cookie) headers.Cookie = options.cookie;
	const request = new Request(`https://example.com${path}`, {
		method,
		headers,
		body: options.json !== undefined ? JSON.stringify(options.json) : options.body,
	});
	const response = await handleRequest(request, env, getKey, options.googleAuthDeps);
	const bytes = new Uint8Array(await response.arrayBuffer());
	const text = new TextDecoder().decode(bytes);
	let parsed: any = null;
	try {
		parsed = text ? JSON.parse(text) : null;
	} catch {
		parsed = text;
	}
	return { status: response.status, json: parsed, headers: response.headers, bytes };
}

/**
 * Signs `uid` up with `role` through POST /v1/accounts, as the website does,
 * and returns the new account ID.
 */
export async function signUp(
	env: Env,
	uid: string,
	role: 'player' | 'caretaker',
	options: { email?: string } = {},
): Promise<string> {
	const token = await firebaseToken(uid, options.email ? { email: options.email } : {});
	const res = await api(env, 'POST', '/v1/accounts', { token, json: { role } });
	if (res.status !== 201) {
		throw new Error(`signUp(${uid}, ${role}) failed: ${res.status} ${JSON.stringify(res.json)}`);
	}
	return res.json.accountId;
}

/** A session cookie header for an existing account, through the session exchange. */
export async function sessionCookie(
	env: Env,
	uid: string,
	role: 'player' | 'caretaker',
	options: { email?: string } = {},
): Promise<string> {
	const path = role === 'player' ? '/v1/auth/session' : '/v1/caretaker/auth/session';
	const idToken = await firebaseToken(uid, options.email ? { email: options.email } : {});
	const res = await api(env, 'POST', path, { json: { idToken } });
	if (res.status !== 200) {
		throw new Error(`sessionCookie(${uid}, ${role}) failed: ${res.status} ${JSON.stringify(res.json)}`);
	}
	return (res.headers.get('Set-Cookie') || '').split(';')[0];
}

/**
 * Links a new headset to `uid` (already signed up as `role`) the way a headset
 * does: ask for a code, the owner approves it, the headset collects its
 * credential. Returns what the headset is given.
 */
export async function linkHeadset(env: Env, uid: string, role: 'player' | 'caretaker', name = 'Quest 3') {
	const code = await api(env, 'POST', '/v1/device/authorizations', { json: { deviceName: name } });
	if (code.status !== 201) throw new Error(`linkHeadset: code ${code.status} ${JSON.stringify(code.json)}`);
	const answer = role === 'player' ? 'me' : 'caretaker';
	const approved = await api(env, 'POST', `/v1/${answer}/device-authorizations/${code.json.userCode}/approve`, {
		token: await firebaseToken(uid),
	});
	if (approved.status !== 200) throw new Error(`linkHeadset: approve ${approved.status} ${JSON.stringify(approved.json)}`);
	const issued = await api(env, 'POST', '/v1/device/token', { json: { deviceCode: code.json.deviceCode } });
	if (issued.status !== 200) throw new Error(`linkHeadset: token ${issued.status} ${JSON.stringify(issued.json)}`);
	return issued.json as { deviceId: string; deviceCredential: string; owner: { role: string } };
}
