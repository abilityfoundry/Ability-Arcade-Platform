import type * as jose from 'jose';
import type { Env } from './constants';
import type { Account } from './accounts';
import { authenticateCaretakerRequest, authenticateRequest, AuthError, bearerFrom } from './auth';
import {
	answerAuthorization,
	authenticateDeviceCredential,
	cleanDeviceName,
	clientIp,
	createAuthorization,
	DeviceError,
	devicePlayers,
	issueAccessToken,
	issueRemoteTicket,
	listOwnedDevices,
	pollToken,
	previewAuthorization,
	rateLimit,
	revokeDevice,
	rotateCredential,
	verifyRemoteTicket,
	type DeviceContext,
} from './devices';
import { authenticateAccessToken } from './devices';
import { json } from './http';
import { ValidationError } from './validate';

async function readJson(request: Request): Promise<Record<string, unknown>> {
	const raw = await request.text();
	let body: unknown;
	try {
		body = JSON.parse(raw || '{}');
	} catch {
		throw new ValidationError('Request body must be JSON.');
	}
	if (typeof body !== 'object' || body === null || Array.isArray(body)) {
		throw new ValidationError('Request body must be a JSON object.');
	}
	return body as Record<string, unknown>;
}

/* --- The headset, before it's linked ------------------------------------- */

/** POST /v1/device/authorizations { deviceName }: a new code to show. */
export async function handleCreateDeviceAuthorization(request: Request, env: Env): Promise<Response> {
	await rateLimit(env.DEVICE_CREATE_LIMITER, `create:${clientIp(request)}`);
	const body = await readJson(request);
	const deviceName = cleanDeviceName(body.deviceName);
	if (!deviceName) throw new ValidationError('deviceName must be 1-60 characters.');
	// The site forwards /v1 on its own origin, so this is the site's address.
	const siteOrigin = new URL(request.url).origin;
	return json(await createAuthorization(env, deviceName, siteOrigin), 201);
}

/** POST /v1/device/token { deviceCode }: polled until the code is answered. */
export async function handleDeviceToken(request: Request, env: Env): Promise<Response> {
	const body = await readJson(request);
	if (typeof body.deviceCode !== 'string' || !body.deviceCode) {
		throw new ValidationError('deviceCode is required.');
	}
	try {
		return json(await pollToken(env, body.deviceCode));
	} catch (err) {
		// An unknown code has no row to enforce slow_down on, so guessing is
		// limited per IP instead.
		if (err instanceof DeviceError && err.code === 'invalid_grant') {
			await rateLimit(env.DEVICE_POLL_LIMITER, `poll:${clientIp(request)}`);
		}
		throw err;
	}
}

/* --- A signed-in person answers a code ----------------------------------- */

async function answer(
	request: Request,
	env: Env,
	account: Account,
	userCode: string,
	action: 'preview' | 'approve' | 'deny',
): Promise<Response> {
	if (action === 'preview') {
		await rateLimit(env.CODE_LOOKUP_LIMITER, `lookup:${account.accountId}`);
		return json(await previewAuthorization(env, account, userCode));
	}
	await rateLimit(env.CODE_APPROVE_LIMITER, `answer:${account.accountId}`);
	await answerAuthorization(env, account, userCode, action);
	return json({ status: action === 'approve' ? 'approved' : 'denied' });
}

/** GET /v1/me/device-authorizations/{code}, POST …/approve, POST …/deny (Player). */
export async function handlePlayerDeviceAuthorization(
	request: Request,
	env: Env,
	userCode: string,
	action: 'preview' | 'approve' | 'deny',
	getKey?: jose.JWTVerifyGetKey,
): Promise<Response> {
	const auth = await authenticateRequest(request, env, getKey);
	return answer(request, env, { accountId: auth.playerId, role: 'player' }, userCode, action);
}

/** GET /v1/caretaker/device-authorizations/{code}, POST …/approve, POST …/deny (Caretaker). */
export async function handleCaretakerDeviceAuthorization(
	request: Request,
	env: Env,
	userCode: string,
	action: 'preview' | 'approve' | 'deny',
	getKey?: jose.JWTVerifyGetKey,
): Promise<Response> {
	const auth = await authenticateCaretakerRequest(request, env, getKey);
	return answer(request, env, { accountId: auth.caretakerId, role: 'caretaker' }, userCode, action);
}

/* --- The linked headset, with its credential ----------------------------- */

async function authenticateDevice(request: Request, env: Env): Promise<DeviceContext> {
	const bearer = bearerFrom(request);
	if (!bearer) throw new AuthError('unauthorized', 'Missing the headset credential.');
	return authenticateDeviceCredential(env, bearer);
}

/** GET /v1/device/players: who this headset may play as. */
export async function handleDevicePlayers(request: Request, env: Env): Promise<Response> {
	const device = await authenticateDevice(request, env);
	return json({ owner: { role: device.ownerRole }, players: await devicePlayers(env, device) });
}

/** POST /v1/device/session { playerId }: a one-hour access token for that Player. */
export async function handleDeviceSession(request: Request, env: Env): Promise<Response> {
	const device = await authenticateDevice(request, env);
	const body = await readJson(request);
	return json(await issueAccessToken(env, device, body.playerId));
}

/** POST /v1/device/credential/rotate { rotationId }: a new credential. */
export async function handleRotateDeviceCredential(request: Request, env: Env): Promise<Response> {
	const device = await authenticateDevice(request, env);
	const body = await readJson(request);
	return json({ deviceCredential: await rotateCredential(env, device, body.rotationId) });
}

/** POST /v1/device/revoke: the headset signs itself out. */
export async function handleRevokeOwnDevice(request: Request, env: Env): Promise<Response> {
	const device = await authenticateDevice(request, env);
	await revokeDevice(env, device.deviceId, device.ownerAccountId);
	return json({ ok: true });
}

/* --- An owner's Headsets list -------------------------------------------- */

export async function handlePlayerDevices(
	request: Request,
	env: Env,
	getKey?: jose.JWTVerifyGetKey,
): Promise<Response> {
	const auth = await authenticateRequest(request, env, getKey);
	return json({ devices: await listOwnedDevices(env, auth.playerId) });
}

export async function handleRemovePlayerDevice(
	request: Request,
	env: Env,
	deviceId: string,
	getKey?: jose.JWTVerifyGetKey,
): Promise<Response> {
	const auth = await authenticateRequest(request, env, getKey);
	if (!(await revokeDevice(env, deviceId, auth.playerId))) throw new ValidationError('No such headset.');
	return json({ ok: true });
}

export async function handleCaretakerDevices(
	request: Request,
	env: Env,
	getKey?: jose.JWTVerifyGetKey,
): Promise<Response> {
	const auth = await authenticateCaretakerRequest(request, env, getKey);
	return json({ devices: await listOwnedDevices(env, auth.caretakerId) });
}

export async function handleRemoveCaretakerDevice(
	request: Request,
	env: Env,
	deviceId: string,
	getKey?: jose.JWTVerifyGetKey,
): Promise<Response> {
	const auth = await authenticateCaretakerRequest(request, env, getKey);
	if (!(await revokeDevice(env, deviceId, auth.caretakerId))) throw new ValidationError('No such headset.');
	return json({ ok: true });
}

/* --- The Caretaker app's remote on the same Wi-Fi ------------------------ */

/** POST /v1/caretaker/remote-tickets: a five-minute ticket to show a headset. */
export async function handleCreateRemoteTicket(
	request: Request,
	env: Env,
	getKey?: jose.JWTVerifyGetKey,
): Promise<Response> {
	const auth = await authenticateCaretakerRequest(request, env, getKey);
	return json(await issueRemoteTicket(env, auth.caretakerId), 201);
}

/**
 * POST /v1/device/remote-tickets/verify { ticket }, with the headset's access
 * token: whether the ticket's Caretaker may drive the Player the headset plays as.
 */
export async function handleVerifyRemoteTicket(request: Request, env: Env): Promise<Response> {
	const bearer = bearerFrom(request);
	if (!bearer) throw new DeviceError('invalid_token', 'A headset access token is required.');
	const { playerId } = await authenticateAccessToken(env, bearer);
	const body = await readJson(request);
	return json(await verifyRemoteTicket(env, body.ticket, playerId));
}
