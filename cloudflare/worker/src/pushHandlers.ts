import type * as jose from 'jose';
import type { Env } from './constants';
import { authenticateCaretakerRequest } from './auth';
import { deleteRegistration, parseRegistration, upsertRegistration } from './delivery';
import { json } from './http';
import { ValidationError } from './validate';

/**
 * The companion app's push registration: one per install, for the signed-in
 * Caretaker. Headsets never register (a device token is refused here, as on
 * every Caretaker route). The FCM token is never returned.
 */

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

/** PUT /v1/caretaker/push-registration { installationId, fcmToken, platform, sequence } */
export async function handlePutPushRegistration(request: Request, env: Env, getKey?: jose.JWTVerifyGetKey) {
	const auth = await authenticateCaretakerRequest(request, env, getKey);
	const input = parseRegistration(await readJson(request));
	const { applied } = await upsertRegistration(env, auth.caretakerId, input);
	return json({ ok: true, applied });
}

/** DELETE /v1/caretaker/push-registration/{installationId}: on sign-out. */
export async function handleDeletePushRegistration(
	request: Request,
	env: Env,
	installationId: string,
	getKey?: jose.JWTVerifyGetKey,
) {
	const auth = await authenticateCaretakerRequest(request, env, getKey);
	await deleteRegistration(env, auth.caretakerId, installationId);
	return json({ ok: true });
}
