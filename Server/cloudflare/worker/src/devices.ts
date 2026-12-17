import type { Env } from './constants';
import { isAccountActive, type Account } from './accounts';
import { avatarOf, type Avatar, type AvatarColumns } from './avatars';

/**
 * Headsets: sign-in by device code (RFC 8628 device authorization grant) and
 * the headset's own credential.
 *
 * Three secrets, kept apart:
 *   - device code: held by the headset while it waits; 10 minutes, single use.
 *   - device credential ("aad_dc_…"): held by the headset once linked; rotated
 *     by the headset, expires after 90 days unused.
 *   - access token ("aad_at_…"): one Player, one hour, HMAC-signed with
 *     DEVICE_TOKEN_SECRET (never SESSION_SECRET, so it can't pass as a cookie).
 * The user code shown on screen only identifies a request for the approval
 * page; it never retrieves anything. Only hashes of the device code and the
 * credential are stored.
 *
 * What a headset may do follows from its owner, read on every request: a
 * Player's headset acts only as that Player; a Caretaker's headset acts as any
 * Player the Caretaker is linked to at that moment.
 */

export const DEVICE_CODE_TTL_SEC = 10 * 60;
export const DEVICE_POLL_INTERVAL_SEC = 5;
export const SLOW_DOWN_STEP_SEC = 5;
export const MAX_POLL_INTERVAL_SEC = 120;
export const ACCESS_TOKEN_TTL_SEC = 60 * 60;
export const DEVICE_IDLE_EXPIRY_DAYS = 90;
/** last_seen_at is written at most this often, to keep reads cheap. */
const LAST_SEEN_RESOLUTION_MS = 60 * 60 * 1000;
/** Wrong codes allowed per account per window before code entry pauses. */
export const WRONG_CODE_LIMIT = 10;
export const WRONG_CODE_WINDOW_SEC = 10 * 60;

export const CREDENTIAL_PREFIX = 'aad_dc_';
export const ACCESS_TOKEN_PREFIX = 'aad_at_';
const ACCESS_TOKEN_VERSION = 1;
const ACCESS_TOKEN_TYPE = 'device_player';

/** 20 consonants: no vowels (so no words), no 0/O or 1/I look-alikes. */
const USER_CODE_ALPHABET = 'BCDFGHJKLMNPQRSTVWXZ';

export type DeviceErrorCode =
	| 'authorization_pending'
	| 'slow_down'
	| 'access_denied'
	| 'expired_token'
	| 'invalid_grant'
	| 'device_revoked'
	| 'invalid_token'
	| 'token_expired'
	| 'device_not_allowed'
	| 'not_found'
	| 'rate_limited'
	| 'no_longer_pending'
	| 'invalid_ticket';

const STATUS: Record<DeviceErrorCode, number> = {
	authorization_pending: 400,
	slow_down: 400,
	access_denied: 400,
	expired_token: 400,
	invalid_grant: 400,
	device_revoked: 401,
	invalid_token: 401,
	token_expired: 401,
	device_not_allowed: 403,
	not_found: 404,
	rate_limited: 429,
	no_longer_pending: 409,
	invalid_ticket: 403,
};

export class DeviceError extends Error {
	constructor(
		public readonly code: DeviceErrorCode,
		message: string,
		public readonly extra: Record<string, unknown> = {},
		public readonly retryAfterSec?: number,
	) {
		super(message);
		this.name = 'DeviceError';
	}

	get status(): number {
		return STATUS[this.code];
	}
}

/* --- Encoding, hashing, random ------------------------------------------ */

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

function randomSecret(bytes = 32): string {
	return b64url(crypto.getRandomValues(new Uint8Array(bytes)));
}

export async function sha256Hex(value: string): Promise<string> {
	const digest = new Uint8Array(await crypto.subtle.digest('SHA-256', new TextEncoder().encode(value)));
	return Array.from(digest, (b) => b.toString(16).padStart(2, '0')).join('');
}

/** A new user code: 8 characters from USER_CODE_ALPHABET, unbiased. */
export function newUserCode(): string {
	const out: string[] = [];
	while (out.length < 8) {
		const [byte] = crypto.getRandomValues(new Uint8Array(1));
		// 240 is the largest multiple of 20 below 256: rejecting the rest keeps every letter equally likely.
		if (byte < 240) out.push(USER_CODE_ALPHABET[byte % USER_CODE_ALPHABET.length]);
	}
	return out.join('');
}

/** "bcdf-ghjk", "BCDF GHJK" → "BCDFGHJK"; null if it can't be a user code. */
export function normalizeUserCode(input: unknown): string | null {
	if (typeof input !== 'string') return null;
	const code = input.toUpperCase().replace(/[\s-]/g, '');
	if (code.length !== 8) return null;
	for (const ch of code) if (!USER_CODE_ALPHABET.includes(ch)) return null;
	return code;
}

export function formatUserCode(code: string): string {
	return `${code.slice(0, 4)}-${code.slice(4)}`;
}

function iso(ms: number): string {
	return new Date(ms).toISOString();
}

/* --- Rate limits --------------------------------------------------------- */

/**
 * A coarse limit from a Workers Rate Limiting binding (per Cloudflare
 * location, approximate). Skipped when the binding isn't configured, as in
 * tests and local development.
 */
export async function rateLimit(limiter: RateLimit | undefined, key: string): Promise<void> {
	if (!limiter) return;
	const { success } = await limiter.limit({ key });
	if (!success) {
		throw new DeviceError('rate_limited', 'Too many requests. Wait a minute, then try again.', {}, 60);
	}
}

/** The caller's IP, as Cloudflare reports it, for per-IP limits. */
export function clientIp(request: Request): string {
	return request.headers.get('CF-Connecting-IP') || 'unknown';
}

/**
 * The exact limit on wrong codes, per account: a wrong code matches no
 * request, so the count is kept for the person entering codes. Refuses once
 * the account has used up its window.
 */
async function assertCanEnterCode(env: Env, accountId: string, nowMs: number): Promise<void> {
	const row = await env.DB.prepare(
		`SELECT window_started_at, wrong FROM code_entry_attempts WHERE account_id = ?`,
	)
		.bind(accountId)
		.first<{ window_started_at: string; wrong: number }>();
	if (!row) return;
	const windowEnds = Date.parse(row.window_started_at) + WRONG_CODE_WINDOW_SEC * 1000;
	if (nowMs < windowEnds && row.wrong >= WRONG_CODE_LIMIT) {
		throw new DeviceError(
			'rate_limited',
			'Too many codes that didn’t match. Wait a few minutes, then try again.',
			{},
			Math.ceil((windowEnds - nowMs) / 1000),
		);
	}
}

async function countWrongCode(env: Env, accountId: string, nowMs: number): Promise<void> {
	const windowStart = iso(nowMs - WRONG_CODE_WINDOW_SEC * 1000);
	await env.DB.prepare(
		`INSERT INTO code_entry_attempts (account_id, window_started_at, wrong) VALUES (?, ?, 1)
     ON CONFLICT (account_id) DO UPDATE SET
       wrong = CASE WHEN window_started_at < ? THEN 1 ELSE wrong + 1 END,
       window_started_at = CASE WHEN window_started_at < ? THEN excluded.window_started_at ELSE window_started_at END`,
	)
		.bind(accountId, iso(nowMs), windowStart, windowStart)
		.run();
}

/* --- Device authorization (the headset asks) ----------------------------- */

export interface NewAuthorization {
	deviceCode: string;
	userCode: string;
	verificationUri: string;
	verificationUriComplete: string;
	expiresIn: number;
	interval: number;
}

/** Validates a headset's name: 1-60 characters after trimming. */
export function cleanDeviceName(input: unknown): string | null {
	if (typeof input !== 'string') return null;
	const name = input.replace(/\s+/g, ' ').trim();
	return name.length >= 1 && name.length <= 60 ? name : null;
}

export async function createAuthorization(
	env: Env,
	deviceName: string,
	siteOrigin: string,
	nowMs = Date.now(),
): Promise<NewAuthorization> {
	// Rows past their expiry are treated as expired; a day later they're removed.
	await env.DB.prepare(`DELETE FROM device_authorizations WHERE expires_at < ? AND status <> 'consumed'`)
		.bind(iso(nowMs - 24 * 60 * 60 * 1000))
		.run();

	for (let attempt = 0; attempt < 5; attempt++) {
		const deviceCode = randomSecret();
		const userCode = newUserCode();
		try {
			await env.DB.prepare(
				`INSERT INTO device_authorizations
           (authorization_id, device_code_hash, user_code, device_name, status, created_at, expires_at, interval_sec)
         VALUES (?, ?, ?, ?, 'pending', ?, ?, ?)`,
			)
				.bind(
					crypto.randomUUID(),
					await sha256Hex(deviceCode),
					userCode,
					deviceName,
					iso(nowMs),
					iso(nowMs + DEVICE_CODE_TTL_SEC * 1000),
					DEVICE_POLL_INTERVAL_SEC,
				)
				.run();
			const verificationUri = `${siteOrigin}/link`;
			return {
				deviceCode,
				userCode: formatUserCode(userCode),
				verificationUri,
				verificationUriComplete: `${verificationUri}?code=${formatUserCode(userCode)}`,
				expiresIn: DEVICE_CODE_TTL_SEC,
				interval: DEVICE_POLL_INTERVAL_SEC,
			};
		} catch (err) {
			// A live request already has this user code: draw another.
			if (attempt === 4) throw err;
		}
	}
	throw new Error('Could not create a device authorization.');
}

type AuthorizationRow = {
	authorization_id: string;
	user_code: string;
	device_name: string;
	status: 'pending' | 'approved' | 'denied' | 'consumed';
	approved_account_id: string | null;
	created_at: string;
	expires_at: string;
	interval_sec: number;
	last_polled_at: string | null;
};

export interface IssuedCredential {
	deviceId: string;
	deviceCredential: string;
	owner: { role: Account['role']; displayName: string | null };
}

/**
 * The headset polls with its device code. Answers pending, slow_down,
 * denied or expired, or, once approved, issues the credential exactly once:
 * the authorization moves to consumed with this call's device ID, and the
 * device row is inserted only where that update is what consumed it.
 */
export async function pollToken(env: Env, deviceCode: string, nowMs = Date.now()): Promise<IssuedCredential> {
	const row = await env.DB.prepare(
		`SELECT authorization_id, user_code, device_name, status, approved_account_id, created_at, expires_at,
            interval_sec, last_polled_at
     FROM device_authorizations WHERE device_code_hash = ?`,
	)
		.bind(await sha256Hex(deviceCode))
		.first<AuthorizationRow>();
	if (!row || row.status === 'consumed') {
		throw new DeviceError('invalid_grant', 'This code isn’t valid. Get a new code on the headset.');
	}
	const now = iso(nowMs);
	if (Date.parse(row.expires_at) <= nowMs) {
		throw new DeviceError('expired_token', 'This code has expired. Get a new code on the headset.');
	}
	if (row.status === 'denied') {
		throw new DeviceError('access_denied', 'Linking this headset was declined.');
	}

	if (row.status === 'pending') {
		const tooSoon =
			row.last_polled_at !== null && nowMs - Date.parse(row.last_polled_at) < row.interval_sec * 1000;
		if (tooSoon) {
			const interval = Math.min(row.interval_sec + SLOW_DOWN_STEP_SEC, MAX_POLL_INTERVAL_SEC);
			await env.DB.prepare(
				`UPDATE device_authorizations SET interval_sec = ?, last_polled_at = ?
         WHERE authorization_id = ? AND status = 'pending'`,
			)
				.bind(interval, now, row.authorization_id)
				.run();
			throw new DeviceError('slow_down', 'Polling too often.', { interval });
		}
		await env.DB.prepare(
			`UPDATE device_authorizations SET last_polled_at = ? WHERE authorization_id = ? AND status = 'pending'`,
		)
			.bind(now, row.authorization_id)
			.run();
		throw new DeviceError('authorization_pending', 'Waiting for someone to enter the code.', {
			interval: row.interval_sec,
		});
	}

	// Approved: consume it, once.
	const deviceId = crypto.randomUUID();
	const deviceCredential = CREDENTIAL_PREFIX + randomSecret();
	const results = await env.DB.batch([
		env.DB.prepare(
			`UPDATE device_authorizations SET status = 'consumed', device_id = ?
       WHERE authorization_id = ? AND status = 'approved' AND expires_at > ?
         AND EXISTS (SELECT 1 FROM accounts a
                     WHERE a.account_id = device_authorizations.approved_account_id AND a.deleted_at IS NULL)`,
		).bind(deviceId, row.authorization_id, now),
		env.DB.prepare(
			`INSERT INTO devices (device_id, owner_account_id, name, credential_hash, credential_issued_at, created_at, last_seen_at)
       SELECT device_id, approved_account_id, device_name, ?, ?, ?, ?
       FROM device_authorizations
       WHERE authorization_id = ? AND status = 'consumed' AND device_id = ?`,
		).bind(await sha256Hex(deviceCredential), now, now, now, row.authorization_id, deviceId),
	]);
	if ((results[0]?.meta?.changes ?? 0) !== 1) {
		if (row.approved_account_id && !(await isAccountActive(env, row.approved_account_id))) {
			throw new DeviceError('access_denied', 'The account that approved this headset was deleted.');
		}
		throw new DeviceError('invalid_grant', 'This code has already been used. Get a new code on the headset.');
	}

	const owner = await env.DB.prepare(
		`SELECT a.role,
            COALESCE(p.display_name, c.display_name) AS display_name
     FROM accounts a
     LEFT JOIN players p ON p.player_id = a.account_id
     LEFT JOIN caretakers c ON c.caretaker_id = a.account_id
     WHERE a.account_id = ?`,
	)
		.bind(row.approved_account_id)
		.first<{ role: Account['role']; display_name: string | null }>();
	return {
		deviceId,
		deviceCredential,
		owner: { role: owner?.role ?? 'player', displayName: owner?.display_name ?? null },
	};
}

/* --- Approval (a signed-in person enters the code) ----------------------- */

export interface AuthorizationPreview {
	userCode: string;
	deviceName: string;
	createdAt: string;
	expiresAt: string;
}

/**
 * Finds the live request for a user code, for the approval page. A wrong
 * code counts against the account's code-entry limit.
 */
async function findLiveAuthorization(
	env: Env,
	account: Account,
	userCodeInput: unknown,
	nowMs: number,
): Promise<AuthorizationRow> {
	await assertCanEnterCode(env, account.accountId, nowMs);
	const userCode = normalizeUserCode(userCodeInput);
	const row = userCode
		? await env.DB.prepare(
				`SELECT authorization_id, user_code, device_name, status, approved_account_id, created_at, expires_at,
                interval_sec, last_polled_at
         FROM device_authorizations
         WHERE user_code = ? AND status = 'pending' AND expires_at > ?`,
			)
				.bind(userCode, iso(nowMs))
				.first<AuthorizationRow>()
		: null;
	if (!row) {
		await countWrongCode(env, account.accountId, nowMs);
		throw new DeviceError(
			'not_found',
			'That code doesn’t match a headset waiting to be linked. Check it, or get a new code on the headset.',
		);
	}
	return row;
}

export async function previewAuthorization(
	env: Env,
	account: Account,
	userCode: unknown,
	nowMs = Date.now(),
): Promise<AuthorizationPreview> {
	const row = await findLiveAuthorization(env, account, userCode, nowMs);
	return {
		userCode: formatUserCode(row.user_code),
		deviceName: row.device_name,
		createdAt: row.created_at,
		expiresAt: row.expires_at,
	};
}

/**
 * Approves or denies a waiting request. Conditional on it still being
 * pending and unexpired, so two answers can't both win.
 */
export async function answerAuthorization(
	env: Env,
	account: Account,
	userCode: unknown,
	answer: 'approve' | 'deny',
	nowMs = Date.now(),
): Promise<void> {
	const row = await findLiveAuthorization(env, account, userCode, nowMs);
	const now = iso(nowMs);
	const result =
		answer === 'approve'
			? await env.DB.prepare(
					`UPDATE device_authorizations SET status = 'approved', approved_account_id = ?, approved_at = ?
           WHERE authorization_id = ? AND status = 'pending' AND expires_at > ?
             AND EXISTS (SELECT 1 FROM accounts WHERE account_id = ? AND deleted_at IS NULL)`,
				)
					.bind(account.accountId, now, row.authorization_id, now, account.accountId)
					.run()
			: await env.DB.prepare(
					`UPDATE device_authorizations SET status = 'denied'
           WHERE authorization_id = ? AND status = 'pending' AND expires_at > ?`,
				)
					.bind(row.authorization_id, now)
					.run();
	if ((result.meta?.changes ?? 0) !== 1) {
		throw new DeviceError('no_longer_pending', 'This code has already been answered or has expired.');
	}
}

/* --- The headset's credential ------------------------------------------- */

export interface DeviceContext {
	deviceId: string;
	ownerAccountId: string;
	ownerRole: Account['role'];
	name: string;
}

type DeviceRow = {
	device_id: string;
	owner_account_id: string;
	role: Account['role'];
	name: string;
	credential_hash: string;
	pending_credential_hash: string | null;
	last_seen_at: string;
	revoked_at: string | null;
};

function idleExpired(lastSeenAt: string, nowMs: number): boolean {
	return nowMs - Date.parse(lastSeenAt) > DEVICE_IDLE_EXPIRY_DAYS * 24 * 60 * 60 * 1000;
}

/**
 * Records a successful, authorized use. Runs only after the idle-expiry
 * check, so a request can never revive an expired headset.
 */
async function touchDevice(env: Env, deviceId: string, lastSeenAt: string, nowMs: number): Promise<void> {
	if (nowMs - Date.parse(lastSeenAt) < LAST_SEEN_RESOLUTION_MS) return;
	await env.DB.prepare(`UPDATE devices SET last_seen_at = ? WHERE device_id = ? AND revoked_at IS NULL`)
		.bind(iso(nowMs), deviceId)
		.run();
}

/**
 * Authenticates a headset by its credential. A rotated credential that
 * hasn't been used yet is accepted and, on first use, replaces the old one.
 */
export async function authenticateDeviceCredential(
	env: Env,
	credential: string,
	nowMs = Date.now(),
): Promise<DeviceContext> {
	if (!credential.startsWith(CREDENTIAL_PREFIX)) {
		throw new DeviceError('device_revoked', 'This headset isn’t linked. Link it again.');
	}
	const hash = await sha256Hex(credential);
	const row = await env.DB.prepare(
		`SELECT d.device_id, d.owner_account_id, a.role, d.name, d.credential_hash, d.pending_credential_hash,
            d.last_seen_at, d.revoked_at
     FROM devices d JOIN accounts a ON a.account_id = d.owner_account_id AND a.deleted_at IS NULL
     WHERE d.credential_hash = ? OR d.pending_credential_hash = ?`,
	)
		.bind(hash, hash)
		.first<DeviceRow>();
	if (!row || row.revoked_at !== null || idleExpired(row.last_seen_at, nowMs)) {
		throw new DeviceError('device_revoked', 'This headset isn’t linked any more. Link it again.');
	}
	if (row.pending_credential_hash === hash) {
		// First use of the rotated credential: it becomes the only one.
		await env.DB.prepare(
			`UPDATE devices SET credential_hash = pending_credential_hash, credential_issued_at = ?,
              pending_credential_hash = NULL, pending_rotation_id = NULL
       WHERE device_id = ? AND pending_credential_hash = ?`,
		)
			.bind(iso(nowMs), row.device_id, hash)
			.run();
	}
	await touchDevice(env, row.device_id, row.last_seen_at, nowMs);
	return {
		deviceId: row.device_id,
		ownerAccountId: row.owner_account_id,
		ownerRole: row.role,
		name: row.name,
	};
}

/**
 * Issues a new credential. The old one keeps working until the new one is
 * first used, so a lost response doesn't lock the headset out; repeating the
 * same rotation ID replaces the pending credential with a fresh one.
 */
export async function rotateCredential(
	env: Env,
	device: DeviceContext,
	rotationId: unknown,
): Promise<string> {
	if (typeof rotationId !== 'string' || !/^[A-Za-z0-9-]{8,64}$/.test(rotationId)) {
		throw new DeviceError('invalid_grant', 'rotationId must be 8-64 letters, digits or hyphens.');
	}
	const credential = CREDENTIAL_PREFIX + randomSecret();
	const result = await env.DB.prepare(
		`UPDATE devices SET pending_credential_hash = ?, pending_rotation_id = ?
     WHERE device_id = ? AND revoked_at IS NULL`,
	)
		.bind(await sha256Hex(credential), rotationId, device.deviceId)
		.run();
	if ((result.meta?.changes ?? 0) !== 1) {
		throw new DeviceError('device_revoked', 'This headset isn’t linked any more. Link it again.');
	}
	return credential;
}

export async function revokeDevice(
	env: Env,
	deviceId: string,
	ownerAccountId: string,
	nowMs = Date.now(),
): Promise<boolean> {
	const result = await env.DB.prepare(
		`UPDATE devices SET revoked_at = ? WHERE device_id = ? AND owner_account_id = ? AND revoked_at IS NULL`,
	)
		.bind(iso(nowMs), deviceId, ownerAccountId)
		.run();
	return (result.meta?.changes ?? 0) === 1;
}

/* --- Which Players a headset may act as ---------------------------------- */

export interface DevicePlayer {
	playerId: string;
	displayName: string | null;
	avatar: Avatar;
}

type DevicePlayerRow = { player_id: string; display_name: string | null } & AvatarColumns;

export async function devicePlayers(env: Env, device: DeviceContext): Promise<DevicePlayer[]> {
	const rows =
		device.ownerRole === 'player'
			? await env.DB.prepare(
					`SELECT p.player_id, p.display_name, a.avatar_preset, a.avatar_photo_id
           FROM players p JOIN accounts a ON a.account_id = p.player_id
           WHERE p.player_id = ?`,
				)
					.bind(device.ownerAccountId)
					.all<DevicePlayerRow>()
			: await env.DB.prepare(
					`SELECT p.player_id, p.display_name, a.avatar_preset, a.avatar_photo_id
           FROM caretaker_player_bindings b
           JOIN players p ON p.player_id = b.player_id
           JOIN accounts a ON a.account_id = p.player_id AND a.deleted_at IS NULL
           WHERE b.caretaker_id = ?
           ORDER BY p.display_name`,
				)
					.bind(device.ownerAccountId)
					.all<DevicePlayerRow>();
	return (rows.results ?? []).map((r) => ({
		playerId: r.player_id,
		displayName: r.display_name,
		avatar: avatarOf(r),
	}));
}

async function mayActAs(
	env: Env,
	device: Pick<DeviceContext, 'ownerAccountId' | 'ownerRole'>,
	playerId: string,
) {
	if (device.ownerRole === 'player') return device.ownerAccountId === playerId;
	// A Player being deleted is gone for every headset at once, even before
	// their links are removed.
	const link = await env.DB.prepare(
		`SELECT 1 FROM caretaker_player_bindings b
     JOIN accounts a ON a.account_id = b.player_id AND a.deleted_at IS NULL
     WHERE b.caretaker_id = ? AND b.player_id = ?`,
	)
		.bind(device.ownerAccountId, playerId)
		.first();
	return link !== null;
}

/* --- Access tokens (one Player, one hour) -------------------------------- */

async function hmacKey(secret: string): Promise<CryptoKey> {
	return crypto.subtle.importKey(
		'raw',
		new TextEncoder().encode(secret),
		{ name: 'HMAC', hash: 'SHA-256' },
		false,
		['sign', 'verify'],
	);
}

function requireSecret(env: Env): string {
	if (!env.DEVICE_TOKEN_SECRET) throw new Error('DEVICE_TOKEN_SECRET is not configured.');
	return env.DEVICE_TOKEN_SECRET;
}

export async function issueAccessToken(
	env: Env,
	device: DeviceContext,
	playerId: unknown,
	nowMs = Date.now(),
): Promise<{ accessToken: string; playerId: string; expiresIn: number }> {
	if (typeof playerId !== 'string' || !playerId || !(await mayActAs(env, device, playerId))) {
		throw new DeviceError('device_not_allowed', 'This headset can’t play as that Player.');
	}
	const payload = b64url(
		new TextEncoder().encode(
			JSON.stringify({
				v: ACCESS_TOKEN_VERSION,
				typ: ACCESS_TOKEN_TYPE,
				dev: device.deviceId,
				pid: playerId,
				exp: Math.floor(nowMs / 1000) + ACCESS_TOKEN_TTL_SEC,
			}),
		),
	);
	const sig = new Uint8Array(
		await crypto.subtle.sign('HMAC', await hmacKey(requireSecret(env)), new TextEncoder().encode(payload)),
	);
	return {
		accessToken: `${ACCESS_TOKEN_PREFIX}${payload}.${b64url(sig)}`,
		playerId,
		expiresIn: ACCESS_TOKEN_TTL_SEC,
	};
}

/**
 * Authenticates a gameplay request made with an access token: signature,
 * version, type and expiry, then the headset (linked, not revoked, not idle
 * past expiry) and whether it may still act as the token's Player. A
 * malformed token is refused; it never falls back to Firebase.
 */
export async function authenticateAccessToken(
	env: Env,
	token: string,
	nowMs = Date.now(),
): Promise<{ playerId: string; deviceId: string }> {
	// A bad or expired access token means "get a new one with the device
	// credential", never "forget the credential": that is device_revoked only.
	const invalid = () => new DeviceError('invalid_token', 'This access token isn’t valid. Get a new one.');
	const body = token.slice(ACCESS_TOKEN_PREFIX.length);
	const parts = body.split('.');
	if (!token.startsWith(ACCESS_TOKEN_PREFIX) || parts.length !== 2 || !parts[0] || !parts[1]) throw invalid();
	const [payloadB64, sigB64] = parts;
	let signature: Uint8Array;
	try {
		signature = fromB64url(sigB64);
	} catch {
		throw invalid();
	}
	const valid = await crypto.subtle.verify(
		'HMAC',
		await hmacKey(requireSecret(env)),
		signature,
		new TextEncoder().encode(payloadB64),
	);
	if (!valid) throw invalid();

	let claims: { v?: unknown; typ?: unknown; dev?: unknown; pid?: unknown; exp?: unknown };
	try {
		claims = JSON.parse(new TextDecoder().decode(fromB64url(payloadB64)));
	} catch {
		throw invalid();
	}
	if (
		claims.v !== ACCESS_TOKEN_VERSION ||
		claims.typ !== ACCESS_TOKEN_TYPE ||
		typeof claims.dev !== 'string' ||
		typeof claims.pid !== 'string' ||
		typeof claims.exp !== 'number'
	) {
		throw invalid();
	}
	if (claims.exp <= Math.floor(nowMs / 1000)) {
		throw new DeviceError('token_expired', 'This access token has expired. Get a new one.');
	}

	const row = await env.DB.prepare(
		`SELECT d.device_id, d.owner_account_id, a.role, d.last_seen_at, d.revoked_at
     FROM devices d JOIN accounts a ON a.account_id = d.owner_account_id AND a.deleted_at IS NULL
     WHERE d.device_id = ?`,
	)
		.bind(claims.dev)
		.first<{
			device_id: string;
			owner_account_id: string;
			role: Account['role'];
			last_seen_at: string;
			revoked_at: string | null;
		}>();
	if (!row || row.revoked_at !== null || idleExpired(row.last_seen_at, nowMs)) {
		throw new DeviceError('device_revoked', 'This headset isn’t linked any more. Link it again.');
	}
	if (!(await mayActAs(env, { ownerAccountId: row.owner_account_id, ownerRole: row.role }, claims.pid))) {
		throw new DeviceError('device_not_allowed', 'This headset can’t play as that Player any more.', {
			reason: 'player_unlinked',
		});
	}
	await touchDevice(env, row.device_id, row.last_seen_at, nowMs);
	return { playerId: claims.pid, deviceId: row.device_id };
}

/* --- Remote tickets (the Caretaker app on the same Wi-Fi) ---------------- */

export const REMOTE_TICKET_PREFIX = 'aad_rt_';
export const REMOTE_TICKET_TTL_SEC = 5 * 60;
const REMOTE_TICKET_VERSION = 1;
const REMOTE_TICKET_TYPE = 'caretaker_remote';

/**
 * A short-lived ticket the Caretaker app shows a headset on the local network
 * before it may send commands. It names only the Caretaker: the headset asks
 * {@link verifyRemoteTicket} whether that Caretaker is linked to the Player it
 * is playing as. Signed like access tokens but with its own prefix and type,
 * so neither can pass as the other.
 */
export async function issueRemoteTicket(
	env: Env,
	caretakerId: string,
	nowMs = Date.now(),
): Promise<{ ticket: string; expiresIn: number }> {
	const payload = b64url(
		new TextEncoder().encode(
			JSON.stringify({
				v: REMOTE_TICKET_VERSION,
				typ: REMOTE_TICKET_TYPE,
				cid: caretakerId,
				jti: randomSecret(12),
				exp: Math.floor(nowMs / 1000) + REMOTE_TICKET_TTL_SEC,
			}),
		),
	);
	const sig = new Uint8Array(
		await crypto.subtle.sign('HMAC', await hmacKey(requireSecret(env)), new TextEncoder().encode(payload)),
	);
	return { ticket: `${REMOTE_TICKET_PREFIX}${payload}.${b64url(sig)}`, expiresIn: REMOTE_TICKET_TTL_SEC };
}

/**
 * Checks a remote ticket for the Player a headset is playing as: signature,
 * version, type and expiry, then that the ticket's Caretaker is linked to that
 * Player now. Any failure is the same invalid_ticket, so a headset learns
 * nothing about other accounts.
 */
export async function verifyRemoteTicket(
	env: Env,
	ticket: unknown,
	playerId: string,
	nowMs = Date.now(),
): Promise<{ caretakerId: string }> {
	const invalid = () => new DeviceError('invalid_ticket', 'This remote ticket isn’t valid for this Player.');
	if (typeof ticket !== 'string' || !ticket.startsWith(REMOTE_TICKET_PREFIX)) throw invalid();
	const parts = ticket.slice(REMOTE_TICKET_PREFIX.length).split('.');
	if (parts.length !== 2 || !parts[0] || !parts[1]) throw invalid();
	const [payloadB64, sigB64] = parts;
	let signature: Uint8Array;
	try {
		signature = fromB64url(sigB64);
	} catch {
		throw invalid();
	}
	const valid = await crypto.subtle.verify(
		'HMAC',
		await hmacKey(requireSecret(env)),
		signature,
		new TextEncoder().encode(payloadB64),
	);
	if (!valid) throw invalid();
	let claims: { v?: unknown; typ?: unknown; cid?: unknown; exp?: unknown };
	try {
		claims = JSON.parse(new TextDecoder().decode(fromB64url(payloadB64)));
	} catch {
		throw invalid();
	}
	if (
		claims.v !== REMOTE_TICKET_VERSION ||
		claims.typ !== REMOTE_TICKET_TYPE ||
		typeof claims.cid !== 'string' ||
		typeof claims.exp !== 'number' ||
		claims.exp <= Math.floor(nowMs / 1000)
	) {
		throw invalid();
	}
	if (!(await mayActAs(env, { ownerAccountId: claims.cid, ownerRole: 'caretaker' }, playerId))) throw invalid();
	return { caretakerId: claims.cid };
}

/* --- An owner's Headsets list -------------------------------------------- */

export interface OwnedDevice {
	deviceId: string;
	name: string;
	createdAt: string;
	lastSeenAt: string;
}

export async function listOwnedDevices(
	env: Env,
	ownerAccountId: string,
	nowMs = Date.now(),
): Promise<OwnedDevice[]> {
	const rows = await env.DB.prepare(
		`SELECT device_id, name, created_at, last_seen_at FROM devices
     WHERE owner_account_id = ? AND revoked_at IS NULL
     ORDER BY last_seen_at DESC`,
	)
		.bind(ownerAccountId)
		.all<{ device_id: string; name: string; created_at: string; last_seen_at: string }>();
	return (rows.results ?? [])
		.filter((r) => !idleExpired(r.last_seen_at, nowMs))
		.map((r) => ({
			deviceId: r.device_id,
			name: r.name,
			createdAt: r.created_at,
			lastSeenAt: r.last_seen_at,
		}));
}
