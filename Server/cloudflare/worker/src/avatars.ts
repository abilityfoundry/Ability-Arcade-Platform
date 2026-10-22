import type * as jose from 'jose';
import type { Env } from './constants';
import {
	authenticateCaretakerRequest,
	authenticateRequest,
	AuthError,
	bearerFrom,
	isDeviceToken,
	parseCookie,
	verifyFirebaseIdToken,
} from './auth';
import { AccountError, isAccountActive, resolveAccount, type Role } from './accounts';
import { deleteKeys, listObjects } from './r2';
import { CARETAKER_COOKIE_NAME, COOKIE_NAME } from './constants';
import {
	ACCESS_TOKEN_PREFIX,
	authenticateAccessToken,
	authenticateDeviceCredential,
	rateLimit,
} from './devices';
import { AVATAR_MAX_BYTES, AvatarImageError, checkAvatarImage, mediaType } from './avatarImage';
import { json } from './http';
import { ValidationError } from './validate';

/**
 * Avatars: a built-in picture (1-5), an uploaded photo, or none.
 *
 * Each app shrinks a photo to a small square before uploading it; the API
 * checks it and removes its metadata (avatarImage.ts), stores it in the
 * private AVATARS bucket, and serves it only to people allowed to see it.
 */

export const AVATAR_PRESET_COUNT = 5;

export type Avatar = { kind: 'preset'; preset: number } | { kind: 'photo'; url: string } | null;

export interface AvatarColumns {
	avatar_preset: number | null;
	avatar_photo_id: string | null;
}

/** The avatar as API responses show it. A photo's URL is relative to the API's origin. */
export function avatarOf(row: Partial<AvatarColumns> | null | undefined): Avatar {
	if (row?.avatar_photo_id) return { kind: 'photo', url: avatarPhotoPath(row.avatar_photo_id) };
	if (row?.avatar_preset) return { kind: 'preset', preset: row.avatar_preset };
	return null;
}

export function avatarPhotoPath(photoId: string): string {
	return `/v1/avatars/${photoId}`;
}

/**
 * Photos are stored under their account, so everything an account ever
 * uploaded (including a photo a failed replacement left behind) can be
 * found by listing its prefix.
 */
export function avatarPrefix(accountId: string): string {
	return `avatars/${accountId}/`;
}

export function avatarObjectKey(accountId: string, photoId: string): string {
	return `${avatarPrefix(accountId)}${photoId}`;
}

export async function getAvatar(env: Env, accountId: string): Promise<Avatar> {
	const row = await env.DB.prepare(`SELECT avatar_preset, avatar_photo_id FROM accounts WHERE account_id = ?`)
		.bind(accountId)
		.first<AvatarColumns>();
	return avatarOf(row);
}

type AvatarChoice = { preset: number | null; photoId: string | null };

/**
 * Sets the account's avatar and returns the photo it replaced, if any.
 * Compare-and-swap on the current photo, so two changes at once can't both
 * think they replaced the same photo. Nothing changes on an account being
 * deleted.
 */
async function swapAvatar(env: Env, accountId: string, next: AvatarChoice): Promise<string | null> {
	for (let attempt = 0; attempt < 5; attempt++) {
		const current = await env.DB.prepare(
			`SELECT avatar_photo_id, deleted_at FROM accounts WHERE account_id = ?`,
		)
			.bind(accountId)
			.first<{ avatar_photo_id: string | null; deleted_at: string | null }>();
		if (!current) throw new AuthError('unauthorized', 'This account no longer exists.');
		if (current.deleted_at) throw new AccountError('account_deleted', 'This account has been deleted.');
		const result = await env.DB.prepare(
			`UPDATE accounts SET avatar_preset = ?, avatar_photo_id = ?
       WHERE account_id = ? AND avatar_photo_id IS ? AND deleted_at IS NULL`,
		)
			.bind(next.preset, next.photoId, accountId, current.avatar_photo_id)
			.run();
		if ((result.meta?.changes ?? 0) === 1) return current.avatar_photo_id;
	}
	throw new Error('The avatar kept changing while it was being saved.');
}

/** How old a stray photo must be before a normal change sweeps it. */
const SWEEP_MIN_AGE_MS = 5 * 60 * 1000;

/**
 * Tidies the account's photos after a change: deletes the one just
 * replaced, and any other photo but the current one that is more than a
 * few minutes old (left by a replacement that failed earlier). Younger ones
 * are spared, as they may belong to an upload still in progress; the next
 * change, or deleting the account, removes them. A failure here only
 * leaves an unreachable object for the next sweep.
 */
async function tidyPhotos(env: Env, accountId: string, keep: string | null, replaced: string | null) {
	try {
		if (replaced && replaced !== keep) await env.AVATARS.delete(avatarObjectKey(accountId, replaced));
		const keepKey = keep ? avatarObjectKey(accountId, keep) : '';
		const cutoff = Date.now() - SWEEP_MIN_AGE_MS;
		const stale = (await listObjects(env.AVATARS, avatarPrefix(accountId)))
			.filter((o) => o.key !== keepKey && o.uploaded.getTime() < cutoff)
			.map((o) => o.key);
		await deleteKeys(env.AVATARS, stale);
	} catch {
		// Swept again next time.
	}
}

export async function setAvatarPreset(env: Env, accountId: string, preset: number | null): Promise<Avatar> {
	const old = await swapAvatar(env, accountId, { preset, photoId: null });
	await tidyPhotos(env, accountId, null, old);
	return avatarOf({ avatar_preset: preset, avatar_photo_id: null });
}

/**
 * Stores a checked photo, then points the account at it, then tidies the
 * old ones. If the account is being deleted by the time the photo is
 * stored, or pointing at it fails, the new photo is removed again, so an
 * upload still in progress when an account is deleted can't leave a photo
 * behind (and the deletion sweeps the prefix once more later).
 */
export async function setAvatarPhoto(
	env: Env,
	accountId: string,
	bytes: Uint8Array,
	contentType: string,
): Promise<Avatar> {
	const image = checkAvatarImage(bytes, contentType);
	const photoId = crypto.randomUUID();
	const key = avatarObjectKey(accountId, photoId);
	await env.AVATARS.put(key, image.bytes, {
		httpMetadata: { contentType: image.contentType },
		customMetadata: { accountId },
	});
	let old: string | null;
	try {
		if (!(await isAccountActive(env, accountId))) {
			throw new AccountError('account_deleted', 'This account has been deleted.');
		}
		old = await swapAvatar(env, accountId, { preset: null, photoId });
	} catch (err) {
		await env.AVATARS.delete(key).catch(() => undefined);
		throw err;
	}
	await tidyPhotos(env, accountId, photoId, old);
	return avatarOf({ avatar_preset: null, avatar_photo_id: photoId });
}

/* --- Who may see a photo ------------------------------------------------- */

interface Viewer {
	accountId: string;
	role: Role;
}

/**
 * Everyone the request speaks for. A browser can carry both a Player and a
 * Caretaker session cookie; either may grant access. A headset's credential
 * speaks for the account that linked it, an access token for its Player.
 */
async function viewersOf(request: Request, env: Env, getKey?: jose.JWTVerifyGetKey): Promise<Viewer[]> {
	const bearer = bearerFrom(request);
	if (bearer && isDeviceToken(bearer)) {
		if (bearer.startsWith(ACCESS_TOKEN_PREFIX)) {
			const { playerId } = await authenticateAccessToken(env, bearer);
			return [{ accountId: playerId, role: 'player' }];
		}
		const device = await authenticateDeviceCredential(env, bearer);
		return [{ accountId: device.ownerAccountId, role: device.ownerRole }];
	}
	if (bearer) {
		const { sub, email } = await verifyFirebaseIdToken(bearer, env.FIREBASE_PROJECT_ID, getKey);
		const account = await resolveAccount(env, sub, email);
		return [{ accountId: account.accountId, role: account.role }];
	}

	const viewers: Viewer[] = [];
	if (parseCookie(request.headers.get('Cookie'), COOKIE_NAME)) {
		try {
			const auth = await authenticateRequest(request, env, getKey);
			viewers.push({ accountId: auth.playerId, role: 'player' });
		} catch {
			// An expired Player cookie; the Caretaker one may still be good.
		}
	}
	if (parseCookie(request.headers.get('Cookie'), CARETAKER_COOKIE_NAME)) {
		try {
			const auth = await authenticateCaretakerRequest(request, env, getKey);
			viewers.push({ accountId: auth.caretakerId, role: 'caretaker' });
		} catch {
			// As above.
		}
	}
	if (viewers.length === 0) {
		throw new AuthError('unauthorized', 'Missing Authorization bearer token or session cookie.');
	}
	return viewers;
}

/**
 * The owner themselves; a linked Caretaker and Player see each other's; and
 * a Player sees the photo of a Caretaker who has asked to link with them, so
 * they can recognise who is asking. A Caretaker never sees a Player's photo
 * before the Player approves.
 */
async function maySee(env: Env, viewer: Viewer, ownerId: string, ownerRole: Role): Promise<boolean> {
	if (viewer.accountId === ownerId) return true;
	if (viewer.role === ownerRole) return false;
	const caretakerId = viewer.role === 'caretaker' ? viewer.accountId : ownerId;
	const playerId = viewer.role === 'player' ? viewer.accountId : ownerId;
	const linked = await env.DB.prepare(
		`SELECT 1 FROM caretaker_player_bindings WHERE caretaker_id = ? AND player_id = ?`,
	)
		.bind(caretakerId, playerId)
		.first();
	if (linked) return true;
	if (viewer.role !== 'player') return false;
	const asking = await env.DB.prepare(
		`SELECT 1 FROM caretaker_player_requests WHERE caretaker_id = ? AND player_id = ? AND status = 'pending'`,
	)
		.bind(caretakerId, playerId)
		.first();
	return asking !== null;
}

/* --- Handlers ------------------------------------------------------------ */

const PHOTO_ID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/;

/**
 * GET /v1/avatars/{photoId}: the photo, to someone allowed to see it. Not
 * found, and not allowed, give the same 404. Cached privately for a long
 * time: a photo's ID never points at a different photo.
 */
export async function handleGetAvatarPhoto(
	request: Request,
	env: Env,
	photoId: string,
	getKey?: jose.JWTVerifyGetKey,
): Promise<Response> {
	const viewers = await viewersOf(request, env, getKey);
	const notFound = () =>
		json({ error: 'not_found', message: 'No such picture.' }, 404, { 'Cache-Control': 'no-store' });
	if (!PHOTO_ID.test(photoId)) return notFound();

	const owner = await env.DB.prepare(
		`SELECT account_id, role FROM accounts WHERE avatar_photo_id = ? AND deleted_at IS NULL`,
	)
		.bind(photoId)
		.first<{ account_id: string; role: Role }>();
	if (!owner) return notFound();
	let allowed = false;
	for (const viewer of viewers) {
		if (await maySee(env, viewer, owner.account_id, owner.role)) {
			allowed = true;
			break;
		}
	}
	if (!allowed) return notFound();

	const object = await env.AVATARS.get(avatarObjectKey(owner.account_id, photoId));
	if (!object) return notFound();
	return new Response(object.body, {
		status: 200,
		headers: {
			'Content-Type': object.httpMetadata?.contentType ?? 'application/octet-stream',
			'Cache-Control': 'private, max-age=86400',
			'X-Content-Type-Options': 'nosniff',
			'Content-Security-Policy': "default-src 'none'; sandbox",
			'Content-Disposition': 'inline',
		},
	});
}

/** Reads the request body, refusing it as soon as it passes the limit. */
async function readCapped(request: Request, max: number): Promise<Uint8Array> {
	const tooLarge = () =>
		new AvatarImageError(
			413,
			'image_too_large',
			`The image is larger than ${max / 1024} KB. Shrink it to 256×256 before uploading.`,
		);
	const declared = Number(request.headers.get('Content-Length') ?? '');
	if (Number.isFinite(declared) && declared > max) throw tooLarge();
	if (!request.body) return new Uint8Array();
	const reader = request.body.getReader();
	const parts: Uint8Array[] = [];
	let total = 0;
	for (;;) {
		const { done, value } = await reader.read();
		if (done) break;
		total += value.length;
		if (total > max) {
			await reader.cancel();
			throw tooLarge();
		}
		parts.push(value);
	}
	const out = new Uint8Array(total);
	let at = 0;
	for (const part of parts) {
		out.set(part, at);
		at += part.length;
	}
	return out;
}

/**
 * PUT body: JSON {"preset": 1-5} chooses a built-in picture; an image body
 * (Content-Type image/webp, image/jpeg or image/png) uploads a photo.
 */
async function putAvatar(request: Request, env: Env, accountId: string): Promise<Response> {
	await rateLimit(env.AVATAR_WRITE_LIMITER, `avatar:${accountId}`);
	const type = mediaType(request.headers.get('Content-Type'));
	if (type === 'application/json') {
		let body: unknown;
		try {
			body = JSON.parse((await request.text()) || '{}');
		} catch {
			throw new ValidationError('Request body must be JSON.');
		}
		const record = typeof body === 'object' && body !== null && !Array.isArray(body) ? body : {};
		const extra = Object.keys(record).filter((key) => key !== 'preset');
		if (extra.length > 0) throw new ValidationError(`Unexpected field: ${extra.join(', ')}.`);
		const preset = (record as { preset?: unknown }).preset;
		if (
			typeof preset !== 'number' ||
			!Number.isInteger(preset) ||
			preset < 1 ||
			preset > AVATAR_PRESET_COUNT
		) {
			throw new ValidationError(`preset must be a whole number from 1 to ${AVATAR_PRESET_COUNT}.`);
		}
		return json({ avatar: await setAvatarPreset(env, accountId, preset) });
	}
	if (type.startsWith('image/')) {
		const bytes = await readCapped(request, AVATAR_MAX_BYTES);
		return json({ avatar: await setAvatarPhoto(env, accountId, bytes, type) });
	}
	throw new AvatarImageError(
		415,
		'unsupported_image_type',
		'Send JSON {"preset": 1-5}, or a WebP, JPEG or PNG image.',
	);
}

async function deleteAvatar(env: Env, accountId: string): Promise<Response> {
	await rateLimit(env.AVATAR_WRITE_LIMITER, `avatar:${accountId}`);
	return json({ avatar: await setAvatarPreset(env, accountId, null) });
}

/** PUT /v1/me/avatar: a Player sets their own avatar. Not from a headset. */
export async function handlePutMyAvatar(request: Request, env: Env, getKey?: jose.JWTVerifyGetKey) {
	const auth = await authenticateRequest(request, env, getKey);
	return putAvatar(request, env, auth.playerId);
}

/** DELETE /v1/me/avatar: back to no avatar. */
export async function handleDeleteMyAvatar(request: Request, env: Env, getKey?: jose.JWTVerifyGetKey) {
	const auth = await authenticateRequest(request, env, getKey);
	return deleteAvatar(env, auth.playerId);
}

/** PUT /v1/caretaker/avatar: a Caretaker sets their own avatar. */
export async function handlePutCaretakerAvatar(request: Request, env: Env, getKey?: jose.JWTVerifyGetKey) {
	const auth = await authenticateCaretakerRequest(request, env, getKey);
	return putAvatar(request, env, auth.caretakerId);
}

export async function handleDeleteCaretakerAvatar(request: Request, env: Env, getKey?: jose.JWTVerifyGetKey) {
	const auth = await authenticateCaretakerRequest(request, env, getKey);
	return deleteAvatar(env, auth.caretakerId);
}

/** A linked Player, or the same "not linked" error for anyone else. */
async function requireLinkedPlayer(env: Env, caretakerId: string, playerId: string): Promise<void> {
	const linked = await env.DB.prepare(
		`SELECT 1 FROM caretaker_player_bindings WHERE caretaker_id = ? AND player_id = ?`,
	)
		.bind(caretakerId, playerId)
		.first();
	if (!linked) throw new ValidationError('No such linked Player.');
}

/**
 * PUT /v1/caretaker/players/{playerId}/avatar: a linked Caretaker sets a
 * Player's avatar for them, for Players who find it hard to do themselves.
 */
export async function handlePutPlayerAvatarForCaretaker(
	request: Request,
	env: Env,
	playerId: string,
	getKey?: jose.JWTVerifyGetKey,
) {
	const auth = await authenticateCaretakerRequest(request, env, getKey);
	await requireLinkedPlayer(env, auth.caretakerId, playerId);
	return putAvatar(request, env, playerId);
}

export async function handleDeletePlayerAvatarForCaretaker(
	request: Request,
	env: Env,
	playerId: string,
	getKey?: jose.JWTVerifyGetKey,
) {
	const auth = await authenticateCaretakerRequest(request, env, getKey);
	await requireLinkedPlayer(env, auth.caretakerId, playerId);
	return deleteAvatar(env, playerId);
}
