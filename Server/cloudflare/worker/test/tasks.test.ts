/*
  Tasks, end to end on real SQLite: who may see, create, complete and delete;
  retries that never duplicate or resurrect; stale changes refused; the
  Caretaker's list across Players; paging; and 30-day expiry of done tasks.
*/
import { afterEach, describe, expect, it, vi } from 'vitest';
import { api, createEnv, firebaseToken, mockGoogleAuthDeps, sessionCookie, signUp } from './helpers';

type TestEnv = ReturnType<typeof createEnv>;
afterEach(() => vi.useRealTimers());

const at = (ms: number) => {
	vi.useFakeTimers({ toFake: ['Date'] });
	vi.setSystemTime(ms);
};
const T0 = Date.parse('2026-10-01T12:00:00.000Z');
const DAY = 24 * 60 * 60 * 1000;

let n = 0;
const newId = () => `00000000-0000-4000-8000-${String(++n).padStart(12, '0')}`;
const task = (overrides: Record<string, unknown> = {}) => ({
	taskId: newId(),
	category: 'food_and_drink',
	text: "I'm thirsty",
	...overrides,
});

async function link(env: TestEnv, caretakerUid: string, playerUid: string, email: string) {
	const caretakerCookie = await sessionCookie(env, caretakerUid, 'caretaker');
	const req = await api(env, 'POST', '/v1/caretaker/player-requests', {
		cookie: caretakerCookie,
		json: { email },
		googleAuthDeps: mockGoogleAuthDeps({ [email]: playerUid }),
	});
	const playerCookie = await sessionCookie(env, playerUid, 'player', { email });
	await api(env, 'POST', `/v1/me/caretaker-requests/${req.json.requestId}/approve`, { cookie: playerCookie });
}

/** A Player "p" linked to Caretaker "c", with their Firebase tokens. */
async function setup(env: TestEnv) {
	const caretakerId = await signUp(env, 'c', 'caretaker');
	const playerId = await signUp(env, 'p', 'player', { email: 'p@example.com' });
	await link(env, 'c', 'p', 'p@example.com');
	return {
		caretakerId,
		playerId,
		playerToken: await firebaseToken('p'),
		caretakerToken: await firebaseToken('c'),
	};
}

/** A headset linked by Caretaker "c", with an access token for `playerId`. */
async function headsetToken(env: TestEnv, playerId: string) {
	const code = (await api(env, 'POST', '/v1/device/authorizations', { json: { deviceName: 'Clinic 1' } }))
		.json;
	await api(env, 'POST', `/v1/caretaker/device-authorizations/${code.userCode}/approve`, {
		token: await firebaseToken('c'),
	});
	const cred = (await api(env, 'POST', '/v1/device/token', { json: { deviceCode: code.deviceCode } })).json
		.deviceCredential;
	return (await api(env, 'POST', '/v1/device/session', { token: cred, json: { playerId } })).json
		.accessToken as string;
}

describe('creating tasks', () => {
	it('a Player creates a task for themselves; their Caretaker sees it', async () => {
		const env = createEnv();
		const { playerId, playerToken, caretakerToken } = await setup(env);
		const body = task({ details: '  cold   please ' });
		const created = await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: body });
		expect(created.status).toBe(201);
		expect(created.headers.get('Cache-Control')).toBe('private, no-store');
		expect(created.json.task).toMatchObject({
			taskId: body.taskId,
			playerId,
			category: 'food_and_drink',
			text: "I'm thirsty",
			details: 'cold please',
			status: 'open',
			source: 'app',
			createdBy: 'player',
			createdByMe: true,
			revision: 1,
		});

		const seen = await api(env, 'GET', `/v1/caretaker/players/${playerId}/tasks?status=open`, {
			token: caretakerToken,
		});
		expect(seen.json.tasks.map((t: { taskId: string }) => t.taskId)).toEqual([body.taskId]);
		expect(seen.json.tasks[0].createdByMe).toBe(false);
	});

	it('a Caretaker creates a task for a linked Player, and the Player sees who set it', async () => {
		const env = createEnv();
		const { playerId, playerToken, caretakerToken } = await setup(env);
		const created = await api(env, 'POST', `/v1/caretaker/players/${playerId}/tasks`, {
			token: caretakerToken,
			json: task({ category: 'other', text: 'Stretch break at 3pm' }),
		});
		expect(created.status).toBe(201);
		const mine = await api(env, 'GET', '/v1/me/tasks?status=open', { token: playerToken });
		expect(mine.json.tasks[0]).toMatchObject({
			text: 'Stretch break at 3pm',
			createdBy: 'caretaker',
			createdByMe: false,
		});
	});

	it('a retry with the same taskId returns the same task, never a second one', async () => {
		const env = createEnv();
		const { playerToken } = await setup(env);
		const body = task();
		expect((await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: body })).status).toBe(201);
		const again = await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: body });
		expect(again.status).toBe(200);
		expect(again.json.task.taskId).toBe(body.taskId);
		expect(env.DB.rows('tasks')).toHaveLength(1);
	});

	it('the same taskId sent twice at once makes one task', async () => {
		const env = createEnv();
		const { playerToken } = await setup(env);
		const body = task();
		const results = await Promise.all([
			api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: body }),
			api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: body }),
		]);
		expect(results.map((r) => r.status).sort()).toEqual([200, 201]);
		expect(env.DB.rows('tasks')).toHaveLength(1);
	});

	it('a taskId already used for another Player or creator is refused, revealing nothing', async () => {
		const env = createEnv();
		const { playerId, playerToken, caretakerToken } = await setup(env);
		const body = task({ text: 'private words' });
		await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: body });
		const clash = await api(env, 'POST', `/v1/caretaker/players/${playerId}/tasks`, {
			token: caretakerToken,
			json: body,
		});
		expect(clash.status).toBe(409);
		expect(clash.json.error).toBe('task_id_taken');
		expect(JSON.stringify(clash.json)).not.toContain('private words');
	});

	it('two different requests with the same text are two tasks (no server-side merging)', async () => {
		const env = createEnv();
		const { playerToken } = await setup(env);
		await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: task() });
		await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: task() });
		expect(env.DB.rows('tasks')).toHaveLength(2);
	});

	it.each([
		["a taskId that isn't a UUID", { taskId: 'abc' }],
		['an unknown category', { category: 'urgent' }],
		['empty text', { text: '' }],
		['whitespace-only text', { text: '   ' }],
		['text over 200 characters', { text: 'x'.repeat(201) }],
		['details over 500 characters', { details: 'x'.repeat(501) }],
	])('refuses %s with 400', async (_label, override) => {
		const env = createEnv();
		const { playerToken } = await setup(env);
		const res = await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: task(override) });
		expect(res.status).toBe(400);
		expect(env.DB.rows('tasks')).toHaveLength(0);
	});

	it("a Caretaker can't create for, list or reach a Player they aren't linked to", async () => {
		const env = createEnv();
		const { caretakerToken } = await setup(env);
		const strangerId = await signUp(env, 's', 'player');
		const create = await api(env, 'POST', `/v1/caretaker/players/${strangerId}/tasks`, {
			token: caretakerToken,
			json: task(),
		});
		expect(create.status).toBe(404);
		const list = await api(env, 'GET', `/v1/caretaker/players/${strangerId}/tasks?status=open`, {
			token: caretakerToken,
		});
		expect(list.status).toBe(404);
	});

	it('creating tasks too fast is rate-limited', async () => {
		const env = createEnv();
		const { playerToken } = await setup(env);
		env.TASK_CREATE_LIMITER = { limit: async () => ({ success: false }) } as unknown as RateLimit;
		expect((await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: task() })).status).toBe(429);
	});
});

describe('from a headset', () => {
	it('creates for its current Player, attributed to that Player, not the Caretaker who owns it', async () => {
		const env = createEnv();
		const { playerId, playerToken } = await setup(env);
		const token = await headsetToken(env, playerId);
		const created = await api(env, 'POST', '/v1/me/tasks', { token, json: { ...task(), playerId } });
		expect(created.status).toBe(201);
		expect(created.json.task).toMatchObject({ source: 'headset', createdBy: 'player' });
		expect(env.DB.rows<{ created_by_account_id: string }>('tasks')[0].created_by_account_id).toBe(playerId);
		const mine = await api(env, 'GET', '/v1/me/tasks?status=open', { token: playerToken });
		expect(mine.json.tasks[0].createdByMe).toBe(true);
	});

	it("must name its Player, so a task queued for Player A can't land on Player B", async () => {
		const env = createEnv();
		const { playerId } = await setup(env);
		const otherId = await signUp(env, 'p2', 'player', { email: 'p2@example.com' });
		await link(env, 'c', 'p2', 'p2@example.com');
		const tokenForB = await headsetToken(env, otherId);
		expect((await api(env, 'POST', '/v1/me/tasks', { token: tokenForB, json: task() })).status).toBe(400);
		const queuedForA = await api(env, 'POST', '/v1/me/tasks', {
			token: tokenForB,
			json: { ...task(), playerId },
		});
		expect(queuedForA.status).toBe(401);
		expect(env.DB.rows('tasks')).toHaveLength(0);
	});

	it('a request the app already got on the local network is recorded, without a notification', async () => {
		const env = createEnv();
		const { playerId, caretakerToken } = await setup(env);
		const token = await headsetToken(env, playerId);
		const local = task({ playerId, deliveredLocally: true });
		const res = await api(env, 'POST', '/v1/me/tasks', { token, json: local });
		expect(res.status).toBe(201);
		const seen = await api(env, 'GET', `/v1/caretaker/players/${playerId}/tasks?status=open`, {
			token: caretakerToken,
		});
		expect(seen.json.tasks.map((t: { taskId: string }) => t.taskId)).toEqual([local.taskId]);
		const taskPushes = () => env.DB.rows('outbox').filter((row) => row.kind === 'task_created');
		expect(taskPushes()).toHaveLength(0);

		// An ordinary request still notifies.
		await api(env, 'POST', '/v1/me/tasks', { token, json: task({ playerId }) });
		expect(taskPushes()).toHaveLength(1);
	});

	it('may mark done and reopen, but never delete', async () => {
		const env = createEnv();
		const { playerId } = await setup(env);
		const token = await headsetToken(env, playerId);
		const t = (await api(env, 'POST', '/v1/me/tasks', { token, json: { ...task(), playerId } })).json.task;
		const done = await api(env, 'POST', `/v1/me/tasks/${t.taskId}/done`, {
			token,
			json: { playerId, revision: 1 },
		});
		expect(done.json.task.status).toBe('done');
		const reopened = await api(env, 'POST', `/v1/me/tasks/${t.taskId}/reopen`, {
			token,
			json: { playerId, revision: 2 },
		});
		expect(reopened.json.task.status).toBe('open');
		const del = await api(env, 'DELETE', `/v1/me/tasks/${t.taskId}`, { token, json: { revision: 3 } });
		expect(del.status).toBe(403);
		expect(env.DB.rows('tasks')).toHaveLength(1);
	});

	it("can't reach a Caretaker's task routes", async () => {
		const env = createEnv();
		const { playerId } = await setup(env);
		const token = await headsetToken(env, playerId);
		expect((await api(env, 'GET', '/v1/caretaker/tasks?status=open', { token })).status).toBe(403);
		expect(
			(await api(env, 'GET', `/v1/caretaker/players/${playerId}/tasks?status=open`, { token })).status,
		).toBe(403);
	});
});

describe('done, reopen and stale changes', () => {
	it('done records who and when; a repeated done keeps the first; reopen clears both', async () => {
		const env = createEnv();
		const { playerId, playerToken, caretakerToken } = await setup(env);
		const t = (await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: task() })).json.task;
		const byCaretaker = await api(env, 'POST', `/v1/caretaker/players/${playerId}/tasks/${t.taskId}/done`, {
			token: caretakerToken,
			json: { revision: 1 },
		});
		expect(byCaretaker.json.task).toMatchObject({ status: 'done', revision: 2 });
		const doneBy = () =>
			env.DB.rows<{ done_by_account_id: string | null; done_at: string | null }>('tasks')[0];
		const first = doneBy();
		const again = await api(env, 'POST', `/v1/me/tasks/${t.taskId}/done`, {
			token: playerToken,
			json: { revision: 1 },
		});
		expect(again.status).toBe(200);
		expect(doneBy()).toEqual(first);
		await api(env, 'POST', `/v1/me/tasks/${t.taskId}/reopen`, { token: playerToken, json: { revision: 2 } });
		expect(doneBy()).toMatchObject({ done_by_account_id: null, done_at: null });
	});

	it('a change based on an old revision is refused as stale, with the current task', async () => {
		const env = createEnv();
		const { playerToken } = await setup(env);
		const t = (await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: task() })).json.task;
		await api(env, 'POST', `/v1/me/tasks/${t.taskId}/done`, { token: playerToken, json: { revision: 1 } });
		await api(env, 'POST', `/v1/me/tasks/${t.taskId}/reopen`, { token: playerToken, json: { revision: 2 } });
		// A delayed "done" from before the reopen must not undo it.
		const late = await api(env, 'POST', `/v1/me/tasks/${t.taskId}/done`, {
			token: playerToken,
			json: { revision: 1 },
		});
		expect(late.status).toBe(409);
		expect(late.json).toMatchObject({ error: 'stale', task: { status: 'open', revision: 3 } });
	});

	it('a reopen racing another reopen ends open, applied once', async () => {
		const env = createEnv();
		const { playerToken } = await setup(env);
		const t = (await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: task() })).json.task;
		await api(env, 'POST', `/v1/me/tasks/${t.taskId}/done`, { token: playerToken, json: { revision: 1 } });
		// Between reading the task and writing, someone else reopens it.
		const originalPrepare = env.DB.prepare.bind(env.DB);
		let injected = false;
		env.DB.prepare = ((sql: string) => {
			if (!injected && sql.includes("SET status = 'open'")) {
				injected = true;
				env.DB.db.exec(
					`UPDATE tasks SET status = 'open', done_at = NULL, done_by_account_id = NULL, revision = 3`,
				);
			}
			return originalPrepare(sql);
		}) as typeof env.DB.prepare;
		const res = await api(env, 'POST', `/v1/me/tasks/${t.taskId}/reopen`, {
			token: playerToken,
			json: { revision: 2 },
		});
		env.DB.prepare = originalPrepare;
		expect(res.status).toBe(200);
		expect(res.json.task).toMatchObject({ status: 'open', revision: 3 });
	});

	it('an unknown task is 404', async () => {
		const env = createEnv();
		const { playerToken } = await setup(env);
		const res = await api(env, 'POST', `/v1/me/tasks/${newId()}/done`, {
			token: playerToken,
			json: { revision: 1 },
		});
		expect(res.status).toBe(404);
	});

	it('a change without a revision is refused', async () => {
		const env = createEnv();
		const { playerToken } = await setup(env);
		const t = (await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: task() })).json.task;
		expect(
			(await api(env, 'POST', `/v1/me/tasks/${t.taskId}/done`, { token: playerToken, json: {} })).status,
		).toBe(400);
	});
});

describe('deleting', () => {
	it('a Player may delete any task of theirs, including one a Caretaker set', async () => {
		const env = createEnv();
		const { playerId, playerToken, caretakerToken } = await setup(env);
		const t = (
			await api(env, 'POST', `/v1/caretaker/players/${playerId}/tasks`, {
				token: caretakerToken,
				json: task(),
			})
		).json.task;
		const del = await api(env, 'DELETE', `/v1/me/tasks/${t.taskId}`, {
			token: playerToken,
			json: { revision: 1 },
		});
		expect(del.status).toBe(200);
		expect(env.DB.rows('tasks')).toHaveLength(0);
	});

	it('a Caretaker may delete only tasks they set', async () => {
		const env = createEnv();
		const { playerId, playerToken, caretakerToken } = await setup(env);
		const playersOwn = (await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: task() })).json
			.task;
		const refused = await api(env, 'DELETE', `/v1/caretaker/players/${playerId}/tasks/${playersOwn.taskId}`, {
			token: caretakerToken,
			json: { revision: 1 },
		});
		expect(refused.status).toBe(403);
		const theirs = (
			await api(env, 'POST', `/v1/caretaker/players/${playerId}/tasks`, {
				token: caretakerToken,
				json: task(),
			})
		).json.task;
		const ok = await api(env, 'DELETE', `/v1/caretaker/players/${playerId}/tasks/${theirs.taskId}`, {
			token: caretakerToken,
			json: { revision: 1 },
		});
		expect(ok.status).toBe(200);
		expect(env.DB.rows('tasks')).toHaveLength(1);
	});

	it("a Caretaker can't delete a Player's done task either (only their own)", async () => {
		const env = createEnv();
		const { playerId, playerToken, caretakerToken } = await setup(env);
		const t = (await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: task() })).json.task;
		await api(env, 'POST', `/v1/caretaker/players/${playerId}/tasks/${t.taskId}/done`, {
			token: caretakerToken,
			json: { revision: 1 },
		});
		const res = await api(env, 'DELETE', `/v1/caretaker/players/${playerId}/tasks/${t.taskId}`, {
			token: caretakerToken,
			json: { revision: 2 },
		});
		expect(res.status).toBe(403);
	});

	it("a late retry of a deleted task's create is 410 gone, and doesn't bring it back", async () => {
		const env = createEnv();
		const { playerToken } = await setup(env);
		const body = task();
		await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: body });
		await api(env, 'DELETE', `/v1/me/tasks/${body.taskId}`, { token: playerToken, json: { revision: 1 } });
		const retry = await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: body });
		expect(retry.status).toBe(410);
		expect(env.DB.rows('tasks')).toHaveLength(0);
	});

	it("a create landing at the same moment as its delete still can't bring it back", async () => {
		const env = createEnv();
		const { playerToken } = await setup(env);
		const body = task();
		await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: body });
		// The delete commits after the create's retry started but before it writes.
		const originalPrepare = env.DB.prepare.bind(env.DB);
		let injected = false;
		env.DB.prepare = ((sql: string) => {
			if (!injected && sql.includes('INSERT INTO tasks')) {
				injected = true;
				env.DB.db
					.exec(`INSERT INTO deleted_task_ids VALUES ('${body.taskId}', 'x', '${new Date().toISOString()}');
                        DELETE FROM tasks;`);
			}
			return originalPrepare(sql);
		}) as typeof env.DB.prepare;
		const res = await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: body });
		env.DB.prepare = originalPrepare;
		expect(res.status).toBe(410);
		expect(env.DB.rows('tasks')).toHaveLength(0);
	});

	it('a delete based on an old revision is stale', async () => {
		const env = createEnv();
		const { playerToken } = await setup(env);
		const t = (await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: task() })).json.task;
		await api(env, 'POST', `/v1/me/tasks/${t.taskId}/done`, { token: playerToken, json: { revision: 1 } });
		const res = await api(env, 'DELETE', `/v1/me/tasks/${t.taskId}`, {
			token: playerToken,
			json: { revision: 1 },
		});
		expect(res.status).toBe(409);
		expect(env.DB.rows('tasks')).toHaveLength(1);
	});
});

describe('unlinking', () => {
	it("ends a Caretaker's access at once: list, retry, change and delete, with no task content in refusals", async () => {
		const env = createEnv();
		const { playerId, caretakerToken } = await setup(env);
		const body = task({ text: 'private words' });
		await api(env, 'POST', `/v1/caretaker/players/${playerId}/tasks`, { token: caretakerToken, json: body });
		const caretakerCookie = await sessionCookie(env, 'c', 'caretaker');
		await api(env, 'DELETE', `/v1/caretaker/players/${playerId}`, { cookie: caretakerCookie });

		const base = `/v1/caretaker/players/${playerId}/tasks`;
		const refusals = [
			await api(env, 'GET', `${base}?status=open`, { token: caretakerToken }),
			await api(env, 'POST', base, { token: caretakerToken, json: body }),
			await api(env, 'POST', `${base}/${body.taskId}/done`, { token: caretakerToken, json: { revision: 1 } }),
			await api(env, 'DELETE', `${base}/${body.taskId}`, { token: caretakerToken, json: { revision: 1 } }),
		];
		for (const r of refusals) {
			expect(r.status).toBe(404);
			expect(JSON.stringify(r.json)).not.toContain('private words');
		}
		const across = await api(env, 'GET', '/v1/caretaker/tasks?status=open', { token: caretakerToken });
		expect(across.json.tasks).toEqual([]);
		// The Player keeps it.
		expect(env.DB.rows('tasks')).toHaveLength(1);
	});

	it("a Caretaker's deleted account keeps the Player's tasks and clears the attribution", async () => {
		const env = createEnv();
		const { playerId, caretakerId, caretakerToken } = await setup(env);
		await api(env, 'POST', `/v1/caretaker/players/${playerId}/tasks`, {
			token: caretakerToken,
			json: task(),
		});
		env.DB.db.exec(`
      DELETE FROM caretaker_player_requests; DELETE FROM caretaker_player_bindings;
      DELETE FROM account_identities WHERE account_id = '${caretakerId}';
      DELETE FROM caretakers WHERE caretaker_id = '${caretakerId}';
      DELETE FROM accounts WHERE account_id = '${caretakerId}';
    `);
		const rows = env.DB.rows<{ created_by_account_id: string | null; created_by_role: string }>('tasks');
		expect(rows).toEqual([
			expect.objectContaining({ created_by_account_id: null, created_by_role: 'caretaker' }),
		]);
	});
});

describe('lists', () => {
	it("a Caretaker's list covers all their linked Players, with names, and only them", async () => {
		const env = createEnv();
		const { playerId, playerToken, caretakerToken } = await setup(env);
		const p2 = await signUp(env, 'p2', 'player', { email: 'p2@example.com' });
		await link(env, 'c', 'p2', 'p2@example.com');
		env.DB.db.prepare(`UPDATE players SET display_name = 'Pat' WHERE player_id = ?`).run(p2);
		await signUp(env, 's', 'player');
		await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: task() });
		await api(env, 'POST', '/v1/me/tasks', { token: await firebaseToken('p2'), json: task() });
		await api(env, 'POST', '/v1/me/tasks', { token: await firebaseToken('s'), json: task() });
		const res = await api(env, 'GET', '/v1/caretaker/tasks?status=open', { token: caretakerToken });
		expect(res.json.tasks.map((t: { playerId: string }) => t.playerId).sort()).toEqual([playerId, p2].sort());
		const names = Object.fromEntries(
			res.json.tasks.map((t: { playerId: string; playerDisplayName: string | null }) => [
				t.playerId,
				t.playerDisplayName,
			]),
		);
		expect(names).toEqual({ [playerId]: null, [p2]: 'Pat' });
	});

	it('pages newest first without gaps or repeats, even with identical timestamps', async () => {
		const env = createEnv();
		at(T0);
		const { playerToken } = await setup(env);
		const ids: string[] = [];
		for (let i = 0; i < 7; i++) {
			const body = task();
			ids.push(body.taskId);
			await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: body });
		}
		const seen: string[] = [];
		let cursor: string | null = null;
		do {
			const q: string = `/v1/me/tasks?status=open&limit=3${cursor ? `&cursor=${cursor}` : ''}`;
			const pageRes = await api(env, 'GET', q, { token: playerToken });
			seen.push(...pageRes.json.tasks.map((t: { taskId: string }) => t.taskId));
			cursor = pageRes.json.nextCursor;
		} while (cursor);
		expect(seen).toEqual([...ids].sort().reverse());
	});

	it("a cursor from one list can't be used on another", async () => {
		const env = createEnv();
		const { playerToken } = await setup(env);
		for (let i = 0; i < 3; i++) await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: task() });
		const cursor = (await api(env, 'GET', '/v1/me/tasks?status=open&limit=1', { token: playerToken })).json
			.nextCursor;
		expect(
			(await api(env, 'GET', `/v1/me/tasks?status=done&cursor=${cursor}`, { token: playerToken })).status,
		).toBe(400);
		expect(
			(await api(env, 'GET', '/v1/me/tasks?status=open&cursor=nonsense', { token: playerToken })).status,
		).toBe(400);
	});

	it('requires a status, and a limit of 1-100', async () => {
		const env = createEnv();
		const { playerToken } = await setup(env);
		expect((await api(env, 'GET', '/v1/me/tasks', { token: playerToken })).status).toBe(400);
		expect((await api(env, 'GET', '/v1/me/tasks?status=open&limit=101', { token: playerToken })).status).toBe(
			400,
		);
	});

	it('done tasks expire after 30 days; open tasks never do', async () => {
		const env = createEnv();
		at(T0);
		const { playerToken } = await setup(env);
		const open = (await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: task() })).json.task;
		const done = (await api(env, 'POST', '/v1/me/tasks', { token: playerToken, json: task() })).json.task;
		await api(env, 'POST', `/v1/me/tasks/${done.taskId}/done`, { token: playerToken, json: { revision: 1 } });
		// Tokens last an hour, so each jump in time signs in again.
		at(T0 + 29 * DAY);
		let token = await firebaseToken('p');
		expect((await api(env, 'GET', '/v1/me/tasks?status=done', { token })).json.tasks).toHaveLength(1);
		at(T0 + 31 * DAY);
		token = await firebaseToken('p');
		expect((await api(env, 'GET', '/v1/me/tasks?status=done', { token })).json.tasks).toEqual([]);
		expect(
			(await api(env, 'GET', '/v1/me/tasks?status=open', { token })).json.tasks.map(
				(t: { taskId: string }) => t.taskId,
			),
		).toEqual([open.taskId]);
		expect(env.DB.rows('tasks')).toHaveLength(1);
	});
});
