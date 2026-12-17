import type * as jose from 'jose';
import type { Env } from './constants';
import {
	assertSamePlayer,
	authenticateCaretakerRequest,
	authenticateRequest,
	type AuthContext,
} from './auth';
import { rateLimit } from './devices';
import {
	createTask,
	deleteTask,
	listCaretakerTasks,
	listPlayerTasks,
	parseLimit,
	parseNewTask,
	parseRevision,
	parseStatus,
	setTaskStatus,
	TaskError,
	taskJson,
	type TaskActor,
} from './tasks';
import { ValidationError } from './validate';
import { deliverFor } from './delivery';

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

function playerActor(auth: AuthContext): TaskActor {
	return {
		accountId: auth.playerId,
		role: 'player',
		source: auth.source === 'device' ? 'headset' : auth.source === 'bearer' ? 'app' : 'website',
		isHeadset: auth.source === 'device',
	};
}

/* --- The Player's own tasks (also from their headset) -------------------- */

/** GET /v1/me/tasks?status=open|done&limit=&cursor= */
export async function handleListMyTasks(request: Request, env: Env, getKey?: jose.JWTVerifyGetKey) {
	const auth = await authenticateRequest(request, env, getKey, { allowDevice: true });
	const q = new URL(request.url).searchParams;
	return taskJson(
		await listPlayerTasks(
			env,
			auth.playerId,
			auth.playerId,
			parseStatus(q.get('status')),
			parseLimit(q.get('limit')),
			q.get('cursor'),
		),
	);
}

/** POST /v1/me/tasks { taskId, category, text, details?, playerId (required from a headset) } */
export async function handleCreateMyTask(
	request: Request,
	env: Env,
	getKey?: jose.JWTVerifyGetKey,
	ctx?: Pick<ExecutionContext, 'waitUntil'>,
) {
	const auth = await authenticateRequest(request, env, getKey, { allowDevice: true });
	const body = await readJson(request);
	// From a headset the body must name the Player its token is for, so a
	// task queued for one Player can't land on another after a switch.
	assertSamePlayer(auth, body.playerId);
	const input = parseNewTask(body);
	// The headset already gave this request to a Caretaker's app on the local
	// network: record it, without notifying anyone again.
	const notify = body.deliveredLocally !== true;
	await rateLimit(env.TASK_CREATE_LIMITER, `task:${auth.playerId}`);
	const { task, created } = await createTask(env, playerActor(auth), auth.playerId, input, Date.now(), { notify });
	// Notify the Player's Caretakers straight after the response; the cron
	// retries if this doesn't finish.
	if (created && notify) ctx?.waitUntil(deliverFor(env, 'task_created', task.taskId));
	return taskJson({ task }, created ? 201 : 200);
}

/** POST /v1/me/tasks/{taskId}/done | /reopen { revision, playerId (from a headset) } */
export async function handleSetMyTaskStatus(
	request: Request,
	env: Env,
	taskId: string,
	target: 'done' | 'open',
	getKey?: jose.JWTVerifyGetKey,
) {
	const auth = await authenticateRequest(request, env, getKey, { allowDevice: true });
	const body = await readJson(request);
	assertSamePlayer(auth, body.playerId);
	const task = await setTaskStatus(
		env,
		playerActor(auth),
		auth.playerId,
		taskId,
		target,
		parseRevision(body),
	);
	return taskJson({ task });
}

/** DELETE /v1/me/tasks/{taskId} { revision }: any of the Player's tasks; never from a headset. */
export async function handleDeleteMyTask(
	request: Request,
	env: Env,
	taskId: string,
	getKey?: jose.JWTVerifyGetKey,
) {
	const auth = await authenticateRequest(request, env, getKey);
	const body = await readJson(request);
	await deleteTask(env, playerActor(auth), auth.playerId, taskId, parseRevision(body));
	return taskJson({ ok: true });
}

/* --- A Caretaker, for a linked Player ------------------------------------- */

/**
 * The Caretaker, and proof they're linked to `playerId` right now. Not
 * linked looks the same as no such Player, so this reveals nothing.
 */
async function caretakerFor(request: Request, env: Env, playerId: string, getKey?: jose.JWTVerifyGetKey) {
	const auth = await authenticateCaretakerRequest(request, env, getKey);
	const link = await env.DB.prepare(
		`SELECT 1 FROM caretaker_player_bindings WHERE caretaker_id = ? AND player_id = ?`,
	)
		.bind(auth.caretakerId, playerId)
		.first();
	if (!link) throw new TaskError('not_found', 'No such Player.');
	const actor: TaskActor = {
		accountId: auth.caretakerId,
		role: 'caretaker',
		source: auth.source === 'bearer' ? 'app' : 'website',
		isHeadset: false,
	};
	return actor;
}

/** GET /v1/caretaker/tasks?status=open|done: across every linked Player. */
export async function handleListCaretakerTasks(request: Request, env: Env, getKey?: jose.JWTVerifyGetKey) {
	const auth = await authenticateCaretakerRequest(request, env, getKey);
	const q = new URL(request.url).searchParams;
	return taskJson(
		await listCaretakerTasks(
			env,
			auth.caretakerId,
			parseStatus(q.get('status')),
			parseLimit(q.get('limit')),
			q.get('cursor'),
		),
	);
}

/** GET /v1/caretaker/players/{playerId}/tasks?status=&limit=&cursor= */
export async function handleListPlayerTasksForCaretaker(
	request: Request,
	env: Env,
	playerId: string,
	getKey?: jose.JWTVerifyGetKey,
) {
	const actor = await caretakerFor(request, env, playerId, getKey);
	const q = new URL(request.url).searchParams;
	return taskJson(
		await listPlayerTasks(
			env,
			actor.accountId,
			playerId,
			parseStatus(q.get('status')),
			parseLimit(q.get('limit')),
			q.get('cursor'),
		),
	);
}

/** POST /v1/caretaker/players/{playerId}/tasks { taskId, category, text, details? } */
export async function handleCreateTaskForPlayer(
	request: Request,
	env: Env,
	playerId: string,
	getKey?: jose.JWTVerifyGetKey,
) {
	const actor = await caretakerFor(request, env, playerId, getKey);
	const input = parseNewTask(await readJson(request));
	const { task, created } = await createTask(env, actor, playerId, input);
	return taskJson({ task }, created ? 201 : 200);
}

/** POST /v1/caretaker/players/{playerId}/tasks/{taskId}/done | /reopen { revision } */
export async function handleSetPlayerTaskStatus(
	request: Request,
	env: Env,
	playerId: string,
	taskId: string,
	target: 'done' | 'open',
	getKey?: jose.JWTVerifyGetKey,
) {
	const actor = await caretakerFor(request, env, playerId, getKey);
	const task = await setTaskStatus(
		env,
		actor,
		playerId,
		taskId,
		target,
		parseRevision(await readJson(request)),
	);
	return taskJson({ task });
}

/** DELETE /v1/caretaker/players/{playerId}/tasks/{taskId} { revision }: only tasks this Caretaker set. */
export async function handleDeletePlayerTask(
	request: Request,
	env: Env,
	playerId: string,
	taskId: string,
	getKey?: jose.JWTVerifyGetKey,
) {
	const actor = await caretakerFor(request, env, playerId, getKey);
	await deleteTask(env, actor, playerId, taskId, parseRevision(await readJson(request)));
	return taskJson({ ok: true });
}
