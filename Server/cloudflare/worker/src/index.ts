import type { Env } from './constants';
import { applyCors, corsHeaders, errorResponse, parseAllowedOrigins } from './http';
import {
	handleAuthSession,
	handleCaretakerAuthSession,
	handleCaretakerLogout,
	handleCreateAccount,
	handleGetAccount,
	handleLogout,
	handleMeEvents,
	handleMeSessions,
	handleMeSummary,
	mapHandlerError,
} from './handlers';
import {
	handleApproveCaretakerRequest,
	handleCancelCaretakerPlayerRequest,
	handleCreateCaretakerPlayerRequest,
	handleDeleteCaretakerPlayerBinding,
	handleListCaretakerPlayers,
	handleListMyCaretakerRequests,
	handleRejectCaretakerRequest,
} from './caretakerBindings';
import { runDue } from './delivery';
import { handleDeleteAccount, handleDeletionStatus, runDeletions } from './deletion';
import { handleDeletePushRegistration, handlePutPushRegistration } from './pushHandlers';
import {
	handleCreateMyTask,
	handleCreateTaskForPlayer,
	handleDeleteMyTask,
	handleDeletePlayerTask,
	handleListCaretakerTasks,
	handleListMyTasks,
	handleListPlayerTasksForCaretaker,
	handleSetMyTaskStatus,
	handleSetPlayerTaskStatus,
} from './taskHandlers';
import {
	handleCaretakerDeviceAuthorization,
	handleCaretakerDevices,
	handleCreateDeviceAuthorization,
	handleCreateRemoteTicket,
	handleDevicePlayers,
	handleDeviceSession,
	handleDeviceToken,
	handlePlayerDeviceAuthorization,
	handlePlayerDevices,
	handleRemoveCaretakerDevice,
	handleRemovePlayerDevice,
	handleRevokeOwnDevice,
	handleRotateDeviceCredential,
	handleVerifyRemoteTicket,
} from './deviceHandlers';
import {
	handleDeleteCaretakerAvatar,
	handleDeleteMyAvatar,
	handleDeletePlayerAvatarForCaretaker,
	handleGetAvatarPhoto,
	handlePutCaretakerAvatar,
	handlePutMyAvatar,
	handlePutPlayerAvatarForCaretaker,
} from './avatars';
import { handleGetSave, handlePutSave } from './save';
import { handleSync } from './sync';
import { handleCaretakerPlayerProgress, handleMeProgress } from './progress';
import type { GoogleAuthDeps } from './firebaseAdmin';
import type * as jose from 'jose';

export { verifyFirebaseIdToken } from './auth';
export type { Env };

const SAFE_METHODS = new Set(['GET', 'HEAD', 'OPTIONS']);

export default {
	async fetch(request: Request, env: Env, ctx: ExecutionContext): Promise<Response> {
		return handleRequest(request, env, undefined, undefined, ctx);
	},

	/**
	 * Every minute (wrangler.toml [triggers]): delivers push and email jobs
	 * that are due, and works on account deletions.
	 */
	async scheduled(_controller: ScheduledController, env: Env, ctx: ExecutionContext): Promise<void> {
		ctx.waitUntil(runDue(env).then(() => undefined));
		ctx.waitUntil(runDeletions(env).then(() => undefined));
	},
};

export async function handleRequest(
	request: Request,
	env: Env,
	getKey?: jose.JWTVerifyGetKey,
	googleAuthDeps?: GoogleAuthDeps,
	ctx?: Pick<ExecutionContext, 'waitUntil'>,
): Promise<Response> {
	const origin = request.headers.get('Origin');
	const allowed = parseAllowedOrigins(env.ALLOWED_ORIGINS);
	const url = new URL(request.url);

	// Cross-site request forgery: a request that changes something and comes
	// from a browser page (so carries an Origin) must come from the site.
	// Session cookies are also SameSite=Lax, so a browser doesn't send them
	// on another site's POST; this check is the second layer, and it also
	// stops another site from starting a sign-in. The headset and companion
	// app send no Origin and authenticate with tokens.
	if (!SAFE_METHODS.has(request.method) && origin !== null && !allowed.includes(origin)) {
		return applyCors(
			errorResponse(403, 'forbidden_origin', 'Requests that change data must come from Ability Arcade.'),
			origin,
			allowed,
		);
	}

	if (request.method === 'OPTIONS') {
		return new Response(null, { status: 204, headers: corsHeaders(origin, allowed) });
	}

	try {
		const response = await route(url, request, env, getKey, googleAuthDeps, ctx);
		return applyCors(response, origin, allowed);
	} catch (err) {
		return applyCors(mapHandlerError(err), origin, allowed);
	}
}

async function route(
	url: URL,
	request: Request,
	env: Env,
	getKey?: jose.JWTVerifyGetKey,
	googleAuthDeps?: GoogleAuthDeps,
	ctx?: Pick<ExecutionContext, 'waitUntil'>,
): Promise<Response> {
	const path = url.pathname.replace(/\/+$/, '') || '/';
	const method = request.method.toUpperCase();

	if (path === '/v1/accounts' && method === 'POST') {
		return handleCreateAccount(request, env, getKey, ctx);
	}
	if (path === '/v1/account' && method === 'GET') {
		return handleGetAccount(request, env, getKey);
	}
	if (path === '/v1/account' && method === 'DELETE') {
		return handleDeleteAccount(request, env, getKey, googleAuthDeps);
	}
	const deletionStatus = path.match(/^\/v1\/account-deletions\/([^/]+)$/);
	if (deletionStatus && method === 'GET')
		return handleDeletionStatus(env, decodeURIComponent(deletionStatus[1]));
	if (path === '/v1/auth/session' && method === 'POST') {
		return handleAuthSession(request, env, getKey);
	}
	if (path === '/v1/auth/logout' && method === 'POST') {
		return handleLogout(request);
	}
	if (path === '/v1/caretaker/auth/session' && method === 'POST') {
		return handleCaretakerAuthSession(request, env, getKey);
	}
	if (path === '/v1/caretaker/auth/logout' && method === 'POST') {
		return handleCaretakerLogout(request);
	}
	if (path === '/v1/caretaker/player-requests' && method === 'POST') {
		return handleCreateCaretakerPlayerRequest(request, env, googleAuthDeps, getKey);
	}
	if (path === '/v1/me/caretaker-requests' && method === 'GET') {
		return handleListMyCaretakerRequests(request, env, getKey);
	}
	if (path === '/v1/caretaker/players' && method === 'GET') {
		return handleListCaretakerPlayers(request, env, getKey);
	}

	// Avatars (avatars.ts).
	const photo = path.match(/^\/v1\/avatars\/([^/]+)$/);
	if (photo && method === 'GET')
		return handleGetAvatarPhoto(request, env, decodeURIComponent(photo[1]), getKey);
	if (path === '/v1/me/avatar' && method === 'PUT') return handlePutMyAvatar(request, env, getKey);
	if (path === '/v1/me/avatar' && method === 'DELETE') return handleDeleteMyAvatar(request, env, getKey);
	if (path === '/v1/caretaker/avatar' && method === 'PUT')
		return handlePutCaretakerAvatar(request, env, getKey);
	if (path === '/v1/caretaker/avatar' && method === 'DELETE')
		return handleDeleteCaretakerAvatar(request, env, getKey);
	const playerAvatar = path.match(/^\/v1\/caretaker\/players\/([^/]+)\/avatar$/);
	if (playerAvatar && method === 'PUT')
		return handlePutPlayerAvatarForCaretaker(request, env, decodeURIComponent(playerAvatar[1]), getKey);
	if (playerAvatar && method === 'DELETE')
		return handleDeletePlayerAvatarForCaretaker(request, env, decodeURIComponent(playerAvatar[1]), getKey);

	// Tasks (tasks.ts, taskHandlers.ts).
	if (path === '/v1/me/tasks' && method === 'GET') return handleListMyTasks(request, env, getKey);
	if (path === '/v1/me/tasks' && method === 'POST') return handleCreateMyTask(request, env, getKey, ctx);
	if (path === '/v1/caretaker/push-registration' && method === 'PUT')
		return handlePutPushRegistration(request, env, getKey);
	const pushReg = path.match(/^\/v1\/caretaker\/push-registration\/([^/]+)$/);
	if (pushReg && method === 'DELETE')
		return handleDeletePushRegistration(request, env, decodeURIComponent(pushReg[1]), getKey);
	const myTask = path.match(/^\/v1\/me\/tasks\/([^/]+?)(?:\/(done|reopen))?$/);
	if (myTask) {
		const [, taskId, verb] = myTask;
		if (verb && method === 'POST') {
			return handleSetMyTaskStatus(
				request,
				env,
				decodeURIComponent(taskId),
				verb === 'done' ? 'done' : 'open',
				getKey,
			);
		}
		if (!verb && method === 'DELETE')
			return handleDeleteMyTask(request, env, decodeURIComponent(taskId), getKey);
	}
	if (path === '/v1/caretaker/tasks' && method === 'GET')
		return handleListCaretakerTasks(request, env, getKey);
	const playerTasks = path.match(
		/^\/v1\/caretaker\/players\/([^/]+)\/tasks(?:\/([^/]+?)(?:\/(done|reopen))?)?$/,
	);
	if (playerTasks) {
		const [, rawPlayerId, rawTaskId, verb] = playerTasks;
		const playerId = decodeURIComponent(rawPlayerId);
		if (!rawTaskId && method === 'GET')
			return handleListPlayerTasksForCaretaker(request, env, playerId, getKey);
		if (!rawTaskId && method === 'POST') return handleCreateTaskForPlayer(request, env, playerId, getKey);
		if (rawTaskId && verb && method === 'POST') {
			return handleSetPlayerTaskStatus(
				request,
				env,
				playerId,
				decodeURIComponent(rawTaskId),
				verb === 'done' ? 'done' : 'open',
				getKey,
			);
		}
		if (rawTaskId && !verb && method === 'DELETE') {
			return handleDeletePlayerTask(request, env, playerId, decodeURIComponent(rawTaskId), getKey);
		}
	}

	// Headsets (devices.ts, deviceHandlers.ts).
	if (path === '/v1/device/authorizations' && method === 'POST') {
		return handleCreateDeviceAuthorization(request, env);
	}
	if (path === '/v1/device/token' && method === 'POST') {
		return handleDeviceToken(request, env);
	}
	if (path === '/v1/device/players' && method === 'GET') {
		return handleDevicePlayers(request, env);
	}
	if (path === '/v1/device/session' && method === 'POST') {
		return handleDeviceSession(request, env);
	}
	if (path === '/v1/device/remote-tickets/verify' && method === 'POST') {
		return handleVerifyRemoteTicket(request, env);
	}
	if (path === '/v1/device/credential/rotate' && method === 'POST') {
		return handleRotateDeviceCredential(request, env);
	}
	if (path === '/v1/device/revoke' && method === 'POST') {
		return handleRevokeOwnDevice(request, env);
	}
	const codeMatch = path.match(
		/^\/v1\/(me|caretaker)\/device-authorizations\/([^/]+?)(?:\/(approve|deny))?$/,
	);
	if (codeMatch) {
		const [, who, code, verb] = codeMatch;
		const action = verb === 'approve' ? 'approve' : verb === 'deny' ? 'deny' : 'preview';
		if ((action === 'preview' && method === 'GET') || (action !== 'preview' && method === 'POST')) {
			const handler = who === 'me' ? handlePlayerDeviceAuthorization : handleCaretakerDeviceAuthorization;
			return handler(request, env, decodeURIComponent(code), action, getKey);
		}
	}
	if (path === '/v1/me/devices' && method === 'GET') {
		return handlePlayerDevices(request, env, getKey);
	}
	if (path === '/v1/caretaker/remote-tickets' && method === 'POST') {
		return handleCreateRemoteTicket(request, env, getKey);
	}
	if (path === '/v1/caretaker/devices' && method === 'GET') {
		return handleCaretakerDevices(request, env, getKey);
	}
	const removeDeviceMatch = path.match(/^\/v1\/(me|caretaker)\/devices\/([^/]+)$/);
	if (removeDeviceMatch && method === 'DELETE') {
		const [, who, id] = removeDeviceMatch;
		return who === 'me'
			? handleRemovePlayerDevice(request, env, decodeURIComponent(id), getKey)
			: handleRemoveCaretakerDevice(request, env, decodeURIComponent(id), getKey);
	}

	const approveMatch = path.match(/^\/v1\/me\/caretaker-requests\/([^/]+)\/approve$/);
	if (approveMatch && method === 'POST') {
		return handleApproveCaretakerRequest(request, env, decodeURIComponent(approveMatch[1]), getKey);
	}
	const rejectMatch = path.match(/^\/v1\/me\/caretaker-requests\/([^/]+)\/reject$/);
	if (rejectMatch && method === 'POST') {
		return handleRejectCaretakerRequest(request, env, decodeURIComponent(rejectMatch[1]), getKey);
	}
	const cancelMatch = path.match(/^\/v1\/caretaker\/player-requests\/([^/]+)\/cancel$/);
	if (cancelMatch && method === 'POST') {
		return handleCancelCaretakerPlayerRequest(request, env, decodeURIComponent(cancelMatch[1]), getKey);
	}
	const playerProgressMatch = path.match(/^\/v1\/caretaker\/players\/([^/]+)\/progress$/);
	if (playerProgressMatch && method === 'GET') {
		return handleCaretakerPlayerProgress(request, env, decodeURIComponent(playerProgressMatch[1]), getKey);
	}
	const deletePlayerMatch = path.match(/^\/v1\/caretaker\/players\/([^/]+)$/);
	if (deletePlayerMatch && method === 'DELETE') {
		return handleDeleteCaretakerPlayerBinding(request, env, decodeURIComponent(deletePlayerMatch[1]), getKey);
	}

	if ((path === '/v1/save' || path === '/v1/me/save') && method === 'GET') {
		return handleGetSave(request, env, getKey);
	}
	if (path === '/v1/save' && method === 'PUT') {
		return handlePutSave(request, env, getKey);
	}
	if (path === '/v1/sync' && method === 'POST') {
		return handleSync(request, env, getKey);
	}
	if (path === '/v1/me/sessions' && method === 'GET') {
		return handleMeSessions(request, env, getKey);
	}
	if (path === '/v1/me/events' && method === 'GET') {
		return handleMeEvents(request, env, getKey);
	}
	if (path === '/v1/me/progress' && method === 'GET') {
		return handleMeProgress(request, env, getKey);
	}
	if (path === '/v1/me/summary' && method === 'GET') {
		return handleMeSummary(request, env, getKey);
	}

	return errorResponse(404, 'not_found', 'Unknown route.');
}
