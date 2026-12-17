import { SAVE_MAX_BYTES, type Env } from './constants';
import { ValidationError, validatePlayerSave, type ValidatedPlayerSave } from './validate';
import { AccountError, isAccountActive } from './accounts';
import { mergeSaves, type SaveBase } from './saveMerge';

export interface StoredSave {
	save: ValidatedPlayerSave;
	json: string;
	etag: string;
	updatedAt: string;
}

/** Everything stored for a Player is under this prefix. */
export function savePrefix(playerId: string): string {
	return `players/${playerId}/`;
}

export function saveObjectKey(playerId: string): string {
	return `players/${playerId}/save.json`;
}

export async function getSave(env: Env, playerId: string): Promise<StoredSave | null> {
	const object = await env.SAVES.get(saveObjectKey(playerId));
	if (!object) return null;
	const text = await object.text();
	const save = validatePlayerSave(JSON.parse(text));
	return {
		save,
		json: text,
		etag: object.etag,
		updatedAt: save.updatedAt,
	};
}

export interface SaveWriteResult {
	status: 'created' | 'updated' | 'merged' | 'conflict';
	save?: Record<string, unknown>;
	etag?: string;
	serverSave?: Record<string, unknown>;
	serverUpdatedAt?: string;
}

/**
 * Stores a device's save.
 * - With `base` (games that merge): a save built on the current server copy
 *   replaces it; one built on an older copy, or made offline before the
 *   device had one, is merged with it (mergeSaves) and the merge is stored.
 *   Never a conflict.
 * - Without `base` (older games): the newer updatedAt wins, and an older
 *   save is refused as a conflict.
 */
export async function putSave(
	env: Env,
	playerId: string,
	incoming: ValidatedPlayerSave,
	base?: SaveBase,
): Promise<SaveWriteResult> {
	incoming.canonical.playerId = playerId;
	incoming.playerId = playerId;
	let storedJson = JSON.stringify(incoming.canonical);
	if (new TextEncoder().encode(storedJson).length > SAVE_MAX_BYTES) {
		throw new ValidationError(`PlayerSave exceeds ${SAVE_MAX_BYTES} bytes.`);
	}

	const existing = await getSave(env, playerId);
	let merged = false;
	if (existing && base && base.updatedAt !== existing.save.updatedAt) {
		const canonical = mergeSaves(existing.save.canonical, incoming.canonical, base, new Date().toISOString());
		incoming = validatePlayerSave(canonical);
		storedJson = JSON.stringify(incoming.canonical);
		if (new TextEncoder().encode(storedJson).length > SAVE_MAX_BYTES) {
			throw new ValidationError(`PlayerSave exceeds ${SAVE_MAX_BYTES} bytes.`);
		}
		merged = true;
	} else if (existing && !base) {
		const incomingMs = Date.parse(incoming.updatedAt);
		const serverMs = Date.parse(existing.save.updatedAt);
		if (Number.isNaN(incomingMs) || incomingMs < serverMs) {
			return {
				status: 'conflict',
				serverSave: existing.save.canonical,
				serverUpdatedAt: existing.save.updatedAt,
				etag: existing.etag,
			};
		}
		if (incomingMs === serverMs) {
			const same = JSON.stringify(existing.save.canonical) === storedJson;
			if (!same) {
				return {
					status: 'conflict',
					serverSave: existing.save.canonical,
					serverUpdatedAt: existing.save.updatedAt,
					etag: existing.etag,
				};
			}
			return {
				status: 'updated',
				save: incoming.canonical,
				etag: existing.etag,
			};
		}
	}

	await env.SAVES.put(saveObjectKey(playerId), storedJson, {
		httpMetadata: { contentType: 'application/json' },
	});
	// A save still in progress when the account is deleted must not leave a
	// copy behind: check again now it's stored, and remove it if so.
	if (!(await isAccountActive(env, playerId))) {
		await env.SAVES.delete(saveObjectKey(playerId)).catch(() => undefined);
		throw new AccountError('account_deleted', 'This account has been deleted.');
	}
	const written = await env.SAVES.get(saveObjectKey(playerId));
	return {
		status: merged ? 'merged' : existing ? 'updated' : 'created',
		save: incoming.canonical,
		etag: written?.etag,
	};
}

/** Every object under `prefix`, following the listing's pages. */
export async function listObjects(
	bucket: R2Bucket,
	prefix: string,
): Promise<{ key: string; uploaded: Date }[]> {
	const found: { key: string; uploaded: Date }[] = [];
	let cursor: string | undefined;
	for (;;) {
		const page = await bucket.list({ prefix, cursor });
		for (const o of page.objects) found.push({ key: o.key, uploaded: o.uploaded });
		if (!page.truncated) return found;
		cursor = page.cursor;
	}
}

/** Deletes these keys, at most 1000 per request (R2's limit). */
export async function deleteKeys(bucket: R2Bucket, keys: string[]): Promise<void> {
	for (let i = 0; i < keys.length; i += 1000) await bucket.delete(keys.slice(i, i + 1000));
}

/** Deletes everything under `prefix`. Safe to repeat. */
export async function deletePrefix(bucket: R2Bucket, prefix: string): Promise<void> {
	await deleteKeys(
		bucket,
		(await listObjects(bucket, prefix)).map((o) => o.key),
	);
}
