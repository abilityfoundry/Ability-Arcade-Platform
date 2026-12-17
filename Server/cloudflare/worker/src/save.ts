import type { Env } from './constants';
import { authenticateRequest, assertSamePlayer } from './auth';
import { touchPlayer } from './d1';
import { getSave, putSave } from './r2';
import { enforceSaveSize, validatePlayerSave, ValidationError } from './validate';
import { json } from './http';
import { parseSaveBase } from './saveMerge';
import type * as jose from 'jose';

export async function handleGetSave(
	request: Request,
	env: Env,
	getKey?: jose.JWTVerifyGetKey,
): Promise<Response> {
	const auth = await authenticateRequest(request, env, getKey, { allowDevice: true });
	const stored = await getSave(env, auth.playerId);
	if (!stored) return json({ playerId: auth.playerId, save: null }, 200);
	return json({
		playerId: auth.playerId,
		save: stored.save.canonical,
		etag: stored.etag,
		updatedAt: stored.updatedAt,
	});
}

export async function handlePutSave(
	request: Request,
	env: Env,
	getKey?: jose.JWTVerifyGetKey,
): Promise<Response> {
	const auth = await authenticateRequest(request, env, getKey, { allowDevice: true });
	const raw = await request.text();
	enforceSaveSize(raw);
	let body: unknown;
	try {
		body = JSON.parse(raw);
	} catch {
		throw new ValidationError('Request body must be JSON.');
	}
	const payload = isRecord(body) && body.save !== undefined ? body.save : body;
	const save = validatePlayerSave(payload);
	assertSamePlayer(auth, save.playerId);

	const base = isRecord(body) && body.save !== undefined ? parseSaveBase(body.saveBase) : undefined;
	const result = await putSave(env, auth.playerId, save, base);
	if (result.status === 'created' || result.status === 'updated' || result.status === 'merged') {
		await touchPlayer(env, auth.playerId, new Date().toISOString(), save.lastPlatform, save.lastGame || null);
	}
	if (result.status === 'conflict') {
		return json(
			{
				error: 'save_conflict',
				message: 'Server PlayerSave is newer or different. Client must resolve explicitly.',
				serverUpdatedAt: result.serverUpdatedAt,
				serverSave: result.serverSave,
				etag: result.etag,
			},
			409,
		);
	}
	return json({ status: result.status, save: result.save, etag: result.etag });
}

function isRecord(value: unknown): value is Record<string, unknown> {
	return typeof value === 'object' && value !== null && !Array.isArray(value);
}
