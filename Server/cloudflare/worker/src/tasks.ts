import type { Env } from './constants';
import { json } from './http';
import { ValidationError } from './validate';
import { outboxForNewTask } from './delivery';

/**
 * Tasks: requests from a Player to the people who support them, and tasks a
 * Caretaker sets for a Player.
 *
 * Who may do what (routes check the caller first; this module assumes the
 * caller may act for `playerId`):
 *
 *   |              | Player          | Headset (as its Player) | Linked Caretaker        |
 *   | See          | own             | own                     | that Player's           |
 *   | Create       | for self        | for self                | for that Player         |
 *   | Done/reopen  | own             | own                     | that Player's           |
 *   | Delete       | any of theirs   | never                   | only tasks they created |
 *
 * A Caretaker's access is the live link, checked on every request, so it ends
 * the moment the link is removed. Work done from a headset is attributed to
 * the Player it acts as, never to the Caretaker who owns the headset.
 *
 * Retries: the client picks task_id (a UUID). Creating it again returns the
 * same task; a deleted task's ID is remembered for 30 days so a late retry
 * can't bring it back. Done, reopen and delete name the revision they saw, so
 * a delayed retry can't undo a newer change.
 *
 * Done tasks expire 30 days after they were done. Open tasks never expire.
 * Task text never goes in logs.
 */

export const TASK_CATEGORIES = ['food_and_drink', 'personal_care', 'other'] as const;
export type TaskCategory = (typeof TASK_CATEGORIES)[number];
export type TaskSource = 'headset' | 'app' | 'website';
export type TaskStatus = 'open' | 'done';

export const DONE_TASK_RETENTION_DAYS = 30;
export const DELETED_ID_RETENTION_DAYS = 30;
const DEFAULT_LIMIT = 50;
const MAX_LIMIT = 100;
const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export type TaskErrorCode = 'not_found' | 'stale' | 'gone' | 'forbidden' | 'task_id_taken';
const STATUS: Record<TaskErrorCode, number> = {
	not_found: 404,
	stale: 409,
	gone: 410,
	forbidden: 403,
	task_id_taken: 409,
};

export class TaskError extends Error {
	constructor(
		public readonly code: TaskErrorCode,
		message: string,
		public readonly extra: Record<string, unknown> = {},
	) {
		super(message);
		this.name = 'TaskError';
	}

	get status(): number {
		return STATUS[this.code];
	}
}

/** Who is acting: the account doing it, and how it counts for permissions. */
export interface TaskActor {
	/** For attribution: the Player (also when on a headset) or the Caretaker. */
	accountId: string;
	role: 'player' | 'caretaker';
	source: TaskSource;
	/** Headsets may create and complete, never delete. */
	isHeadset: boolean;
}

export interface Task {
	taskId: string;
	playerId: string;
	category: string;
	text: string;
	details: string | null;
	status: TaskStatus;
	source: TaskSource;
	/** Who set it: the Player themselves, or a Caretaker. Never an account ID. */
	createdBy: 'player' | 'caretaker';
	/** True when the caller created it. */
	createdByMe: boolean;
	createdAt: string;
	doneAt: string | null;
	revision: number;
}

type TaskRow = {
	task_id: string;
	player_id: string;
	created_by_account_id: string | null;
	created_by_role: 'player' | 'caretaker';
	source: TaskSource;
	category: string;
	text: string;
	details: string | null;
	status: TaskStatus;
	done_at: string | null;
	revision: number;
	created_at: string;
	player_display_name?: string | null;
};

const COLUMNS = `t.task_id, t.player_id, t.created_by_account_id, t.created_by_role, t.source, t.category,
  t.text, t.details, t.status, t.done_at, t.revision, t.created_at`;

function toTask(row: TaskRow, callerAccountId: string): Task {
	return {
		taskId: row.task_id,
		playerId: row.player_id,
		category: row.category,
		text: row.text,
		details: row.details,
		status: row.status,
		source: row.source,
		createdBy: row.created_by_role,
		createdByMe: row.created_by_account_id === callerAccountId,
		createdAt: row.created_at,
		doneAt: row.done_at,
		revision: row.revision,
	};
}

/** Task responses are personal: never cached anywhere. */
export function taskJson(body: unknown, status = 200): Response {
	return json(body, status, { 'Cache-Control': 'private, no-store' });
}

function iso(ms: number): string {
	return new Date(ms).toISOString();
}

function doneCutoff(nowMs: number): string {
	return iso(nowMs - DONE_TASK_RETENTION_DAYS * 24 * 60 * 60 * 1000);
}

/* --- Input ---------------------------------------------------------------- */

export interface NewTaskInput {
	taskId: string;
	category: TaskCategory;
	text: string;
	details: string | null;
}

function trimmed(value: unknown): string | null {
	return typeof value === 'string' ? value.replace(/\s+/g, ' ').trim() : null;
}

export function parseNewTask(body: Record<string, unknown>): NewTaskInput {
	if (typeof body.taskId !== 'string' || !UUID.test(body.taskId)) {
		throw new ValidationError('taskId must be a UUID the app or headset chooses.');
	}
	if (!TASK_CATEGORIES.includes(body.category as TaskCategory)) {
		throw new ValidationError(`category must be one of ${TASK_CATEGORIES.join(', ')}.`);
	}
	const text = trimmed(body.text);
	if (!text || text.length > 200) throw new ValidationError('text must be 1-200 characters.');
	let details: string | null = null;
	if (body.details !== undefined && body.details !== null) {
		details = trimmed(body.details);
		if (details === null || details.length > 500) {
			throw new ValidationError('details must be at most 500 characters.');
		}
		if (details === '') details = null;
	}
	return { taskId: body.taskId.toLowerCase(), category: body.category as TaskCategory, text, details };
}

export function parseRevision(body: Record<string, unknown>): number {
	const revision = body.revision;
	if (typeof revision !== 'number' || !Number.isInteger(revision) || revision < 1) {
		throw new ValidationError('revision must be the revision of the task you saw.');
	}
	return revision;
}

export function parseStatus(value: string | null): TaskStatus {
	if (value !== 'open' && value !== 'done') throw new ValidationError('status must be open or done.');
	return value;
}

export function parseLimit(value: string | null): number {
	if (value === null) return DEFAULT_LIMIT;
	const n = Number(value);
	if (!Number.isInteger(n) || n < 1 || n > MAX_LIMIT) {
		throw new ValidationError(`limit must be 1-${MAX_LIMIT}.`);
	}
	return n;
}

/* --- Cursors -------------------------------------------------------------- */

interface Cursor {
	createdAt: string;
	taskId: string;
}

/** A cursor is tied to the list it came from (its status and scope). */
function encodeCursor(row: TaskRow, status: TaskStatus, scope: string): string {
	const raw = JSON.stringify({ c: row.created_at, i: row.task_id, s: status, p: scope });
	return btoa(raw).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/g, '');
}

function decodeCursor(value: string | null, status: TaskStatus, scope: string): Cursor | null {
	if (value === null) return null;
	try {
		const padded = value.replace(/-/g, '+').replace(/_/g, '/') + '==='.slice((value.length + 3) % 4);
		const parsed = JSON.parse(atob(padded)) as { c?: unknown; i?: unknown; s?: unknown; p?: unknown };
		if (
			typeof parsed.c === 'string' &&
			!Number.isNaN(Date.parse(parsed.c)) &&
			typeof parsed.i === 'string' &&
			UUID.test(parsed.i) &&
			parsed.s === status &&
			parsed.p === scope
		) {
			return { createdAt: parsed.c, taskId: parsed.i };
		}
	} catch {
		// Falls through to the error below.
	}
	throw new ValidationError('cursor is not valid for this list.');
}

/* --- Housekeeping --------------------------------------------------------- */

/** Removes done tasks and deleted-task markers past their 30 days. */
async function expireOld(env: Env, nowMs: number): Promise<void> {
	await env.DB.batch([
		env.DB.prepare(`DELETE FROM tasks WHERE status = 'done' AND done_at < ?`).bind(doneCutoff(nowMs)),
		env.DB.prepare(`DELETE FROM deleted_task_ids WHERE deleted_at < ?`).bind(
			iso(nowMs - DELETED_ID_RETENTION_DAYS * 24 * 60 * 60 * 1000),
		),
	]);
}

/* --- Reading -------------------------------------------------------------- */

export interface TaskPage {
	tasks: (Task & { playerDisplayName?: string | null })[];
	nextCursor: string | null;
}

function page(
	rows: TaskRow[],
	limit: number,
	status: TaskStatus,
	scope: string,
	callerAccountId: string,
	withPlayerName: boolean,
): TaskPage {
	const more = rows.length > limit;
	const shown = more ? rows.slice(0, limit) : rows;
	return {
		tasks: shown.map((row) => ({
			...toTask(row, callerAccountId),
			...(withPlayerName ? { playerDisplayName: row.player_display_name ?? null } : {}),
		})),
		nextCursor: more ? encodeCursor(shown[shown.length - 1], status, scope) : null,
	};
}

/** One Player's tasks, newest first. */
export async function listPlayerTasks(
	env: Env,
	callerAccountId: string,
	playerId: string,
	status: TaskStatus,
	limit: number,
	cursorValue: string | null,
	nowMs = Date.now(),
): Promise<TaskPage> {
	await expireOld(env, nowMs);
	const scope = `player:${playerId}`;
	const cursor = decodeCursor(cursorValue, status, scope);
	const rows = await env.DB.prepare(
		`SELECT ${COLUMNS} FROM tasks t
     WHERE t.player_id = ? AND t.status = ?
       AND (t.status = 'open' OR t.done_at >= ?)
       AND (? IS NULL OR t.created_at < ? OR (t.created_at = ? AND t.task_id < ?))
     ORDER BY t.created_at DESC, t.task_id DESC
     LIMIT ?`,
	)
		.bind(
			playerId,
			status,
			doneCutoff(nowMs),
			cursor?.createdAt ?? null,
			cursor?.createdAt ?? null,
			cursor?.createdAt ?? null,
			cursor?.taskId ?? null,
			limit + 1,
		)
		.all<TaskRow>();
	return page(rows.results ?? [], limit, status, scope, callerAccountId, false);
}

/** A Caretaker's tasks across every Player they're linked to right now. */
export async function listCaretakerTasks(
	env: Env,
	caretakerId: string,
	status: TaskStatus,
	limit: number,
	cursorValue: string | null,
	nowMs = Date.now(),
): Promise<TaskPage> {
	await expireOld(env, nowMs);
	const scope = `caretaker:${caretakerId}`;
	const cursor = decodeCursor(cursorValue, status, scope);
	const rows = await env.DB.prepare(
		`SELECT ${COLUMNS}, p.display_name AS player_display_name
     FROM caretaker_player_bindings b
     JOIN tasks t ON t.player_id = b.player_id
     JOIN players p ON p.player_id = t.player_id
     WHERE b.caretaker_id = ? AND t.status = ?
       AND (t.status = 'open' OR t.done_at >= ?)
       AND (? IS NULL OR t.created_at < ? OR (t.created_at = ? AND t.task_id < ?))
     ORDER BY t.created_at DESC, t.task_id DESC
     LIMIT ?`,
	)
		.bind(
			caretakerId,
			status,
			doneCutoff(nowMs),
			cursor?.createdAt ?? null,
			cursor?.createdAt ?? null,
			cursor?.createdAt ?? null,
			cursor?.taskId ?? null,
			limit + 1,
		)
		.all<TaskRow>();
	return page(rows.results ?? [], limit, status, scope, caretakerId, true);
}

async function loadTask(env: Env, taskId: string, playerId: string, nowMs: number): Promise<TaskRow | null> {
	return env.DB.prepare(
		`SELECT ${COLUMNS} FROM tasks t
     WHERE t.task_id = ? AND t.player_id = ? AND (t.status = 'open' OR t.done_at >= ?)`,
	)
		.bind(taskId.toLowerCase(), playerId, doneCutoff(nowMs))
		.first<TaskRow>();
}

/* --- Changing ------------------------------------------------------------- */

/**
 * Creates a task, or returns the one this taskId already made. A taskId
 * used for anything else, or one that was deleted, is refused without
 * revealing any task content. `notify: false` records it without a push
 * notification (a request the Caretaker's app already got on the local
 * network).
 */
export async function createTask(
	env: Env,
	actor: TaskActor,
	playerId: string,
	input: NewTaskInput,
	nowMs = Date.now(),
	{ notify = true }: { notify?: boolean } = {},
): Promise<{ task: Task; created: boolean }> {
	const now = iso(nowMs);
	// One statement, so a delete landing at the same moment can't be undone:
	// the insert itself refuses an ID that has been deleted.
	// One batch with its outbox job: a Player's new task and its push
	// notification are stored together or not at all (delivery.ts).
	const insert = env.DB.prepare(
		`INSERT INTO tasks (task_id, player_id, created_by_account_id, created_by_role, source, category, text, details,
                          status, revision, created_at, updated_at)
       SELECT ?, ?, ?, ?, ?, ?, ?, ?, 'open', 1, ?, ?
       WHERE NOT EXISTS (SELECT 1 FROM deleted_task_ids WHERE task_id = ?)
       ON CONFLICT (task_id) DO NOTHING`,
	).bind(
		input.taskId,
		playerId,
		actor.accountId,
		actor.role,
		actor.source,
		input.category,
		input.text,
		input.details,
		now,
		now,
		input.taskId,
	);
	const [result] = await env.DB.batch(notify ? [insert, outboxForNewTask(env, input.taskId, now)] : [insert]);

	if ((result.meta?.changes ?? 0) === 0) {
		const deleted = await env.DB.prepare(`SELECT 1 FROM deleted_task_ids WHERE task_id = ?`)
			.bind(input.taskId)
			.first();
		if (deleted) throw new TaskError('gone', 'This task was deleted.');
	}

	const row = await env.DB.prepare(`SELECT ${COLUMNS}, t.player_id FROM tasks t WHERE t.task_id = ?`)
		.bind(input.taskId)
		.first<TaskRow>();
	if (!row || row.player_id !== playerId || row.created_by_account_id !== actor.accountId) {
		throw new TaskError('task_id_taken', 'That taskId is already used. Choose a new one.');
	}
	return { task: toTask(row, actor.accountId), created: (result.meta?.changes ?? 0) === 1 };
}

/**
 * Marks a task done or open again. Already in that state: returned as it is,
 * keeping who did it first. Otherwise it must still be at the revision the
 * caller saw, or it's refused as stale with the current task.
 */
export async function setTaskStatus(
	env: Env,
	actor: TaskActor,
	playerId: string,
	taskId: string,
	target: TaskStatus,
	revision: number,
	nowMs = Date.now(),
): Promise<Task> {
	const row = await loadTask(env, taskId, playerId, nowMs);
	if (!row) throw new TaskError('not_found', 'No such task.');
	if (row.status === target) return toTask(row, actor.accountId);

	const now = iso(nowMs);
	const result =
		target === 'done'
			? await env.DB.prepare(
					`UPDATE tasks SET status = 'done', done_at = ?, done_by_account_id = ?, revision = revision + 1, updated_at = ?
           WHERE task_id = ? AND player_id = ? AND status = 'open' AND revision = ?`,
				)
					.bind(now, actor.accountId, now, row.task_id, playerId, revision)
					.run()
			: await env.DB.prepare(
					`UPDATE tasks SET status = 'open', done_at = NULL, done_by_account_id = NULL, revision = revision + 1, updated_at = ?
           WHERE task_id = ? AND player_id = ? AND status = 'done' AND revision = ?`,
				)
					.bind(now, row.task_id, playerId, revision)
					.run();

	const current = await loadTask(env, taskId, playerId, nowMs);
	if (!current) throw new TaskError('not_found', 'No such task.');
	if ((result.meta?.changes ?? 0) !== 1 && current.status !== target) {
		throw new TaskError('stale', 'This task changed since you loaded it.', {
			task: toTask(current, actor.accountId),
		});
	}
	return toTask(current, actor.accountId);
}

/**
 * Deletes a task. A Player may delete any of theirs; a Caretaker only tasks
 * they created; a headset never. The ID is remembered for 30 days.
 */
export async function deleteTask(
	env: Env,
	actor: TaskActor,
	playerId: string,
	taskId: string,
	revision: number,
	nowMs = Date.now(),
): Promise<void> {
	if (actor.isHeadset) throw new TaskError('forbidden', 'A headset can’t delete tasks.');
	const row = await loadTask(env, taskId, playerId, nowMs);
	if (!row) throw new TaskError('not_found', 'No such task.');
	if (actor.role === 'caretaker' && row.created_by_account_id !== actor.accountId) {
		throw new TaskError('forbidden', 'You can only delete tasks you set.');
	}
	const creatorRule = actor.role === 'caretaker' ? 'AND created_by_account_id = ?' : '';
	const creatorArgs = actor.role === 'caretaker' ? [actor.accountId] : [];
	const results = await env.DB.batch([
		env.DB.prepare(
			`INSERT INTO deleted_task_ids (task_id, player_id, deleted_at)
       SELECT task_id, player_id, ? FROM tasks
       WHERE task_id = ? AND player_id = ? AND revision = ? ${creatorRule}`,
		).bind(iso(nowMs), row.task_id, playerId, revision, ...creatorArgs),
		env.DB.prepare(
			`DELETE FROM tasks WHERE task_id = ? AND player_id = ? AND revision = ? ${creatorRule}`,
		).bind(row.task_id, playerId, revision, ...creatorArgs),
	]);
	if ((results[1]?.meta?.changes ?? 0) !== 1) {
		const current = await loadTask(env, taskId, playerId, nowMs);
		if (!current) throw new TaskError('not_found', 'No such task.');
		throw new TaskError('stale', 'This task changed since you loaded it.', {
			task: toTask(current, actor.accountId),
		});
	}
}
