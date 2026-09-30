/*
  Account deletion, on real SQLite with Firebase and email faked: asking for
  it (fresh sign-in, confirm, repeats); access ending at once for every kind
  of credential; the cleanup steps, their retries and claims; writes still
  in flight; old sign-ins; what a Caretaker's deletion removes; that
  nothing of the account is left anywhere, and nothing of anyone else is
  touched; receipts; and the stuck-deletion alert.
*/
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { putSave } from '../src/r2';
import { setAvatarPhoto } from '../src/avatars';
import {
	DELETE_CONFIRMATION,
	OPERATOR_EMAIL,
	runDeletion,
	runDeletions,
	FINAL_SWEEP_DELAY_MS,
	type DeletionDeps,
} from '../src/deletion';
import { resetGoogleTokenCache } from '../src/firebaseAdmin';
import { validatePlayerSave } from '../src/validate';
import {
	api,
	avatarFixture,
	createEnv,
	firebaseToken,
	mockGoogleAuthDeps,
	sampleSave,
	sampleSession,
	sessionCookie,
	signUp,
} from './helpers';

type TestEnv = ReturnType<typeof createEnv>;

beforeEach(() => resetGoogleTokenCache());
afterEach(() => vi.useRealTimers());

const T0 = Date.parse('2026-10-01T12:00:00.000Z');
const MIN = 60 * 1000;
const HOUR = 60 * MIN;
const DAY = 24 * HOUR;
const at = (ms: number) => {
	vi.useFakeTimers({ toFake: ['Date'] });
	vi.setSystemTime(ms);
};

/** Fakes Google OAuth and Identity Toolkit accounts:delete. */
function fakeFirebase(reply: (uid: string) => number = () => 200) {
	const deleted: { localId: string; targetProjectId: string }[] = [];
	const deps: DeletionDeps = {
		fetchImpl: (async (input: RequestInfo | URL, init?: RequestInit) => {
			const url = String(input);
			if (url.startsWith('https://oauth2.googleapis.com/token')) {
				return Response.json({ access_token: 'oauth', expires_in: 3600 });
			}
			if (url.endsWith('/accounts:delete')) {
				const body = JSON.parse(String(init?.body));
				const status = reply(body.localId);
				if (status === 200) deleted.push(body);
				return status === 200
					? Response.json({})
					: new Response(
							JSON.stringify({ error: { message: status === 400 ? 'USER_NOT_FOUND' : 'DENIED' } }),
							{
								status,
							},
						);
			}
			throw new Error(`unexpected fetch ${url}`);
		}) as typeof fetch,
	};
	return { deps, deleted };
}

/** A token from a sign-in `ageSec` seconds ago. */
async function freshToken(uid: string, ageSec = 10, extra: Record<string, unknown> = {}) {
	return firebaseToken(uid, { extra: { auth_time: Math.floor(Date.now() / 1000) - ageSec, ...extra } });
}

async function askToDelete(env: TestEnv, uid: string, deps: DeletionDeps = fakeFirebase().deps) {
	return api(env, 'DELETE', '/v1/account', {
		token: await freshToken(uid),
		json: { confirm: DELETE_CONFIRMATION },
		googleAuthDeps: deps,
	});
}

async function link(env: TestEnv, caretakerUid: string, playerUid: string, email: string) {
	const req = await api(env, 'POST', '/v1/caretaker/player-requests', {
		token: await firebaseToken(caretakerUid),
		json: { email },
		googleAuthDeps: mockGoogleAuthDeps({ [email]: playerUid }),
	});
	await api(env, 'POST', `/v1/me/caretaker-requests/${req.json.requestId}/approve`, {
		token: await firebaseToken(playerUid, { email }),
	});
}

async function headset(env: TestEnv, approverUid: string, who: 'me' | 'caretaker') {
	const code = (await api(env, 'POST', '/v1/device/authorizations', { json: { deviceName: 'Quest' } })).json;
	await api(env, 'POST', `/v1/${who}/device-authorizations/${code.userCode}/approve`, {
		token: await firebaseToken(approverUid),
	});
	return (await api(env, 'POST', '/v1/device/token', { json: { deviceCode: code.deviceCode } })).json
		.deviceCredential as string;
}

async function accessToken(env: TestEnv, credential: string, playerId: string) {
	return api(env, 'POST', '/v1/device/session', { token: credential, json: { playerId } });
}

/**
 * Player "p" (history, a save, a photo, a headset, a task) linked to
 * Caretaker "c" (a photo, a headset, a task set for p, a push
 * registration), and an unrelated Player "q" also linked to "c".
 */
async function world(env: TestEnv) {
	const playerId = await signUp(env, 'p', 'player', { email: 'p@example.com' });
	const caretakerId = await signUp(env, 'c', 'caretaker');
	const otherId = await signUp(env, 'q', 'player', { email: 'q@example.com' });
	await link(env, 'c', 'p', 'p@example.com');
	await link(env, 'c', 'q', 'q@example.com');
	const player = await firebaseToken('p');
	const caretaker = await firebaseToken('c');

	await api(env, 'POST', '/v1/sync', {
		token: player,
		json: {
			playerId,
			save: sampleSave(playerId, '2026-10-01T11:00:00.000Z'),
			sessions: [sampleSession(playerId, 's-1', true)],
			events: [],
		},
	});
	for (const [token, path] of [
		[player, '/v1/me/avatar'],
		[caretaker, '/v1/caretaker/avatar'],
	] as const) {
		await api(env, 'PUT', path, {
			token,
			headers: { 'Content-Type': 'image/jpeg' },
			body: avatarFixture('photo-256.jpg'),
		});
	}
	await api(env, 'POST', '/v1/me/tasks', {
		token: player,
		json: { taskId: '00000000-0000-4000-8000-000000000001', category: 'other', text: 'Help' },
	});
	await api(env, 'POST', `/v1/caretaker/players/${playerId}/tasks`, {
		token: caretaker,
		json: { taskId: '00000000-0000-4000-8000-000000000002', category: 'other', text: 'Stretch' },
	});
	await api(env, 'POST', `/v1/caretaker/players/${otherId}/tasks`, {
		token: caretaker,
		json: { taskId: '00000000-0000-4000-8000-000000000003', category: 'other', text: 'Drink water' },
	});
	await api(env, 'POST', '/v1/me/tasks', {
		token: await firebaseToken('q'),
		json: { taskId: '00000000-0000-4000-8000-000000000004', category: 'other', text: 'Snack' },
	});
	await api(env, 'PUT', '/v1/caretaker/push-registration', {
		token: caretaker,
		json: {
			installationId: '00000000-0000-4000-8000-00000000aaaa',
			fcmToken: 'fcm-c',
			platform: 'ios',
			sequence: 1,
		},
	});
	const playerHeadset = await headset(env, 'p', 'me');
	const caretakerHeadset = await headset(env, 'c', 'caretaker');
	return { playerId, caretakerId, otherId, player, caretaker, playerHeadset, caretakerHeadset };
}

/** Every column of every table holding `id`, except the deletion's own records. */
function traces(env: TestEnv, id: string): string[] {
	const own = new Set(['account_deletions', 'account_deletion_receipts', 'deleted_identities']);
	const tables = env.DB.db
		.prepare(`SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'`)
		.all() as { name: string }[];
	const found: string[] = [];
	for (const { name } of tables) {
		if (own.has(name)) continue;
		for (const row of env.DB.rows<Record<string, unknown>>(name)) {
			for (const [column, value] of Object.entries(row)) {
				if (typeof value === 'string' && value.includes(id)) found.push(`${name}.${column}`);
			}
		}
	}
	return found;
}

/** Runs the cron a minute later: the background sweep, and any retries. */
async function finish(env: TestEnv, deps: DeletionDeps = fakeFirebase().deps) {
	at(Date.now() + FINAL_SWEEP_DELAY_MS);
	await runDeletions(env, deps);
}

describe('asking for deletion', () => {
	it('needs a sign-in from the last five minutes', async () => {
		at(T0);
		const env = createEnv();
		await signUp(env, 'p', 'player');
		const send = (token: string) =>
			api(env, 'DELETE', '/v1/account', { token, json: { confirm: DELETE_CONFIRMATION } });

		for (const token of [
			await freshToken('p', 6 * 60),
			await firebaseToken('p'),
			await freshToken('p', -5 * 60),
		]) {
			const res = await send(token);
			expect([res.status, res.json.error]).toEqual([401, 'recent_sign_in_required']);
		}
		expect(env.DB.rows('account_deletions')).toEqual([]);
	});

	it('needs the confirm value, and never a cookie or a headset', async () => {
		at(T0);
		const env = createEnv();
		const playerId = await signUp(env, 'p', 'player');
		for (const json of [{}, { confirm: 'yes' }]) {
			const res = await api(env, 'DELETE', '/v1/account', { token: await freshToken('p'), json });
			expect(res.status).toBe(400);
		}
		const cookie = await sessionCookie(env, 'p', 'player');
		expect(
			(await api(env, 'DELETE', '/v1/account', { cookie, json: { confirm: DELETE_CONFIRMATION } })).status,
		).toBe(401);
		const credential = await headset(env, 'p', 'me');
		const token = (await accessToken(env, credential, playerId)).json.accessToken;
		for (const t of [credential, token]) {
			const res = await api(env, 'DELETE', '/v1/account', {
				token: t,
				json: { confirm: DELETE_CONFIRMATION },
			});
			expect(res.status).toBe(403);
		}
		expect(env.DB.rows('account_deletions')).toEqual([]);
	});

	it('deletes everything straight away and answers 200 deleted, with a receipt', async () => {
		at(T0);
		const env = createEnv();
		const playerId = await signUp(env, 'p', 'player');
		const res = await askToDelete(env, 'p');
		expect(res.status).toBe(200);
		expect(res.json.status).toBe('deleted');
		expect(res.json.receipt).toMatch(/^[0-9a-f]{64}$/);
		expect((await api(env, 'GET', `/v1/account-deletions/${res.json.receipt}`)).json).toEqual({
			status: 'deleted',
		});
		expect(traces(env, playerId)).toEqual([]);
	});

	it('answers 202 deleting when a step fails, and a repeat keeps the same cleanup', async () => {
		at(T0);
		const env = createEnv();
		const playerId = await signUp(env, 'p', 'player');
		const firebaseDown = fakeFirebase(() => 500).deps;
		const first = await askToDelete(env, 'p', firebaseDown);
		expect(first.status).toBe(202);
		expect(first.json.status).toBe('deleting');
		expect(first.json.receipt).toMatch(/^[0-9a-f]{64}$/);

		env.DB.db
			.prepare(`UPDATE account_deletions SET claim_token = 'held', claim_expires_at = ?, attempts = 3`)
			.run(new Date(T0 + HOUR).toISOString());
		const again = await askToDelete(env, 'p', firebaseDown);
		expect(again.status).toBe(202);
		expect(again.json.receipt).not.toBe(first.json.receipt);
		expect(env.DB.rows('account_deletions')).toMatchObject([
			{ account_id: playerId, claim_token: 'held', attempts: 3 },
		]);
		for (const receipt of [first.json.receipt, again.json.receipt]) {
			expect((await api(env, 'GET', `/v1/account-deletions/${receipt}`)).json).toEqual({
				status: 'deleting',
			});
		}
	});

	it('a sign-in whose sign-up never finished: the Firebase user is deleted at once', async () => {
		at(T0);
		const env = createEnv();
		const firebase = fakeFirebase();
		const res = await askToDelete(env, 'never-signed-up', firebase.deps);
		expect(res.status).toBe(200);
		expect(res.json).toEqual({ status: 'deleted' });
		expect(firebase.deleted).toEqual([{ localId: 'never-signed-up', targetProjectId: 'ability-foundry' }]);
	});

	it('an unknown receipt is 404', async () => {
		const env = createEnv();
		expect((await api(env, 'GET', `/v1/account-deletions/${'a'.repeat(64)}`)).status).toBe(404);
		expect((await api(env, 'GET', '/v1/account-deletions/short')).status).toBe(404);
	});
});

describe('access ends at once', () => {
	it('every credential of the Player stops working, and linked people lose access', async () => {
		at(T0);
		const env = createEnv();
		const w = await world(env);
		const cookie = await sessionCookie(env, 'p', 'player', { email: 'p@example.com' });
		const token = (await accessToken(env, w.playerHeadset, w.playerId)).json.accessToken;
		const viaCaretaker = (await accessToken(env, w.caretakerHeadset, w.playerId)).json.accessToken;
		const photo = (await api(env, 'GET', '/v1/account', { token: w.player })).json.avatar.url;

		expect((await askToDelete(env, 'p')).status).toBe(200);

		const account = await api(env, 'GET', '/v1/account', { token: w.player });
		expect([account.status, account.json.error]).toEqual([410, 'account_deleted']);
		expect((await api(env, 'GET', '/v1/me/save', { token: w.player })).status).toBe(410);
		expect((await api(env, 'GET', '/v1/me/save', { cookie })).status).toBe(401);
		expect((await api(env, 'GET', '/v1/device/players', { token: w.playerHeadset })).status).toBe(401);
		expect((await api(env, 'GET', '/v1/me/save', { token })).status).toBe(401);
		// The Caretaker's headset loses this Player but keeps the other one.
		expect((await api(env, 'GET', '/v1/me/save', { token: viaCaretaker })).status).toBe(403);
		const players = await api(env, 'GET', '/v1/device/players', { token: w.caretakerHeadset });
		expect(players.json.players.map((p: { playerId: string }) => p.playerId)).toEqual([w.otherId]);
		expect((await accessToken(env, w.caretakerHeadset, w.otherId)).status).toBe(200);

		const list = await api(env, 'GET', '/v1/caretaker/players', { token: w.caretaker });
		expect(list.json.players.map((p: { playerId: string }) => p.playerId)).toEqual([w.otherId]);
		expect((await api(env, 'GET', photo, { token: w.caretaker })).status).toBe(404);
		expect(
			(await api(env, 'POST', '/v1/accounts', { token: w.player, json: { role: 'player' } })).status,
		).toBe(410);
	});

	it('a Caretaker: their headsets, links and push registration end; their tasks go; Players keep theirs', async () => {
		at(T0);
		const env = createEnv();
		const w = await world(env);
		expect((await askToDelete(env, 'c')).status).toBe(200);

		expect((await api(env, 'GET', '/v1/device/players', { token: w.caretakerHeadset })).status).toBe(401);
		expect(env.DB.rows('push_registrations')).toEqual([]);
		expect(env.DB.rows('caretaker_player_bindings')).toEqual([]);
		const tasks = env.DB.rows<{ task_id: string }>('tasks')
			.map((t) => t.task_id)
			.sort();
		expect(tasks).toEqual(['00000000-0000-4000-8000-000000000001', '00000000-0000-4000-8000-000000000004']);
		// The Player still has everything else.
		expect((await api(env, 'GET', '/v1/me/save', { token: w.player })).status).toBe(200);
		expect((await api(env, 'GET', '/v1/device/players', { token: w.playerHeadset })).status).toBe(200);
	});

	it('removes pending jobs about the account and deliveries to it, even under another account’s job', async () => {
		at(T0);
		const env = createEnv();
		const w = await world(env);
		const jobs = env.DB.rows<{ job_id: string; kind: string; account_id: string }>('outbox');
		expect(jobs.filter((j) => j.account_id === w.caretakerId).map((j) => j.kind)).toEqual(['welcome_email']);
		const playerJob = jobs.find((j) => j.kind === 'task_created' && j.account_id === w.playerId)!;
		env.DB.db
			.prepare(
				`INSERT INTO outbox_deliveries (job_id, installation_id, recipient_account_id, token_version) VALUES (?, ?, ?, 1)`,
			)
			.run(playerJob.job_id, '00000000-0000-4000-8000-00000000aaaa', w.caretakerId);

		await askToDelete(env, 'c');
		expect(env.DB.rows<{ account_id: string }>('outbox').map((j) => j.account_id)).not.toContain(
			w.caretakerId,
		);
		expect(env.DB.rows('outbox_deliveries')).toEqual([]);
		expect(env.DB.rows<{ job_id: string }>('outbox').map((j) => j.job_id)).toContain(playerJob.job_id);
	});
});

describe('the cleanup', () => {
	it('removes everything of the account at once, sweeps again in the background, and touches nobody else', async () => {
		at(T0);
		const env = createEnv();
		const w = await world(env);
		env.AVATARS.put(`avatars/${w.playerId}/left-behind`, 'x');
		const otherSave = env.SAVES.keys().filter((k) => !k.includes(w.playerId));
		const firebase = fakeFirebase();
		const res = await askToDelete(env, 'p', firebase.deps);
		expect(res.json.status).toBe('deleted');

		const [row] = env.DB.rows<Record<string, string | null>>('account_deletions');
		for (const step of ['firebase_done_at', 'storage_done_at', 'data_done_at', 'completed_at']) {
			expect(row[step]).toBe(new Date(T0).toISOString());
		}
		expect(row.final_sweep_done_at).toBeNull();
		expect(firebase.deleted).toEqual([{ localId: 'p', targetProjectId: 'ability-foundry' }]);
		expect(traces(env, w.playerId)).toEqual([]);
		expect(
			env.SAVES.keys()
				.concat(env.AVATARS.keys())
				.filter((k) => k.includes(w.playerId)),
		).toEqual([]);

		// An upload that finished late and failed to remove itself is caught
		// by the background sweep; the answer never changes.
		env.AVATARS.put(`avatars/${w.playerId}/late`, 'x');
		await runDeletions(env, firebase.deps);
		expect(env.AVATARS.keys().filter((k) => k.includes(w.playerId))).toHaveLength(1);
		await finish(env, firebase.deps);
		expect(env.AVATARS.keys().filter((k) => k.includes(w.playerId))).toEqual([]);
		expect(
			env.DB.rows<{ final_sweep_done_at: string | null }>('account_deletions')[0].final_sweep_done_at,
		).not.toBeNull();
		expect((await api(env, 'GET', `/v1/account-deletions/${res.json.receipt}`)).json.status).toBe('deleted');

		// Everyone else is untouched.
		expect(env.SAVES.keys()).toEqual(otherSave);
		expect(env.AVATARS.keys().filter((k) => k.includes(w.caretakerId))).toHaveLength(1);
		expect(
			(await api(env, 'GET', '/v1/caretaker/players', { token: w.caretaker })).json.players,
		).toHaveLength(1);
		expect((await api(env, 'GET', '/v1/device/players', { token: w.caretakerHeadset })).status).toBe(200);
		expect(
			env.DB.rows<{ task_id: string }>('tasks')
				.map((t) => t.task_id)
				.sort(),
		).toEqual(['00000000-0000-4000-8000-000000000003', '00000000-0000-4000-8000-000000000004']);
	});

	it('a Caretaker: nothing left either', async () => {
		at(T0);
		const env = createEnv();
		const w = await world(env);
		await askToDelete(env, 'c');
		await runDeletions(env, fakeFirebase().deps);
		await finish(env);
		expect(traces(env, w.caretakerId)).toEqual([]);
		expect(env.AVATARS.keys().filter((k) => k.includes(w.caretakerId))).toEqual([]);
		const mine = await api(env, 'GET', '/v1/me/tasks?status=open', { token: w.player });
		expect(mine.json).toMatchObject({ tasks: [{ taskId: '00000000-0000-4000-8000-000000000001' }] });
	});

	it('a permanent Firebase failure doesn’t hold back the files and history, and it keeps retrying', async () => {
		at(T0);
		const env = createEnv();
		const w = await world(env);
		let firebaseUp = false;
		const firebase = fakeFirebase(() => (firebaseUp ? 200 : 403));
		await askToDelete(env, 'p', firebase.deps);
		await runDeletions(env, firebase.deps);
		await finish(env, firebase.deps);

		const [row] = env.DB.rows<Record<string, unknown>>('account_deletions');
		expect(row).toMatchObject({
			firebase_done_at: null,
			completed_at: null,
			last_error: 'FIREBASE_DELETE_403',
		});
		expect(row.storage_done_at).not.toBeNull();
		expect(row.data_done_at).not.toBeNull();
		expect(traces(env, w.playerId)).toEqual([]);

		for (let i = 0; i < 8; i++) {
			at(Date.now() + 2 * HOUR);
			await runDeletions(env, firebase.deps);
		}
		expect(env.DB.rows<{ attempts: number }>('account_deletions')[0].attempts).toBeGreaterThan(5);
		firebaseUp = true;
		at(Date.now() + 2 * HOUR);
		await runDeletions(env, firebase.deps);
		expect(env.DB.rows<{ completed_at: string | null }>('account_deletions')[0].completed_at).not.toBeNull();
	});

	it('a storage failure is retried with backoff; a missing Firebase user counts as deleted', async () => {
		at(T0);
		const env = createEnv();
		await world(env);
		const firebase = fakeFirebase(() => 400);
		env.SAVES.failures = 1;
		const res = await askToDelete(env, 'p', firebase.deps);
		expect([res.status, res.json.status]).toEqual([202, 'deleting']);
		const [row] = env.DB.rows<Record<string, string | number | null>>('account_deletions');
		expect(row).toMatchObject({
			last_error: 'STORAGE_FAILED',
			attempts: 1,
			storage_done_at: null,
			data_done_at: null,
		});
		expect(row.firebase_done_at).not.toBeNull();
		expect(Date.parse(String(row.next_attempt_at))).toBeGreaterThan(T0);

		at(T0 + 30 * MIN);
		await runDeletions(env, firebase.deps);
		expect(env.DB.rows<{ completed_at: string | null }>('account_deletions')[0].completed_at).not.toBeNull();
		expect((await api(env, 'GET', `/v1/account-deletions/${res.json.receipt}`)).json.status).toBe('deleted');
	});

	it('a claimed deletion isn’t worked twice; an expired claim is taken over, and the old worker can’t overwrite it', async () => {
		at(T0);
		const env = createEnv();
		const playerId = await signUp(env, 'p', 'player');
		await askToDelete(env, 'p', fakeFirebase(() => 500).deps);
		env.DB.db
			.prepare(
				`UPDATE account_deletions SET claim_token = 'other', claim_expires_at = ?, next_attempt_at = ?`,
			)
			.run(new Date(T0 + MIN).toISOString(), new Date(T0).toISOString());
		expect(await runDeletion(env, playerId, fakeFirebase().deps)).toBe(false);
		expect(
			env.DB.rows<{ firebase_done_at: string | null }>('account_deletions')[0].firebase_done_at,
		).toBeNull();

		at(T0 + 2 * MIN);
		await runDeletion(env, playerId, fakeFirebase().deps);
		const row = env.DB.rows<{ claim_token: string | null; firebase_done_at: string | null }>(
			'account_deletions',
		)[0];
		expect(row.firebase_done_at).not.toBeNull();
		expect(row.claim_token).toBeNull();
	});

	it('a crash in the middle leaves it to be finished next time', async () => {
		at(T0);
		const env = createEnv();
		const w = await world(env);
		await askToDelete(env, 'p', fakeFirebase(() => 500).deps);
		// A worker that took the claim and then stopped.
		env.DB.db
			.prepare(
				`UPDATE account_deletions SET claim_token = 'crashed', claim_expires_at = ?, next_attempt_at = ?`,
			)
			.run(new Date(T0 + 5 * MIN).toISOString(), new Date(T0).toISOString());
		await runDeletions(env, fakeFirebase().deps);
		expect(
			env.DB.rows<{ firebase_done_at: string | null }>('account_deletions')[0].firebase_done_at,
		).toBeNull();
		at(T0 + 10 * MIN);
		await runDeletions(env, fakeFirebase().deps);
		expect(env.DB.rows<{ completed_at: string | null }>('account_deletions')[0].completed_at).not.toBeNull();
		expect(traces(env, w.playerId)).toEqual([]);
	});

	it('emails the operator about a deletion stuck for a day, once a day, with no personal data', async () => {
		at(T0);
		const env = createEnv();
		const sent: { to: string; subject: string; text: string }[] = [];
		env.EMAIL = { send: async (m) => void sent.push(m) };
		const playerId = await signUp(env, 'p', 'player', { email: 'private@example.com' });
		sent.length = 0;
		const firebase = fakeFirebase(() => 500);
		await askToDelete(env, 'p', firebase.deps);
		await runDeletions(env, firebase.deps);
		expect(sent).toEqual([]);

		at(T0 + DAY + MIN);
		await runDeletions(env, firebase.deps);
		expect(sent).toHaveLength(1);
		expect(sent[0].to).toBe(OPERATOR_EMAIL);
		expect(sent[0].text).toContain(playerId);
		expect(sent[0].text).toContain('FIREBASE_DELETE_500');
		expect(sent[0].text).not.toContain('private@example.com');

		at(T0 + DAY + 2 * HOUR);
		await runDeletions(env, firebase.deps);
		expect(sent).toHaveLength(1);
		at(T0 + 2 * DAY + 2 * MIN);
		await runDeletions(env, firebase.deps);
		expect(sent).toHaveLength(2);
	});

	it('completed records and their receipts are removed after 30 days', async () => {
		at(T0);
		const env = createEnv();
		await signUp(env, 'p', 'player');
		const receipt = (await askToDelete(env, 'p')).json.receipt;
		await runDeletions(env, fakeFirebase().deps);
		await finish(env);
		at(T0 + 31 * DAY);
		await runDeletions(env, fakeFirebase().deps);
		expect(env.DB.rows('account_deletions')).toEqual([]);
		expect(env.DB.rows('account_deletion_receipts')).toEqual([]);
		expect((await api(env, 'GET', `/v1/account-deletions/${receipt}`)).status).toBe(404);
	});
});

describe('writes still in flight', () => {
	it('a save or photo stored after revoke removes itself', async () => {
		at(T0);
		const env = createEnv();
		const playerId = await signUp(env, 'p', 'player');
		await askToDelete(env, 'p');
		const save = validatePlayerSave(sampleSave(playerId, '2026-10-01T11:00:00.000Z'));
		await expect(putSave(env, playerId, save)).rejects.toMatchObject({ code: 'account_deleted' });
		await expect(
			setAvatarPhoto(env, playerId, avatarFixture('photo-256.jpg'), 'image/jpeg'),
		).rejects.toMatchObject({
			code: 'account_deleted',
		});
		expect(env.SAVES.keys()).toEqual([]);
		expect(env.AVATARS.keys()).toEqual([]);
	});

	it('a row inserted after the data step fails its foreign keys', async () => {
		at(T0);
		const env = createEnv();
		const playerId = await signUp(env, 'p', 'player');
		await askToDelete(env, 'p');
		await runDeletions(env, fakeFirebase().deps);
		await finish(env);
		expect(() =>
			env.DB.db
				.prepare(
					`INSERT INTO sessions (session_id, player_id, game, platform, started_at, received_at, updated_at)
           VALUES ('s', ?, 'monster_mash', 'vr', ?, ?, ?)`,
				)
				.run(playerId, 'x', 'x', 'x'),
		).toThrow(/FOREIGN KEY/);
	});

	it('a headset approved before revoke can’t collect its credential after', async () => {
		at(T0);
		const env = createEnv();
		await signUp(env, 'p', 'player');
		const code = (await api(env, 'POST', '/v1/device/authorizations', { json: { deviceName: 'Quest' } }))
			.json;
		await api(env, 'POST', `/v1/me/device-authorizations/${code.userCode}/approve`, {
			token: await firebaseToken('p'),
		});
		await askToDelete(env, 'p');
		const res = await api(env, 'POST', '/v1/device/token', { json: { deviceCode: code.deviceCode } });
		expect(res.status).toBe(400);
		expect(['access_denied', 'invalid_grant']).toContain(res.json.error);
		expect(env.DB.rows('devices')).toEqual([]);
	});

	it('a link request can’t be approved while either side is being deleted', async () => {
		at(T0);
		const env = createEnv();
		await signUp(env, 'p', 'player', { email: 'p@example.com' });
		const caretakerId = await signUp(env, 'c', 'caretaker');
		const req = await api(env, 'POST', '/v1/caretaker/player-requests', {
			token: await firebaseToken('c'),
			json: { email: 'p@example.com' },
			googleAuthDeps: mockGoogleAuthDeps({ 'p@example.com': 'p' }),
		});
		// As if the Caretaker's deletion landed between the Player's read and write.
		env.DB.db.prepare(`UPDATE accounts SET deleted_at = ? WHERE account_id = ?`).run('x', caretakerId);
		const res = await api(env, 'POST', `/v1/me/caretaker-requests/${req.json.requestId}/approve`, {
			token: await firebaseToken('p', { email: 'p@example.com' }),
		});
		expect(res.status).toBe(400);
		expect(env.DB.rows('caretaker_player_bindings')).toEqual([]);
	});
});

describe('signing up again', () => {
	it('the deleted sign-in is refused while deleting, after cleanup, and until its tokens have expired', async () => {
		at(T0);
		const env = createEnv();
		await signUp(env, 'p', 'player');
		const oldToken = await firebaseToken('p');
		await askToDelete(env, 'p');
		const signUpWith = (token: string) =>
			api(env, 'POST', '/v1/accounts', { token, json: { role: 'player' } });
		expect((await signUpWith(oldToken)).status).toBe(410);

		await runDeletions(env, fakeFirebase().deps);
		await finish(env);
		expect(env.DB.rows('account_identities')).toEqual([]);
		expect((await signUpWith(oldToken)).status).toBe(410);

		at(Date.now() + 2 * HOUR + MIN);
		await runDeletions(env, fakeFirebase().deps);
		expect(env.DB.rows('deleted_identities')).toEqual([]);
		expect((await signUpWith(await firebaseToken('p'))).status).toBe(201);
	});

	it('the same email under a new sign-in is a new, unrelated account, even mid-deletion', async () => {
		at(T0);
		const env = createEnv();
		const oldId = await signUp(env, 'p', 'player', { email: 'p@example.com' });
		await askToDelete(env, 'p');
		const newId = await signUp(env, 'p-new', 'player', { email: 'p@example.com' });
		expect(newId).not.toBe(oldId);
		await runDeletions(env, fakeFirebase().deps);
		await finish(env);
		expect(
			(
				await api(env, 'GET', '/v1/account', {
					token: await firebaseToken('p-new', { email: 'p@example.com' }),
				})
			).json.accountId,
		).toBe(newId);
	});
});
