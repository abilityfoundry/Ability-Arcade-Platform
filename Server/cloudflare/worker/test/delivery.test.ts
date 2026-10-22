/*
  Delivery, on real SQLite with FCM, Google OAuth and email faked: one job
  per event, stored with the event; recipients re-checked before sending;
  per-phone outcomes; FCM errors sorted correctly; claims that can't be
  double-worked; absolute expiry; registrations; the welcome email.
*/
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { claimJob, runDue, type DeliveryDeps } from '../src/delivery';
import { resetGoogleTokenCache } from '../src/firebaseAdmin';
import { api, createEnv, firebaseToken, mockGoogleAuthDeps, sessionCookie, signUp } from './helpers';

type TestEnv = ReturnType<typeof createEnv>;

beforeEach(() => resetGoogleTokenCache());
afterEach(() => vi.useRealTimers());

let n = 0;
const newId = () => `00000000-0000-4000-8000-${String(++n).padStart(12, '0')}`;
const T0 = Date.parse('2026-10-01T12:00:00.000Z');
const at = (ms: number) => {
	vi.useFakeTimers({ toFake: ['Date'] });
	vi.setSystemTime(ms);
};

type FcmReply = { status: number; body?: unknown; headers?: Record<string, string> };

/** Fakes Google OAuth and FCM. `reply` decides each FCM answer per token. */
function fakeGoogle(
	reply: (fcmToken: string) => FcmReply | Promise<FcmReply> = () => ({ status: 200, body: { name: 'm' } }),
) {
	const sent: { token: string; body: any }[] = [];
	let oauthCalls = 0;
	const deps: DeliveryDeps = {
		random: () => 0.5,
		fetchImpl: (async (input: RequestInfo | URL, init?: RequestInit) => {
			const url = String(input);
			if (url.startsWith('https://oauth2.googleapis.com/token')) {
				oauthCalls++;
				return Response.json({ access_token: `oauth-${oauthCalls}`, expires_in: 3600 });
			}
			if (url.includes('fcm.googleapis.com')) {
				const body = JSON.parse(String(init?.body));
				sent.push({ token: body.message.token, body });
				const r = await reply(body.message.token);
				return new Response(r.body === undefined ? '{}' : JSON.stringify(r.body), {
					status: r.status,
					headers: { 'content-type': 'application/json', ...r.headers },
				});
			}
			throw new Error(`unexpected fetch ${url}`);
		}) as typeof fetch,
	};
	return { deps, sent, oauthCalls: () => oauthCalls };
}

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

async function register(env: TestEnv, uid: string, fcmToken: string, installationId = newId(), sequence = 1) {
	const res = await api(env, 'PUT', '/v1/caretaker/push-registration', {
		token: await firebaseToken(uid),
		json: { installationId, fcmToken, platform: 'android', sequence },
	});
	expect(res.status).toBe(200);
	return installationId;
}

/** Caretaker "c" linked to Player "p" (display name "sam"), with one phone. */
async function setup(env: TestEnv) {
	const caretakerId = await signUp(env, 'c', 'caretaker');
	const playerId = await signUp(env, 'p', 'player', { email: 'sam@example.com' });
	await link(env, 'c', 'p', 'sam@example.com');
	const installationId = await register(env, 'c', 'tok-1');
	return { caretakerId, playerId, installationId };
}

async function playerTask(env: TestEnv, taskId = newId(), text = "I'm thirsty") {
	const res = await api(env, 'POST', '/v1/me/tasks', {
		token: await firebaseToken('p', { email: 'sam@example.com' }),
		json: { taskId, category: 'personal_care', text },
	});
	return { res, taskId };
}

const jobs = (env: TestEnv) => env.DB.rows<any>('outbox');
const deliveries = (env: TestEnv) => env.DB.rows<any>('outbox_deliveries');

describe('jobs are made with the event, once', () => {
	it("a Player's new task makes one push job; its retry makes none", async () => {
		const env = createEnv();
		await setup(env);
		const { taskId } = await playerTask(env);
		await playerTask(env, taskId);
		expect(jobs(env).filter((j) => j.kind === 'task_created')).toEqual([
			expect.objectContaining({ subject_id: taskId, status: 'pending' }),
		]);
	});

	it('the same task sent twice at once still makes one job', async () => {
		const env = createEnv();
		await setup(env);
		const taskId = newId();
		await Promise.all([playerTask(env, taskId), playerTask(env, taskId)]);
		expect(jobs(env).filter((j) => j.kind === 'task_created')).toHaveLength(1);
	});

	it('a task a Caretaker sets makes no push job', async () => {
		const env = createEnv();
		const { playerId } = await setup(env);
		await api(env, 'POST', `/v1/caretaker/players/${playerId}/tasks`, {
			token: await firebaseToken('c'),
			json: { taskId: newId(), category: 'other', text: 'Stretch' },
		});
		expect(jobs(env).filter((j) => j.kind === 'task_created')).toHaveLength(0);
	});

	it('a new account makes one welcome job; repeating sign-up makes none', async () => {
		const env = createEnv();
		const accountId = await signUp(env, 'x', 'player');
		await api(env, 'POST', '/v1/accounts', { token: await firebaseToken('x'), json: { role: 'player' } });
		expect(jobs(env)).toEqual([expect.objectContaining({ kind: 'welcome_email', subject_id: accountId })]);
	});

	it("if the job can't be stored, the task isn't either", async () => {
		const env = createEnv();
		await setup(env);
		env.DB.db.exec(
			`CREATE TRIGGER no_outbox BEFORE INSERT ON outbox BEGIN SELECT RAISE(ABORT, 'full'); END;`,
		);
		const { res } = await playerTask(env);
		expect(res.status).toBe(500);
		expect(env.DB.rows('tasks')).toHaveLength(0);
	});
});

describe('sending a push', () => {
	it('sends a visible notification that names the Player but not the request, with IDs-only data', async () => {
		const env = createEnv();
		const { playerId } = await setup(env);
		env.DB.db.prepare(`UPDATE players SET display_name = 'Sam' WHERE player_id = ?`).run(playerId);
		at(T0);
		const { taskId } = await playerTask(env, newId(), 'Private personal care words');
		const google = fakeGoogle();
		await runDue(env, google.deps);

		expect(google.sent).toHaveLength(1);
		const { message } = google.sent[0].body;
		expect(message.token).toBe('tok-1');
		expect(message.notification).toEqual({
			title: 'Sam sent a request',
			body: 'Open Ability Arcade to see it.',
		});
		expect(message.data).toEqual({ kind: 'task_created', taskId, playerId });
		expect(message.android).toMatchObject({
			priority: 'HIGH',
			ttl: '3600s',
			notification: { tag: `player-${playerId}`, channel_id: 'requests' },
		});
		expect(message.apns.headers).toMatchObject({
			'apns-push-type': 'alert',
			'apns-priority': '10',
			'apns-expiration': String(Math.floor((T0 + 3600_000) / 1000)),
			'apns-collapse-id': `player-${playerId}`,
		});
		expect(JSON.stringify(google.sent)).not.toContain('Private personal care words');
		expect(jobs(env).find((j) => j.kind === 'task_created')).toMatchObject({ status: 'done' });
	});

	it("says 'A player' when the Player hasn't set a name, never their email", async () => {
		const env = createEnv();
		await setup(env);
		at(T0);
		await playerTask(env);
		const google = fakeGoogle();
		await runDue(env, google.deps);
		expect(google.sent[0].body.message.notification.title).toBe('A player sent a request');
	});

	it('sends to every phone of every linked Caretaker, and only them', async () => {
		const env = createEnv();
		await setup(env);
		await register(env, 'c', 'tok-2');
		await signUp(env, 'c2', 'caretaker');
		await register(env, 'c2', 'tok-stranger');
		await playerTask(env);
		const google = fakeGoogle();
		await runDue(env, google.deps);
		expect(google.sent.map((s) => s.token).sort()).toEqual(['tok-1', 'tok-2']);
	});

	it('no registered phones: the job is done with nothing sent', async () => {
		const env = createEnv();
		await signUp(env, 'c', 'caretaker');
		await signUp(env, 'p', 'player', { email: 'sam@example.com' });
		await link(env, 'c', 'p', 'sam@example.com');
		await playerTask(env);
		const google = fakeGoogle();
		await runDue(env, google.deps);
		expect(google.sent).toHaveLength(0);
		expect(jobs(env).find((j) => j.kind === 'task_created')).toMatchObject({ status: 'done' });
	});

	it('a Caretaker unlinked before delivery gets nothing', async () => {
		const env = createEnv();
		const { playerId } = await setup(env);
		await playerTask(env);
		await api(env, 'DELETE', `/v1/caretaker/players/${playerId}`, {
			cookie: await sessionCookie(env, 'c', 'caretaker'),
		});
		const google = fakeGoogle();
		await runDue(env, google.deps);
		expect(google.sent).toHaveLength(0);
	});

	it('a task done before delivery is dropped', async () => {
		const env = createEnv();
		const { playerId } = await setup(env);
		const { taskId } = await playerTask(env);
		await api(env, 'POST', `/v1/caretaker/players/${playerId}/tasks/${taskId}/done`, {
			token: await firebaseToken('c'),
			json: { revision: 1 },
		});
		const google = fakeGoogle();
		await runDue(env, google.deps);
		expect(google.sent).toHaveLength(0);
		expect(jobs(env).find((j) => j.kind === 'task_created')).toMatchObject({
			status: 'dropped',
			last_error: 'TASK_CLOSED',
		});
	});

	it("nothing is sent after the hour is up, and a retry's TTL is what's left of it", async () => {
		const env = createEnv();
		await setup(env);
		at(T0);
		await playerTask(env);
		const google = fakeGoogle(() => ({ status: 503 }));
		await runDue(env, google.deps, T0);
		at(T0 + 20 * 60_000);
		const ok = fakeGoogle();
		await runDue(env, ok.deps, T0 + 20 * 60_000);
		expect(ok.sent[0].body.message.android.ttl).toBe(`${40 * 60}s`);

		const env2 = createEnv();
		await setup(env2);
		at(T0);
		await playerTask(env2);
		const late = fakeGoogle();
		await runDue(env2, late.deps, T0 + 61 * 60_000);
		expect(late.sent).toHaveLength(0);
		expect(jobs(env2).find((j: any) => j.kind === 'task_created')).toMatchObject({
			status: 'dropped',
			last_error: 'EXPIRED',
		});
	});
});

describe('FCM answers', () => {
	it('UNREGISTERED removes the registration', async () => {
		const env = createEnv();
		await setup(env);
		await playerTask(env);
		const google = fakeGoogle(() => ({
			status: 404,
			body: { error: { status: 'NOT_FOUND', details: [{ errorCode: 'UNREGISTERED' }] } },
		}));
		await runDue(env, google.deps);
		expect(env.DB.rows('push_registrations')).toHaveLength(0);
		expect(deliveries(env)[0]).toMatchObject({ status: 'dropped', last_error: 'UNREGISTERED' });
	});

	it("a registration refreshed while the send was in flight survives the old token's failure", async () => {
		const env = createEnv();
		const { installationId } = await setup(env);
		await playerTask(env);
		const google = fakeGoogle(async () => {
			env.DB.db
				.prepare(`UPDATE push_registrations SET fcm_token = 'tok-new' WHERE installation_id = ?`)
				.run(installationId);
			return { status: 404, body: { error: { details: [{ errorCode: 'UNREGISTERED' }] } } };
		});
		await runDue(env, google.deps);
		expect(env.DB.rows<{ fcm_token: string }>('push_registrations').map((r) => r.fcm_token)).toEqual([
			'tok-new',
		]);
	});

	it('INVALID_ARGUMENT about the payload keeps the registration; about the token removes it', async () => {
		const env = createEnv();
		await setup(env);
		await playerTask(env);
		const payload = fakeGoogle(() => ({
			status: 400,
			body: { error: { status: 'INVALID_ARGUMENT', message: "Invalid value at 'message.android.ttl'" } },
		}));
		await runDue(env, payload.deps);
		expect(env.DB.rows('push_registrations')).toHaveLength(1);
		expect(deliveries(env)[0]).toMatchObject({ status: 'failed', last_error: 'INVALID_ARGUMENT_PAYLOAD' });

		const env2 = createEnv();
		await setup(env2);
		await playerTask(env2);
		const token = fakeGoogle(() => ({
			status: 400,
			body: {
				error: {
					status: 'INVALID_ARGUMENT',
					message: 'The registration token is not a valid FCM registration token',
				},
			},
		}));
		await runDue(env2, token.deps);
		expect(env2.DB.rows('push_registrations')).toHaveLength(0);
	});

	it('an authentication error retries without removing anything', async () => {
		const env = createEnv();
		await setup(env);
		await playerTask(env);
		const google = fakeGoogle(() => ({
			status: 401,
			body: { error: { details: [{ errorCode: 'THIRD_PARTY_AUTH_ERROR' }] } },
		}));
		await runDue(env, google.deps);
		expect(env.DB.rows('push_registrations')).toHaveLength(1);
		expect(jobs(env).find((j) => j.kind === 'task_created')).toMatchObject({ status: 'pending' });
	});

	it('one phone fails, one succeeds: the retry goes only to the one that failed', async () => {
		const env = createEnv();
		await setup(env);
		await register(env, 'c', 'tok-2');
		at(T0);
		await playerTask(env);
		const first = fakeGoogle((t) =>
			t === 'tok-2' ? { status: 503, headers: { 'Retry-After': '120' } } : { status: 200 },
		);
		await runDue(env, first.deps, T0);
		const job = jobs(env).find((j) => j.kind === 'task_created');
		expect(job.status).toBe('pending');
		// Retry-After (2 min) beats the 1-minute backoff.
		expect(Date.parse(job.next_attempt_at)).toBeGreaterThanOrEqual(T0 + 120_000);

		const second = fakeGoogle();
		await runDue(env, second.deps, T0 + 60_000);
		expect(second.sent).toHaveLength(0);
		await runDue(env, second.deps, T0 + 121_000);
		expect(second.sent.map((s) => s.token)).toEqual(['tok-2']);
		expect(jobs(env).find((j) => j.kind === 'task_created')).toMatchObject({ status: 'done' });
	});

	it('five attempts in total, then failed', async () => {
		const env = createEnv();
		await setup(env);
		at(T0);
		await playerTask(env);
		const google = fakeGoogle(() => ({ status: 503 }));
		let t = T0;
		for (let i = 0; i < 5; i++) {
			await runDue(env, google.deps, t);
			t += 11 * 60_000;
		}
		expect(google.sent).toHaveLength(5);
		const job = jobs(env).find((j) => j.kind === 'task_created');
		expect(job).toMatchObject({ status: 'failed', attempts: 5 });
		expect(deliveries(env)[0]).toMatchObject({ status: 'failed' });
	});

	it('reuses the OAuth token across sends', async () => {
		const env = createEnv();
		await setup(env);
		await playerTask(env);
		await playerTask(env);
		const google = fakeGoogle();
		await runDue(env, google.deps);
		expect(google.sent).toHaveLength(2);
		expect(google.oauthCalls()).toBe(1);
	});
});

describe('retries re-check recipients', () => {
	it('a Caretaker unlinked between attempts gets no retry, even while linked to another Player', async () => {
		const env = createEnv();
		const { playerId } = await setup(env);
		await signUp(env, 'p2', 'player', { email: 'p2@example.com' });
		await link(env, 'c', 'p2', 'p2@example.com');
		at(T0);
		await playerTask(env);
		await runDue(env, fakeGoogle(() => ({ status: 503 })).deps, T0);
		await api(env, 'DELETE', `/v1/caretaker/players/${playerId}`, {
			cookie: await sessionCookie(env, 'c', 'caretaker'),
		});
		const google = fakeGoogle();
		await runDue(env, google.deps, T0 + 5 * 60_000);
		expect(google.sent).toHaveLength(0);
		expect(deliveries(env)[0]).toMatchObject({ status: 'dropped', last_error: 'RECIPIENT_CHANGED' });
	});

	it('a token refreshed between attempts (same Caretaker, same phone) gets the retry at the new token', async () => {
		const env = createEnv();
		const { installationId } = await setup(env);
		at(T0);
		await playerTask(env);
		await runDue(env, fakeGoogle(() => ({ status: 503 })).deps, T0);
		await register(env, 'c', 'tok-refreshed', installationId, 2);
		const google = fakeGoogle();
		await runDue(env, google.deps, T0 + 5 * 60_000);
		expect(google.sent.map((x) => x.token)).toEqual(['tok-refreshed']);
	});
});

describe('claims', () => {
	it('two sweeps at once send each phone once', async () => {
		const env = createEnv();
		await setup(env);
		await playerTask(env);
		const google = fakeGoogle();
		await Promise.all([runDue(env, google.deps), runDue(env, google.deps)]);
		expect(google.sent).toHaveLength(1);
	});

	it("a claim that's never finished (the Worker stopped) is taken again after it expires, and may send again", async () => {
		const env = createEnv();
		await setup(env);
		at(T0);
		await playerTask(env);
		const job = jobs(env).find((j) => j.kind === 'task_created');
		// A first worker claims it, then stops before recording anything.
		expect(await claimJob(env, job.job_id, T0)).not.toBeNull();
		const google = fakeGoogle();
		await runDue(env, google.deps, T0 + 30_000);
		expect(google.sent).toHaveLength(0);
		await runDue(env, google.deps, T0 + 91_000);
		expect(google.sent).toHaveLength(1);
	});

	it("an old claimant can't finish a job someone else has since claimed", async () => {
		const env = createEnv();
		await setup(env);
		at(T0);
		await playerTask(env);
		const job = jobs(env).find((j) => j.kind === 'task_created');
		const old = await claimJob(env, job.job_id, T0);
		await claimJob(env, job.job_id, T0 + 91_000);
		const finished = env.DB.db
			.prepare(`UPDATE outbox SET status = 'done' WHERE job_id = ? AND claim_token = ?`)
			.run(job.job_id, old!.token);
		expect(finished.changes).toBe(0);
	});
});

describe('push registrations', () => {
	it('the same install signed in as another Caretaker moves to them, with a new version', async () => {
		const env = createEnv();
		await signUp(env, 'c', 'caretaker');
		const c2 = await signUp(env, 'c2', 'caretaker');
		const install = await register(env, 'c', 'tok-1', newId(), 1);
		await register(env, 'c2', 'tok-1', install, 2);
		expect(env.DB.rows<any>('push_registrations')).toEqual([
			expect.objectContaining({ installation_id: install, account_id: c2, token_version: 2 }),
		]);
	});

	it("a delayed request from the previous sign-in doesn't undo the newer one", async () => {
		const env = createEnv();
		await signUp(env, 'c', 'caretaker');
		const c2 = await signUp(env, 'c2', 'caretaker');
		const install = await register(env, 'c2', 'tok-1', newId(), 5);
		const res = await api(env, 'PUT', '/v1/caretaker/push-registration', {
			token: await firebaseToken('c'),
			json: { installationId: install, fcmToken: 'tok-1', platform: 'android', sequence: 3 },
		});
		expect(res.json.applied).toBe(false);
		expect(env.DB.rows<any>('push_registrations')[0].account_id).toBe(c2);
	});

	it("the same token under a new install replaces the old install's registration", async () => {
		const env = createEnv();
		await signUp(env, 'c', 'caretaker');
		await register(env, 'c', 'tok-1', newId(), 1);
		const reinstall = await register(env, 'c', 'tok-1', newId(), 2);
		expect(env.DB.rows<any>('push_registrations').map((r) => r.installation_id)).toEqual([reinstall]);
	});

	it("sign-out removes only the caller's own registration", async () => {
		const env = createEnv();
		await signUp(env, 'c', 'caretaker');
		await signUp(env, 'c2', 'caretaker');
		const install = await register(env, 'c', 'tok-1');
		await api(env, 'DELETE', `/v1/caretaker/push-registration/${install}`, {
			token: await firebaseToken('c2'),
		});
		expect(env.DB.rows('push_registrations')).toHaveLength(1);
		await api(env, 'DELETE', `/v1/caretaker/push-registration/${install}`, {
			token: await firebaseToken('c'),
		});
		expect(env.DB.rows('push_registrations')).toHaveLength(0);
	});

	it("a registration switched to another account while a send is pending isn't sent the old account's push", async () => {
		const env = createEnv();
		const { installationId } = await setup(env);
		await signUp(env, 'c2', 'caretaker');
		at(T0);
		await playerTask(env);
		await runDue(env, fakeGoogle(() => ({ status: 503 })).deps, T0);
		await register(env, 'c2', 'tok-1', installationId, 9);
		const google = fakeGoogle();
		await runDue(env, google.deps, T0 + 5 * 60_000);
		expect(google.sent).toHaveLength(0);
		expect(deliveries(env)[0]).toMatchObject({ status: 'dropped', last_error: 'RECIPIENT_CHANGED' });
	});

	it('refuses bad input and headsets, and never returns the token', async () => {
		const env = createEnv();
		await signUp(env, 'c', 'caretaker');
		const token = await firebaseToken('c');
		for (const json of [
			{ installationId: 'x', fcmToken: 't', platform: 'android', sequence: 1 },
			{ installationId: newId(), fcmToken: '', platform: 'android', sequence: 1 },
			{ installationId: newId(), fcmToken: 't', platform: 'web', sequence: 1 },
			{ installationId: newId(), fcmToken: 't', platform: 'ios', sequence: -1 },
		]) {
			expect((await api(env, 'PUT', '/v1/caretaker/push-registration', { token, json })).status).toBe(400);
		}
		const ok = await api(env, 'PUT', '/v1/caretaker/push-registration', {
			token,
			json: { installationId: newId(), fcmToken: 'secret-token', platform: 'ios', sequence: 1 },
		});
		expect(JSON.stringify(ok.json)).not.toContain('secret-token');
		const headset = await api(env, 'PUT', '/v1/caretaker/push-registration', {
			token: 'aad_at_x.y',
			json: { installationId: newId(), fcmToken: 't', platform: 'ios', sequence: 1 },
		});
		expect(headset.status).toBe(403);
	});

	it('registrations unused for 60 days, and jobs finished 30 days ago, are removed', async () => {
		at(T0);
		const env = createEnv();
		await setup(env);
		await playerTask(env);
		await runDue(env, fakeGoogle().deps, T0);
		await runDue(env, fakeGoogle().deps, T0 + 61 * 24 * 60 * 60_000);
		expect(env.DB.rows('push_registrations')).toHaveLength(0);
		expect(jobs(env).filter((j) => j.kind === 'task_created')).toHaveLength(0);
	});
});

describe('the welcome email', () => {
	function fakeEmail(fail?: unknown) {
		const sent: any[] = [];
		return {
			sent,
			binding: {
				send: async (m: unknown) => {
					if (fail) throw fail;
					sent.push(m);
					return { messageId: 'x' };
				},
			},
		};
	}

	it('goes to the verified address, from hello@ with replies to info@, once', async () => {
		const env = createEnv();
		const email = fakeEmail();
		env.EMAIL = email.binding;
		await signUp(env, 'x', 'caretaker', { email: 'alex@example.com' });
		await runDue(env, {});
		await runDue(env, {});
		expect(email.sent).toHaveLength(1);
		expect(email.sent[0]).toMatchObject({
			to: 'alex@example.com',
			from: 'Ability Arcade <hello@abilityarcade.com>',
			replyTo: 'info@abilityfoundry.org',
			subject: 'Your Ability Arcade Caretaker account is ready',
		});
		expect(email.sent[0].text).toContain('Caretaker account is ready');
		expect(email.sent[0].text).toMatch(/^Hello,/);
		expect(email.sent[0].text).not.toContain('alex');
		expect(email.sent[0].html).not.toMatch(/<img/i);
	});

	it('a temporary failure retries; a rejected address is dropped', async () => {
		at(T0);
		const env = createEnv();
		env.EMAIL = fakeEmail(Object.assign(new Error('busy'), { code: 'E_TEMPORARY' })).binding;
		await signUp(env, 'x', 'player');
		await runDue(env, {}, T0 + 1000);
		expect(jobs(env)[0]).toMatchObject({ status: 'pending', last_error: 'E_TEMPORARY' });

		const env2 = createEnv();
		env2.EMAIL = fakeEmail(Object.assign(new Error('bad'), { code: 'E_RECIPIENT_INVALID' })).binding;
		await signUp(env2, 'y', 'player');
		await runDue(env2, {}, T0 + 1000);
		expect(jobs(env2)[0]).toMatchObject({ status: 'dropped' });
	});
});

describe('logs', () => {
	it('delivery logs nothing: no task text, tokens or addresses', async () => {
		const env = createEnv();
		await setup(env);
		await playerTask(env, newId(), 'Private words');
		const spies = [vi.spyOn(console, 'log'), vi.spyOn(console, 'error'), vi.spyOn(console, 'warn')];
		await runDue(env, fakeGoogle(() => ({ status: 503 })).deps);
		for (const spy of spies) expect(spy).not.toHaveBeenCalled();
	});
});
