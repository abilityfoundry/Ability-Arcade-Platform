/*
  Progress charts' data: a Player's sessions and finished levels over a
  window of days, for the Player and for a linked Caretaker only.
*/
import { afterEach, describe, expect, it, vi } from 'vitest';
import {
	api,
	createEnv,
	firebaseToken,
	mockGoogleAuthDeps,
	sampleEvent,
	sampleSession,
	sessionCookie,
	signUp,
} from './helpers';

type TestEnv = ReturnType<typeof createEnv>;
afterEach(() => vi.useRealTimers());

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

function level(playerId: string, sessionId: string, eventId: string, game: string, ts: string, payload: object) {
	return {
		...sampleEvent(playerId, sessionId, eventId, 'level_completed'),
		game,
		timestamp: ts,
		level: 2,
		payloadJson: JSON.stringify(payload),
	};
}

async function setup() {
	const env = createEnv();
	await signUp(env, 'c', 'caretaker');
	await signUp(env, 'stranger', 'caretaker');
	const playerId = await signUp(env, 'p', 'player', { email: 'p@example.com' });
	await link(env, 'c', 'p', 'p@example.com');

	const token = await firebaseToken('p');
	const recent = {
		...sampleSession(playerId, 'sess-new', true),
		startedAt: '2026-10-01T09:00:00.000Z',
	};
	const old = {
		...sampleSession(playerId, 'sess-old', true),
		startedAt: '2026-01-01T09:00:00.000Z',
	};
	const res = await api(env, 'POST', '/v1/sync', {
		token,
		json: {
			sessions: [recent, old],
			events: [
				level(playerId, 'sess-new', 'evt-mash', 'monster_mash', '2026-10-01T09:02:00.000Z', {
					durationSec: 42.5,
					attempts: 3,
					failedMixCount: 2,
				}),
				level(playerId, 'sess-new', 'evt-garden', 'cloudy_garden', '2026-10-01T09:04:00.000Z', {
					durationSec: 60,
					attempts: 1,
					rainHits: 5,
					rainMisses: 1,
					flowersInLevel: 4,
					flowersWatered: 4,
				}),
				sampleEvent(playerId, 'sess-new', 'evt-start'),
				level(playerId, 'sess-old', 'evt-old', 'music_cafe', '2026-01-01T09:01:00.000Z', {
					durationSec: 30,
					noteCount: 10,
					notesMissedWithoutTap: 1,
				}),
			],
		},
	});
	expect(res.status).toBe(200);

	vi.useFakeTimers({ toFake: ['Date'] });
	vi.setSystemTime(Date.parse('2026-10-02T12:00:00.000Z'));
	return { env, playerId, token };
}

describe('GET /v1/me/progress', () => {
	it("returns the Player's sessions and finished levels in the window, oldest first", async () => {
		const { env, playerId, token } = await setup();
		const res = await api(env, 'GET', '/v1/me/progress', { token });
		expect(res.status).toBe(200);
		expect(res.json.playerId).toBe(playerId);
		expect(res.json.days).toBe(90);
		expect(res.json.sessions).toEqual([
			{
				game: 'monster_mash',
				platform: 'vr',
				started_at: '2026-10-01T09:00:00.000Z',
				duration_sec: 300,
			},
		]);
		expect(res.json.levels.map((l: { game: string }) => l.game)).toEqual(['monster_mash', 'cloudy_garden']);
		expect(res.json.levels[0]).toMatchObject({
			level: 2,
			duration_sec: 42.5,
			attempts: 3,
			failed_mix_count: 2,
			rain_hits: null,
		});
		expect(res.json.levels[1]).toMatchObject({
			rain_hits: 5,
			rain_misses: 1,
			flowers_in_level: 4,
			flowers_watered: 4,
		});
	});

	it('widens the window with days=, up to a year', async () => {
		const { env, token } = await setup();
		const res = await api(env, 'GET', '/v1/me/progress?days=365', { token });
		expect(res.json.days).toBe(365);
		expect(res.json.sessions).toHaveLength(2);
		expect(res.json.levels[0]).toMatchObject({
			game: 'music_cafe',
			note_count: 10,
			notes_missed: 1,
		});
		expect((await api(env, 'GET', '/v1/me/progress?days=9999', { token })).json.days).toBe(365);
		expect((await api(env, 'GET', '/v1/me/progress?days=abc', { token })).json.days).toBe(90);
	});

	it('needs a signed-in Player', async () => {
		const { env } = await setup();
		expect((await api(env, 'GET', '/v1/me/progress')).status).toBe(401);
	});
});

describe('GET /v1/caretaker/players/{playerId}/progress', () => {
	it("gives a linked Caretaker the Player's progress", async () => {
		const { env, playerId } = await setup();
		const res = await api(env, 'GET', `/v1/caretaker/players/${playerId}/progress`, {
			token: await firebaseToken('c'),
		});
		expect(res.status).toBe(200);
		expect(res.json.playerId).toBe(playerId);
		expect(res.json.levels).toHaveLength(2);
	});

	it('looks like no such Player to a Caretaker who is not linked', async () => {
		const { env, playerId } = await setup();
		const res = await api(env, 'GET', `/v1/caretaker/players/${playerId}/progress`, {
			token: await firebaseToken('stranger'),
		});
		expect(res.status).toBe(404);
		expect(res.json.levels).toBeUndefined();
	});

	it('is not open to the Player themself', async () => {
		const { env, playerId, token } = await setup();
		const res = await api(env, 'GET', `/v1/caretaker/players/${playerId}/progress`, { token });
		expect(res.status).not.toBe(200);
	});
});
