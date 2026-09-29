import { describe, expect, it } from 'vitest';
import {
	api,
	createEnv,
	firebaseToken,
	mockGoogleAuthDeps,
	sampleEvent,
	sampleSave,
	sampleSession,
	sessionCookie,
	signUp,
	testKeys,
	tokenWithOtherKey,
} from './helpers';
import { COOKIE_NAME } from '../src/constants';
import { handleRequest } from '../src/index';

const PLAYER = 'firebase-uid-a';
const OTHER = 'firebase-uid-b';

/** A fresh database where PLAYER and OTHER have signed up as Players, with their account IDs. */
async function envWithPlayers() {
	const env = createEnv();
	const playerId = await signUp(env, PLAYER, 'player');
	const otherId = await signUp(env, OTHER, 'player');
	return { env, playerId, otherId };
}

/** A row from a table, by its key column. */
function row(env: ReturnType<typeof createEnv>, table: string, keyColumn: string, key: string): any {
	return env.DB.db.prepare(`SELECT * FROM ${table} WHERE ${keyColumn} = ?`).get(key);
}

describe('authentication', () => {
	it('accepts a valid Firebase token and resolves an internal playerId', async () => {
		const { env, playerId } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const res = await api(env, 'GET', '/v1/save', { token });
		expect(res.status).toBe(200);
		expect(res.json.save).toBeNull();
	});

	it('rejects an expired token', async () => {
		const { env } = await envWithPlayers();
		const token = await firebaseToken(PLAYER, { expPast: true });
		const res = await api(env, 'GET', '/v1/save', { token });
		expect(res.status).toBe(401);
	});

	it('rejects an invalid issuer', async () => {
		const { env } = await envWithPlayers();
		const token = await firebaseToken(PLAYER, { iss: 'https://securetoken.google.com/other' });
		const res = await api(env, 'GET', '/v1/save', { token });
		expect(res.status).toBe(401);
	});

	it('rejects an invalid audience', async () => {
		const { env } = await envWithPlayers();
		const token = await firebaseToken(PLAYER, { aud: 'wrong-project' });
		const res = await api(env, 'GET', '/v1/save', { token });
		expect(res.status).toBe(401);
	});

	it('rejects an invalid signature', async () => {
		const { env } = await envWithPlayers();
		const token = await tokenWithOtherKey(PLAYER);
		const res = await api(env, 'GET', '/v1/save', { token });
		expect(res.status).toBe(401);
	});

	it('rejects missing auth', async () => {
		const { env } = await envWithPlayers();
		const res = await api(env, 'GET', '/v1/save');
		expect(res.status).toBe(401);
	});

	it('issues an HttpOnly session cookie for the future website flow', async () => {
		const { env } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const res = await api(env, 'POST', '/v1/auth/session', { json: { idToken: token } });
		expect(res.status).toBe(200);
		const playerId = res.json.playerId as string;
		expect(playerId).toBeTruthy();
		expect(playerId).not.toBe(PLAYER);
		const setCookie = res.headers.get('Set-Cookie') || '';
		expect(setCookie).toContain(COOKIE_NAME);
		expect(setCookie.toLowerCase()).toContain('httponly');
		expect(setCookie).toContain('Max-Age=3600');
		expect(setCookie.toLowerCase()).toContain('samesite=none');
		expect(setCookie.toLowerCase()).toContain('secure');

		const cookie = setCookie.split(';')[0];
		const me = await api(env, 'GET', '/v1/me/summary', { cookie });
		expect(me.status).toBe(200);
		expect(me.json.playerId).toBe(playerId);

		const save = await api(env, 'GET', '/v1/me/save', { cookie });
		expect(save.status).not.toBe(401);
		expect(save.status).toBe(200);
		expect(save.json.playerId).toBe(playerId);
		expect(save.json.save).toBeNull();

		const put = await api(env, 'PUT', '/v1/save', {
			cookie,
			json: sampleSave(playerId, '2026-09-17T05:00:00.000Z', { xogold: 2, lastPlatform: 'webgl' }),
		});
		expect(put.status).toBe(200);
		expect(put.json.status).toBe('created');

		const again = await api(env, 'GET', '/v1/me/save', { cookie });
		expect(again.status).toBe(200);
		expect(again.json.playerId).toBe(playerId);
		expect(again.json.save.xogold).toBe(2);
		expect(again.json.save.lastPlatform).toBe('webgl');
	});

	it('uses SameSite=Lax for non-HTTPS local cookies', async () => {
		const { env } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const { getKey } = await testKeys();
		const request = new Request('http://127.0.0.1:8787/v1/auth/session', {
			method: 'POST',
			headers: { 'Content-Type': 'application/json' },
			body: JSON.stringify({ idToken: token }),
		});
		const response = await handleRequest(request, env, getKey);
		const setCookie = response.headers.get('Set-Cookie') || '';
		expect(setCookie.toLowerCase()).toContain('samesite=lax');
		expect(setCookie.toLowerCase()).not.toContain('samesite=none');
	});

	it('allows credentialed CORS from an allowed website origin', async () => {
		const { env } = await envWithPlayers();
		const { getKey } = await testKeys();
		const request = new Request('https://example.com/v1/auth/session', {
			method: 'OPTIONS',
			headers: {
				Origin: 'http://localhost:4321',
				'Access-Control-Request-Method': 'POST',
			},
		});
		const response = await handleRequest(request, env, getKey);
		expect(response.status).toBe(204);
		expect(response.headers.get('Access-Control-Allow-Origin')).toBe('http://localhost:4321');
		expect(response.headers.get('Access-Control-Allow-Credentials')).toBe('true');

		const denied = await handleRequest(
			new Request('https://example.com/v1/me/save', {
				method: 'GET',
				headers: { Origin: 'https://evil.example' },
			}),
			env,
			getKey,
		);
		expect(denied.headers.get('Access-Control-Allow-Origin')).toBeNull();
	});

	it('logout clears the cookie', async () => {
		const { env } = await envWithPlayers();
		const res = await api(env, 'POST', '/v1/auth/logout');
		expect(res.status).toBe(200);
		expect(res.headers.get('Set-Cookie') || '').toContain('Max-Age=0');
	});
});

describe('R2 PlayerSave', () => {
	it('creates, reads, and updates a save', async () => {
		const { env, playerId } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const first = sampleSave(playerId, '2026-09-16T10:00:00.000Z');
		const put = await api(env, 'PUT', '/v1/save', { token, json: first });
		expect(put.status).toBe(200);
		expect(put.json.status).toBe('created');

		const got = await api(env, 'GET', '/v1/save', { token });
		expect(got.json.save.xogold).toBe(3);
		expect(got.json.save.games.monsterMash.currentLevel).toBe(1);

		const newer = sampleSave(playerId, '2026-09-16T11:00:00.000Z', { xogold: 8 });
		const update = await api(env, 'PUT', '/v1/save', { token, json: newer });
		expect(update.status).toBe(200);
		expect(update.json.status).toBe('updated');
		expect(update.json.save.xogold).toBe(8);
	});

	it('returns 409 and does not overwrite a newer server save', async () => {
		const { env, playerId } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		await api(env, 'PUT', '/v1/save', {
			token,
			json: sampleSave(playerId, '2026-09-16T12:00:00.000Z', { xogold: 10 }),
		});
		const conflict = await api(env, 'PUT', '/v1/save', {
			token,
			json: sampleSave(playerId, '2026-09-16T11:00:00.000Z', { xogold: 1 }),
		});
		expect(conflict.status).toBe(409);
		expect(conflict.json.error).toBe('save_conflict');
		expect(conflict.json.serverUpdatedAt).toBe('2026-09-16T12:00:00.000Z');
		expect(conflict.json.serverSave.xogold).toBe(10);

		const got = await api(env, 'GET', '/v1/save', { token });
		expect(got.json.save.xogold).toBe(10);
	});

	it('rejects a client playerId that does not match the token sub', async () => {
		const { env, playerId, otherId } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const res = await api(env, 'PUT', '/v1/save', {
			token,
			json: sampleSave(otherId, '2026-09-16T10:00:00.000Z'),
		});
		expect(res.status).toBe(401);
	});

	it('rejects a malformed save', async () => {
		const { env } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const res = await api(env, 'PUT', '/v1/save', { token, json: { schemaVersion: 1 } });
		expect(res.status).toBe(400);
	});

	it('accepts schemaVersion 2 saves', async () => {
		const { env, playerId } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const res = await api(env, 'PUT', '/v1/save', {
			token,
			json: sampleSave(playerId, '2026-09-16T10:00:00.000Z', { schemaVersion: 2, xogold: 4 }),
		});
		expect(res.status).toBe(200);
		expect(res.json.status).toBe('created');
		const got = await api(env, 'GET', '/v1/save', { token });
		expect(got.json.save.schemaVersion).toBe(2);
		expect(got.json.save.xogold).toBe(4);
	});

	it('does not allow player B to read player A save', async () => {
		const { env, playerId } = await envWithPlayers();
		const tokenA = await firebaseToken(PLAYER);
		const tokenB = await firebaseToken(OTHER);
		await api(env, 'PUT', '/v1/save', {
			token: tokenA,
			json: sampleSave(playerId, '2026-09-16T10:00:00.000Z', { xogold: 99 }),
		});
		const got = await api(env, 'GET', '/v1/me/save', { token: tokenB });
		expect(got.status).toBe(200);
		expect(got.json.save).toBeNull();
	});
});

describe('D1 sessions and events', () => {
	it('inserts an open session and later closes the same session_id', async () => {
		const { env, playerId } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const open = sampleSession(playerId, 'sess-1', false);
		const first = await api(env, 'POST', '/v1/sync', {
			token,
			json: { sessions: [open], events: [sampleEvent(playerId, 'sess-1', 'evt-1')] },
		});
		expect(first.status).toBe(200);
		expect(first.json.sessions[0].status).toBe('inserted');
		expect(first.json.events[0].status).toBe('inserted');

		expect(row(env, 'sessions', 'session_id', 'sess-1').ended_at).toBeNull();

		const closed = sampleSession(playerId, 'sess-1', true);
		const second = await api(env, 'POST', '/v1/sync', {
			token,
			json: { sessions: [closed], events: [sampleEvent(playerId, 'sess-1', 'evt-2', 'session_ended')] },
		});
		expect(second.json.sessions[0].status).toBe('updated');
		expect(env.DB.rows('sessions')).toHaveLength(1);
		expect(row(env, 'sessions', 'session_id', 'sess-1').ended_at).toBe('2026-09-16T10:05:00.000Z');
		expect(row(env, 'sessions', 'session_id', 'sess-1').result).toBe('ended');
	});

	it('is idempotent for duplicate event_id', async () => {
		const { env, playerId } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const body = {
			sessions: [sampleSession(playerId, 'sess-dup')],
			events: [sampleEvent(playerId, 'sess-dup', 'evt-dup')],
		};
		await api(env, 'POST', '/v1/sync', { token, json: body });
		const again = await api(env, 'POST', '/v1/sync', { token, json: body });
		expect(again.json.events[0].status).toBe('duplicate');
		expect(env.DB.rows('gameplay_events').length).toBe(1);
	});

	it("rejects an event with another player's playerId", async () => {
		const { env, playerId, otherId } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const res = await api(env, 'POST', '/v1/sync', {
			token,
			json: {
				sessions: [sampleSession(playerId, 'sess-x')],
				events: [sampleEvent(otherId, 'sess-x', 'evt-x')],
			},
		});
		expect(res.json.events[0].status).toBe('rejected');
		expect(env.DB.rows('gameplay_events').length).toBe(0);
	});

	it('rejects an invalid game', async () => {
		const { env, playerId } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const session = { ...sampleSession(playerId, 'sess-g'), game: 'world_tour' };
		const res = await api(env, 'POST', '/v1/sync', { token, json: { sessions: [session] } });
		expect(res.json.sessions[0].status).toBe('rejected');
		expect(res.json.sessions[0].error).toMatch(/game/i);
	});

	it('rejects an invalid platform', async () => {
		const { env, playerId } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const session = { ...sampleSession(playerId, 'sess-p'), platform: 'mobile' };
		const res = await api(env, 'POST', '/v1/sync', { token, json: { sessions: [session] } });
		expect(res.json.sessions[0].status).toBe('rejected');
	});

	it('rejects an invalid event type', async () => {
		const { env, playerId } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const res = await api(env, 'POST', '/v1/sync', {
			token,
			json: {
				sessions: [sampleSession(playerId, 'sess-t')],
				events: [{ ...sampleEvent(playerId, 'sess-t', 'evt-t'), eventType: 'button_pressed' }],
			},
		});
		expect(res.json.events[0].status).toBe('rejected');
	});

	it('accepts the raw-telemetry event types (mash_attempt, cafe_note_hit) and stores their payload as-is', async () => {
		const { env, playerId } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const mashPayload = {
			attemptIndex: 1,
			firstColor: 'Red',
			secondColor: 'Yellow',
			resultColor: 'Orange',
			resultNumber: 0,
			targetColor: 'Orange',
			targetNumber: 0,
			isMatch: true,
			elapsedSinceLevelStartSec: 4.2,
			elapsedSinceLastAttemptSec: 4.2,
			navPressesSinceLastAttempt: 3,
		};
		const notePayload = {
			noteIndex: 2,
			noteType: 'Mi',
			grade: 3,
			timingError: 0.05,
			reactionTimeSec: 0.8,
			wasPressed: true,
			requiredTimeSec: 1.2,
		};
		const res = await api(env, 'POST', '/v1/sync', {
			token,
			json: {
				sessions: [sampleSession(playerId, 'sess-raw')],
				events: [
					{
						...sampleEvent(playerId, 'sess-raw', 'evt-mash', 'mash_attempt'),
						payloadJson: JSON.stringify(mashPayload),
					},
					{
						...sampleEvent(playerId, 'sess-raw', 'evt-note', 'cafe_note_hit'),
						payloadJson: JSON.stringify(notePayload),
					},
				],
			},
		});
		expect(res.status).toBe(200);
		expect(res.json.events.map((e: { status: string }) => e.status)).toEqual(['inserted', 'inserted']);

		const events = await api(env, 'GET', '/v1/me/events', { token });
		const mashRow = events.json.events.find((e: { event_id: string }) => e.event_id === 'evt-mash');
		const noteRow = events.json.events.find((e: { event_id: string }) => e.event_id === 'evt-note');
		expect(JSON.parse(mashRow.payload_json)).toMatchObject(mashPayload);
		expect(JSON.parse(noteRow.payload_json)).toMatchObject(notePayload);
	});

	it('rejects a missing sessionId', async () => {
		const { env, playerId } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const res = await api(env, 'POST', '/v1/sync', {
			token,
			json: {
				sessions: [sampleSession(playerId, 'sess-m')],
				events: [{ ...sampleEvent(playerId, 'sess-m', 'evt-m'), sessionId: '' }],
			},
		});
		expect(res.json.events[0].status).toBe('rejected');
	});

	it('rejects an event whose session belongs to another player', async () => {
		const { env, playerId, otherId } = await envWithPlayers();
		const tokenA = await firebaseToken(PLAYER);
		const tokenB = await firebaseToken(OTHER);
		await api(env, 'POST', '/v1/sync', {
			token: tokenA,
			json: { sessions: [sampleSession(playerId, 'sess-owned')] },
		});
		const res = await api(env, 'POST', '/v1/sync', {
			token: tokenB,
			json: { events: [sampleEvent(otherId, 'sess-owned', 'evt-stolen')] },
		});
		expect(res.json.events[0].status).toBe('rejected');
	});
});

describe('POST /v1/sync', () => {
	it('syncs save, sessions, and events together', async () => {
		const { env, playerId } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const res = await api(env, 'POST', '/v1/sync', {
			token,
			json: {
				save: sampleSave(playerId, '2026-09-16T10:00:00.000Z'),
				sessions: [sampleSession(playerId, 'sess-full')],
				events: [sampleEvent(playerId, 'sess-full', 'evt-full')],
			},
		});
		expect(res.status).toBe(200);
		expect(res.json.save.status).toBe('created');
		expect(res.json.sessions[0].status).toBe('inserted');
		expect(res.json.events[0].status).toBe('inserted');

		const me = await api(env, 'GET', '/v1/me/summary', { token });
		expect(me.json.sessionCount).toBe(1);
		expect(me.json.eventCount).toBe(1);
	});

	it('ingests analytics when save conflicts (J1)', async () => {
		const { env, playerId } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		await api(env, 'PUT', '/v1/save', {
			token,
			json: sampleSave(playerId, '2026-09-16T12:00:00.000Z', { xogold: 50 }),
		});
		const res = await api(env, 'POST', '/v1/sync', {
			token,
			json: {
				save: sampleSave(playerId, '2026-09-16T09:00:00.000Z', { xogold: 1 }),
				sessions: [sampleSession(playerId, 'sess-j1')],
				events: [sampleEvent(playerId, 'sess-j1', 'evt-j1')],
			},
		});
		expect(res.status).toBe(409);
		expect(res.json.save.status).toBe('conflict');
		expect(res.json.sessions[0].status).toBe('inserted');
		expect(res.json.events[0].status).toBe('inserted');

		const save = await api(env, 'GET', '/v1/save', { token });
		expect(save.json.save.xogold).toBe(50);
		const events = await api(env, 'GET', '/v1/me/events', { token });
		expect(events.json.events).toHaveLength(1);
	});

	it('duplicate full sync does not duplicate events', async () => {
		const { env, playerId } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const body = {
			save: sampleSave(playerId, '2026-09-16T10:00:00.000Z'),
			sessions: [sampleSession(playerId, 'sess-idemp')],
			events: [sampleEvent(playerId, 'sess-idemp', 'evt-idemp')],
		};
		await api(env, 'POST', '/v1/sync', { token, json: body });
		const again = await api(env, 'POST', '/v1/sync', { token, json: body });
		expect(again.json.events[0].status).toBe('duplicate');
		expect(again.json.sessions[0].status).toBe('unchanged');
		expect(env.DB.rows('gameplay_events').length).toBe(1);
		expect(env.DB.rows('sessions').length).toBe(1);
	});

	it('reports partial success for mixed valid and invalid items', async () => {
		const { env, playerId } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const res = await api(env, 'POST', '/v1/sync', {
			token,
			json: {
				sessions: [
					sampleSession(playerId, 'sess-ok'),
					{ ...sampleSession(playerId, 'sess-bad'), game: 'nope' },
				],
				events: [
					sampleEvent(playerId, 'sess-ok', 'evt-ok'),
					{ ...sampleEvent(playerId, 'sess-ok', 'evt-bad'), eventType: 'nope' },
				],
			},
		});
		expect(res.status).toBe(200);
		expect(res.json.sessions.map((s: { status: string }) => s.status).sort()).toEqual([
			'inserted',
			'rejected',
		]);
		expect(res.json.events.map((e: { status: string }) => e.status).sort()).toEqual(['inserted', 'rejected']);
	});

	it('rejects malformed JSON', async () => {
		const { env } = await envWithPlayers();
		const token = await firebaseToken(PLAYER);
		const res = await api(env, 'POST', '/v1/sync', { token, body: '{not json' });
		expect(res.status).toBe(400);
	});

	it('rejects unauthorized sync', async () => {
		const { env } = await envWithPlayers();
		const res = await api(env, 'POST', '/v1/sync', { json: { sessions: [] } });
		expect(res.status).toBe(401);
	});
});

describe('POST /v1/caretaker/player-requests', () => {
	const PLAYER_EMAIL = 'player@example.com';

	async function signInCaretaker(env: any, uid: string) {
		const caretakerId = await signUp(env, uid, 'caretaker');
		return { caretakerId, cookie: await sessionCookie(env, uid, 'caretaker') };
	}

	async function signInPlayer(env: any, uid: string) {
		const playerId = await signUp(env, uid, 'player');
		return { playerId, cookie: await sessionCookie(env, uid, 'player') };
	}

	it('creates a pending request when the Caretaker is authenticated and the Player already has an account', async () => {
		const env = createEnv();
		const { cookie: caretakerCookie } = await signInCaretaker(env, 'firebase-caretaker-x');
		const { playerId } = await signInPlayer(env, 'firebase-player-x');
		const googleAuthDeps = mockGoogleAuthDeps({ [PLAYER_EMAIL]: 'firebase-player-x' });

		const res = await api(env, 'POST', '/v1/caretaker/player-requests', {
			cookie: caretakerCookie,
			json: { email: PLAYER_EMAIL },
			googleAuthDeps,
		});

		expect(res.status).toBe(201);
		expect(res.json.status).toBe('pending');
		expect(typeof res.json.requestId).toBe('string');

		const row = env.DB.rows<any>('caretaker_player_requests')[0];
		expect(row.player_id).toBe(playerId);
		expect(row.status).toBe('pending');
		// Never the raw Firebase UID or email in the stored relationship.
		expect(row.player_id).not.toBe('firebase-player-x');
	});

	it('rejects an unauthenticated caller (no Caretaker session cookie)', async () => {
		const env = createEnv();
		const googleAuthDeps = mockGoogleAuthDeps({ [PLAYER_EMAIL]: 'firebase-player-x' });
		const res = await api(env, 'POST', '/v1/caretaker/player-requests', {
			json: { email: PLAYER_EMAIL },
			googleAuthDeps,
		});
		expect(res.status).toBe(401);
	});

	it('rejects a Player session cookie (wrong session type)', async () => {
		const env = createEnv();
		const { cookie: playerCookie } = await signInPlayer(env, 'firebase-player-x');
		const googleAuthDeps = mockGoogleAuthDeps({ [PLAYER_EMAIL]: 'firebase-player-x' });
		const res = await api(env, 'POST', '/v1/caretaker/player-requests', {
			cookie: playerCookie,
			json: { email: PLAYER_EMAIL },
			googleAuthDeps,
		});
		expect(res.status).toBe(401);
	});

	it('requires an email in the body', async () => {
		const env = createEnv();
		const { cookie: caretakerCookie } = await signInCaretaker(env, 'firebase-caretaker-x');
		const res = await api(env, 'POST', '/v1/caretaker/player-requests', {
			cookie: caretakerCookie,
			json: {},
			googleAuthDeps: mockGoogleAuthDeps({}),
		});
		expect(res.status).toBe(400);
	});

	it('rejects with the same message whether the email has no Firebase user or has never signed into Ability Arcade (no enumeration)', async () => {
		const env = createEnv();
		const { cookie: caretakerCookie } = await signInCaretaker(env, 'firebase-caretaker-x');

		// Case 1: no Firebase user at all for this email.
		const noSuchUser = await api(env, 'POST', '/v1/caretaker/player-requests', {
			cookie: caretakerCookie,
			json: { email: 'nobody@example.com' },
			googleAuthDeps: mockGoogleAuthDeps({}),
		});

		// Case 2: Firebase user exists, but has never signed into Ability Arcade
		// (no auth_identities row -> no player_id yet).
		const neverSignedIn = await api(env, 'POST', '/v1/caretaker/player-requests', {
			cookie: caretakerCookie,
			json: { email: 'exists-but-never-signed-in@example.com' },
			googleAuthDeps: mockGoogleAuthDeps({
				'exists-but-never-signed-in@example.com': 'firebase-uid-never-used',
			}),
		});

		expect(noSuchUser.status).toBe(400);
		expect(neverSignedIn.status).toBe(400);
		expect(noSuchUser.json.message).toBe(neverSignedIn.json.message);
	});

	it('rejects when the Caretaker is already linked to this Player', async () => {
		const env = createEnv();
		const { caretakerId, cookie: caretakerCookie } = await signInCaretaker(env, 'firebase-caretaker-x');
		const { playerId } = await signInPlayer(env, 'firebase-player-x');
		await env.DB.prepare(
			`INSERT INTO caretaker_player_bindings (caretaker_id, player_id, created_at) VALUES (?, ?, ?)`,
		)
			.bind(caretakerId, playerId, new Date().toISOString())
			.run();

		const res = await api(env, 'POST', '/v1/caretaker/player-requests', {
			cookie: caretakerCookie,
			json: { email: PLAYER_EMAIL },
			googleAuthDeps: mockGoogleAuthDeps({ [PLAYER_EMAIL]: 'firebase-player-x' }),
		});
		expect(res.status).toBe(400);
		expect(env.DB.rows('caretaker_player_requests').length).toBe(0);
	});

	it('returns the existing pending request instead of creating a duplicate', async () => {
		const env = createEnv();
		const { cookie: caretakerCookie } = await signInCaretaker(env, 'firebase-caretaker-x');
		await signInPlayer(env, 'firebase-player-x');
		const googleAuthDeps = mockGoogleAuthDeps({ [PLAYER_EMAIL]: 'firebase-player-x' });

		const first = await api(env, 'POST', '/v1/caretaker/player-requests', {
			cookie: caretakerCookie,
			json: { email: PLAYER_EMAIL },
			googleAuthDeps,
		});
		const second = await api(env, 'POST', '/v1/caretaker/player-requests', {
			cookie: caretakerCookie,
			json: { email: PLAYER_EMAIL },
			googleAuthDeps,
		});

		expect(first.status).toBe(201);
		expect(second.status).toBe(200);
		expect(second.json.requestId).toBe(first.json.requestId);
		expect(env.DB.rows('caretaker_player_requests').length).toBe(1);
	});

	it('converges on one request when two requests race to create the same pending pair', async () => {
		const env = createEnv();
		const { cookie: caretakerCookie } = await signInCaretaker(env, 'firebase-caretaker-x');
		await signInPlayer(env, 'firebase-player-x');
		const googleAuthDeps = mockGoogleAuthDeps({ [PLAYER_EMAIL]: 'firebase-player-x' });

		const [a, b] = await Promise.all([
			api(env, 'POST', '/v1/caretaker/player-requests', {
				cookie: caretakerCookie,
				json: { email: PLAYER_EMAIL },
				googleAuthDeps,
			}),
			api(env, 'POST', '/v1/caretaker/player-requests', {
				cookie: caretakerCookie,
				json: { email: PLAYER_EMAIL },
				googleAuthDeps,
			}),
		]);

		expect(a.json.requestId).toBe(b.json.requestId);
		expect(env.DB.rows('caretaker_player_requests').length).toBe(1);
	});
});

describe('caretaker/player relationship API', () => {
	async function signInCaretaker(env: any, uid: string) {
		const caretakerId = await signUp(env, uid, 'caretaker');
		return { caretakerId, cookie: await sessionCookie(env, uid, 'caretaker') };
	}

	async function signInPlayer(env: any, uid: string) {
		const playerId = await signUp(env, uid, 'player');
		return { playerId, cookie: await sessionCookie(env, uid, 'player') };
	}

	/** Creates a pending request from `caretakerCookie` to the player behind `playerUid`/`email`. */
	async function createRequest(env: any, caretakerCookie: string, email: string, playerUid: string) {
		const res = await api(env, 'POST', '/v1/caretaker/player-requests', {
			cookie: caretakerCookie,
			json: { email },
			googleAuthDeps: mockGoogleAuthDeps({ [email]: playerUid }),
		});
		expect(res.status).toBe(201);
		return res.json.requestId as string;
	}

	async function setup(env: any) {
		const caretakerA = await signInCaretaker(env, 'firebase-caretaker-a');
		const caretakerB = await signInCaretaker(env, 'firebase-caretaker-b');
		const playerA = await signInPlayer(env, 'firebase-player-a');
		const playerB = await signInPlayer(env, 'firebase-player-b');
		return { caretakerA, caretakerB, playerA, playerB };
	}

	// ---- happy paths ----------------------------------------------------

	it("happy path: create -> list -> approve -> binding exists -> appears in caretaker's player list", async () => {
		const env = createEnv();
		const { caretakerA, playerA } = await setup(env);
		const requestId = await createRequest(env, caretakerA.cookie, 'a@example.com', 'firebase-player-a');

		const list = await api(env, 'GET', '/v1/me/caretaker-requests', { cookie: playerA.cookie });
		expect(list.status).toBe(200);
		expect(list.json.requests).toHaveLength(1);
		expect(list.json.requests[0].requestId).toBe(requestId);
		expect(list.json.requests[0].caretaker.caretakerId).toBe(caretakerA.caretakerId);

		const approve = await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/approve`, {
			cookie: playerA.cookie,
		});
		expect(approve.status).toBe(200);
		expect(approve.json.status).toBe('approved');

		const players = await api(env, 'GET', '/v1/caretaker/players', { cookie: caretakerA.cookie });
		expect(players.status).toBe(200);
		expect(players.json.players).toHaveLength(1);
		expect(players.json.players[0].playerId ?? players.json.players[0].player_id).toBe(playerA.playerId);

		// Approved request no longer shows in the pending inbox.
		const listAfter = await api(env, 'GET', '/v1/me/caretaker-requests', { cookie: playerA.cookie });
		expect(listAfter.json.requests).toHaveLength(0);
	});

	it('happy path: reject -> no binding created', async () => {
		const env = createEnv();
		const { caretakerA, playerA } = await setup(env);
		const requestId = await createRequest(env, caretakerA.cookie, 'a@example.com', 'firebase-player-a');

		const reject = await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/reject`, {
			cookie: playerA.cookie,
		});
		expect(reject.status).toBe(200);
		expect(reject.json.status).toBe('rejected');
		expect(env.DB.rows('caretaker_player_bindings').length).toBe(0);

		const players = await api(env, 'GET', '/v1/caretaker/players', { cookie: caretakerA.cookie });
		expect(players.json.players).toHaveLength(0);
	});

	it('happy path: cancel -> no binding created', async () => {
		const env = createEnv();
		const { caretakerA, playerA } = await setup(env);
		const requestId = await createRequest(env, caretakerA.cookie, 'a@example.com', 'firebase-player-a');

		const cancel = await api(env, 'POST', `/v1/caretaker/player-requests/${requestId}/cancel`, {
			cookie: caretakerA.cookie,
		});
		expect(cancel.status).toBe(200);
		expect(cancel.json.status).toBe('cancelled');
		expect(env.DB.rows('caretaker_player_bindings').length).toBe(0);
	});

	it('happy path: caretaker removes binding -> binding disappears; Player account/save untouched', async () => {
		const env = createEnv();
		const { caretakerA, playerA } = await setup(env);
		const requestId = await createRequest(env, caretakerA.cookie, 'a@example.com', 'firebase-player-a');
		await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/approve`, { cookie: playerA.cookie });
		expect(env.DB.rows('caretaker_player_bindings').length).toBe(1);

		const del = await api(env, 'DELETE', `/v1/caretaker/players/${playerA.playerId}`, {
			cookie: caretakerA.cookie,
		});
		expect(del.status).toBe(200);
		expect(env.DB.rows('caretaker_player_bindings').length).toBe(0);

		// Player itself (account row) is untouched — case 12.
		expect(Boolean(row(env, 'players', 'player_id', playerA.playerId))).toBe(true);
	});

	// ---- ownership / cross-account authorization -------------------------

	it("[case 1] Player A cannot read Player B's requests", async () => {
		const env = createEnv();
		const { caretakerA, playerA, playerB } = await setup(env);
		await createRequest(env, caretakerA.cookie, 'a@example.com', 'firebase-player-a');

		const asB = await api(env, 'GET', '/v1/me/caretaker-requests', { cookie: playerB.cookie });
		expect(asB.json.requests).toHaveLength(0);

		const asA = await api(env, 'GET', '/v1/me/caretaker-requests', { cookie: playerA.cookie });
		expect(asA.json.requests).toHaveLength(1);
	});

	it("[case 2] Player A cannot approve Player B's request", async () => {
		const env = createEnv();
		const { caretakerA, playerB } = await setup(env);
		const requestId = await createRequest(env, caretakerA.cookie, 'a@example.com', 'firebase-player-a');

		const res = await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/approve`, {
			cookie: playerB.cookie,
		});
		expect(res.status).toBe(401);
		expect(env.DB.rows('caretaker_player_bindings').length).toBe(0);
	});

	it("[case 3] Player A cannot reject Player B's request", async () => {
		const env = createEnv();
		const { caretakerA, playerB } = await setup(env);
		const requestId = await createRequest(env, caretakerA.cookie, 'a@example.com', 'firebase-player-a');

		const res = await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/reject`, {
			cookie: playerB.cookie,
		});
		expect(res.status).toBe(401);

		// Request is untouched — still pending, approvable by its real owner.
		const check = row(env, 'caretaker_player_requests', 'request_id', requestId);
		expect(check.status).toBe('pending');
	});

	it("[case 4] Caretaker A cannot cancel Caretaker B's request", async () => {
		const env = createEnv();
		const { caretakerA, caretakerB } = await setup(env);
		const requestId = await createRequest(env, caretakerA.cookie, 'a@example.com', 'firebase-player-a');

		const res = await api(env, 'POST', `/v1/caretaker/player-requests/${requestId}/cancel`, {
			cookie: caretakerB.cookie,
		});
		expect(res.status).toBe(401);
		const check = row(env, 'caretaker_player_requests', 'request_id', requestId);
		expect(check.status).toBe('pending');
	});

	it("[case 5] Caretaker A cannot delete Caretaker B's binding", async () => {
		const env = createEnv();
		const { caretakerA, caretakerB, playerA } = await setup(env);
		const requestId = await createRequest(env, caretakerA.cookie, 'a@example.com', 'firebase-player-a');
		await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/approve`, { cookie: playerA.cookie });

		const res = await api(env, 'DELETE', `/v1/caretaker/players/${playerA.playerId}`, {
			cookie: caretakerB.cookie,
		});
		expect(res.status).toBe(400);
		// Caretaker A's real binding survives.
		expect(env.DB.rows('caretaker_player_bindings').length).toBe(1);
	});

	// ---- state-transition rules -------------------------------------------

	it('[case 6] an already-approved request cannot be approved again', async () => {
		const env = createEnv();
		const { caretakerA, playerA } = await setup(env);
		const requestId = await createRequest(env, caretakerA.cookie, 'a@example.com', 'firebase-player-a');
		const first = await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/approve`, {
			cookie: playerA.cookie,
		});
		expect(first.status).toBe(200);

		const second = await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/approve`, {
			cookie: playerA.cookie,
		});
		expect(second.status).toBe(400);
		expect(env.DB.rows('caretaker_player_bindings').length).toBe(1);
	});

	it('[case 7] an already-rejected request cannot be approved or rejected again', async () => {
		const env = createEnv();
		const { caretakerA, playerA } = await setup(env);
		const requestId = await createRequest(env, caretakerA.cookie, 'a@example.com', 'firebase-player-a');
		await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/reject`, { cookie: playerA.cookie });

		const approveAfter = await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/approve`, {
			cookie: playerA.cookie,
		});
		expect(approveAfter.status).toBe(400);
		const rejectAgain = await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/reject`, {
			cookie: playerA.cookie,
		});
		expect(rejectAgain.status).toBe(400);
		expect(env.DB.rows('caretaker_player_bindings').length).toBe(0);
	});

	it('[case 8] an already-cancelled request cannot be approved or rejected', async () => {
		const env = createEnv();
		const { caretakerA, playerA } = await setup(env);
		const requestId = await createRequest(env, caretakerA.cookie, 'a@example.com', 'firebase-player-a');
		await api(env, 'POST', `/v1/caretaker/player-requests/${requestId}/cancel`, {
			cookie: caretakerA.cookie,
		});

		const approveAfter = await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/approve`, {
			cookie: playerA.cookie,
		});
		expect(approveAfter.status).toBe(400);
		const rejectAfter = await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/reject`, {
			cookie: playerA.cookie,
		});
		expect(rejectAfter.status).toBe(400);
		expect(env.DB.rows('caretaker_player_bindings').length).toBe(0);
	});

	// ---- duplicate / concurrency safety at the DB level --------------------

	it('[case 9] duplicate binding creation is prevented (two different requests for the same pair, approved sequentially)', async () => {
		const env = createEnv();
		const { caretakerA, playerA } = await setup(env);

		const requestId1 = await createRequest(env, caretakerA.cookie, 'a@example.com', 'firebase-player-a');
		await api(env, 'POST', `/v1/me/caretaker-requests/${requestId1}/approve`, { cookie: playerA.cookie });

		// A second request for the exact same (already-linked) pair is refused
		// up front by handleCreateCaretakerPlayerRequest's own "already linked" check.
		const secondCreate = await api(env, 'POST', '/v1/caretaker/player-requests', {
			cookie: caretakerA.cookie,
			json: { email: 'a@example.com' },
			googleAuthDeps: mockGoogleAuthDeps({ 'a@example.com': 'firebase-player-a' }),
		});
		expect(secondCreate.status).toBe(400);
		expect(env.DB.rows('caretaker_player_bindings').length).toBe(1);
	});

	it('[case 10 / Case A & B from the concurrency review] concurrent/double approval cannot create duplicate bindings', async () => {
		const env = createEnv();
		const { caretakerA, playerA } = await setup(env);

		// Case A: the exact same request approved twice concurrently.
		const requestId = await createRequest(env, caretakerA.cookie, 'a@example.com', 'firebase-player-a');
		const [a1, a2] = await Promise.all([
			api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/approve`, { cookie: playerA.cookie }),
			api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/approve`, { cookie: playerA.cookie }),
		]);
		const successesA = [a1, a2].filter((r) => r.status === 200);
		const failuresA = [a1, a2].filter((r) => r.status !== 200);
		expect(successesA).toHaveLength(1);
		expect(failuresA).toHaveLength(1);
		expect(env.DB.rows('caretaker_player_bindings').length).toBe(1);

		// Case B: two different pending requests for the same (caretaker, player)
		// pair — force this by inserting a second pending row directly (the
		// create endpoint itself would refuse it via the "already linked" check,
		// since a binding already exists after Case A above; this simulates the
		// pair having briefly had two independently-created pending rows).
		const requestId2 = crypto.randomUUID();
		await env.DB.prepare(
			`INSERT INTO caretaker_player_requests (request_id, caretaker_id, player_id, status, created_at) VALUES (?, ?, ?, 'pending', ?)`,
		)
			.bind(requestId2, caretakerA.caretakerId, playerA.playerId, new Date().toISOString())
			.run();

		const b1 = await api(env, 'POST', `/v1/me/caretaker-requests/${requestId2}/approve`, {
			cookie: playerA.cookie,
		});
		// The request itself transitions to approved (it was genuinely pending)...
		expect(b1.status).toBe(200);
		// ...but the database still has exactly one binding row for this pair —
		// enforced by ON CONFLICT DO NOTHING against the PRIMARY KEY, not a JS check.
		expect(env.DB.rows('caretaker_player_bindings').length).toBe(1);
	});

	// ---- identifier hygiene -------------------------------------------------

	it('[case 11] Firebase UID is never used as the relationship business key', async () => {
		const env = createEnv();
		const { caretakerA, playerA } = await setup(env);
		const requestId = await createRequest(env, caretakerA.cookie, 'a@example.com', 'firebase-player-a');
		await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/approve`, { cookie: playerA.cookie });

		const binding = env.DB.rows<any>('caretaker_player_bindings')[0];
		expect(binding.caretaker_id).not.toBe('firebase-caretaker-a');
		expect(binding.player_id).not.toBe('firebase-player-a');
		expect(binding.caretaker_id).toBe(caretakerA.caretakerId);
		expect(binding.player_id).toBe(playerA.playerId);

		const listRes = await api(env, 'GET', '/v1/caretaker/players', { cookie: caretakerA.cookie });
		const body = JSON.stringify(listRes.json);
		expect(body).not.toContain('firebase-player-a');
		expect(body).not.toContain('firebase-caretaker-a');
	});
});

describe('email / display_name', () => {
	it('copies the verified email to the account at sign-up, with display_name from its local part', async () => {
		const env = createEnv();
		const playerId = await signUp(env, 'firebase-new-player', 'player', { email: 'new.player@example.com' });
		const caretakerId = await signUp(env, 'firebase-new-caretaker', 'caretaker', {
			email: 'new.caretaker@example.com',
		});
		expect(row(env, 'players', 'player_id', playerId)).toMatchObject({
			email: 'new.player@example.com',
			display_name: 'new.player',
		});
		expect(row(env, 'caretakers', 'caretaker_id', caretakerId)).toMatchObject({
			email: 'new.caretaker@example.com',
			display_name: 'new.caretaker',
		});
	});

	it('fills a missing email and display_name on the next sign-in', async () => {
		const env = createEnv();
		const playerId = await signUp(env, 'firebase-player-e', 'player');
		env.DB.db
			.prepare(`UPDATE players SET email = NULL, display_name = NULL WHERE player_id = ?`)
			.run(playerId);

		const token = await firebaseToken('firebase-player-e', { email: 'john.smith@example.com' });
		const res = await api(env, 'POST', '/v1/auth/session', { json: { idToken: token } });

		expect(res.status).toBe(200);
		expect(row(env, 'players', 'player_id', playerId)).toMatchObject({
			email: 'john.smith@example.com',
			display_name: 'john.smith',
		});
	});

	it('does not overwrite a display_name the account already has; the email still follows sign-in', async () => {
		const env = createEnv();
		const uid = 'firebase-renamed-player';
		const playerId = await signUp(env, uid, 'player', { email: 'first.email@example.com' });
		env.DB.db.prepare(`UPDATE players SET display_name = 'Custom Name' WHERE player_id = ?`).run(playerId);

		const token = await firebaseToken(uid, { email: 'changed.email@example.com' });
		await api(env, 'POST', '/v1/auth/session', { json: { idToken: token } });

		expect(row(env, 'players', 'player_id', playerId)).toMatchObject({
			email: 'changed.email@example.com',
			display_name: 'Custom Name',
		});
	});

	it('relationship API responses include email and displayName', async () => {
		const env = createEnv();
		await signUp(env, 'firebase-caretaker-y', 'caretaker', { email: 'carer@example.com' });
		const playerId = await signUp(env, 'firebase-player-y', 'player', { email: 'player.y@example.com' });
		const caretakerCookie = await sessionCookie(env, 'firebase-caretaker-y', 'caretaker', {
			email: 'carer@example.com',
		});
		const playerCookie = await sessionCookie(env, 'firebase-player-y', 'player', {
			email: 'player.y@example.com',
		});

		const create = await api(env, 'POST', '/v1/caretaker/player-requests', {
			cookie: caretakerCookie,
			json: { email: 'player.y@example.com' },
			googleAuthDeps: mockGoogleAuthDeps({ 'player.y@example.com': 'firebase-player-y' }),
		});
		const requestId = create.json.requestId as string;

		const list = await api(env, 'GET', '/v1/me/caretaker-requests', { cookie: playerCookie });
		expect(list.json.requests[0].caretaker.email).toBe('carer@example.com');
		expect(list.json.requests[0].caretaker.displayName).toBe('carer');

		await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/approve`, { cookie: playerCookie });
		const players = await api(env, 'GET', '/v1/caretaker/players', { cookie: caretakerCookie });
		expect(players.json.players[0].playerId).toBe(playerId);
		expect(players.json.players[0].email).toBe('player.y@example.com');
		expect(players.json.players[0].displayName).toBe('player.y');
	});

	it('Firebase UID never appears in relationship API responses', async () => {
		const env = createEnv();
		const caretakerUid = 'firebase-uid-should-not-leak-caretaker';
		const playerUid = 'firebase-uid-should-not-leak-player';
		await signUp(env, caretakerUid, 'caretaker', { email: 'carer2@example.com' });
		await signUp(env, playerUid, 'player', { email: 'player.z@example.com' });
		const caretakerCookie = await sessionCookie(env, caretakerUid, 'caretaker', {
			email: 'carer2@example.com',
		});
		const playerCookie = await sessionCookie(env, playerUid, 'player', { email: 'player.z@example.com' });

		const create = await api(env, 'POST', '/v1/caretaker/player-requests', {
			cookie: caretakerCookie,
			json: { email: 'player.z@example.com' },
			googleAuthDeps: mockGoogleAuthDeps({ 'player.z@example.com': playerUid }),
		});
		const requestId = create.json.requestId as string;

		const list = await api(env, 'GET', '/v1/me/caretaker-requests', { cookie: playerCookie });
		expect(JSON.stringify(list.json)).not.toContain(caretakerUid);
		expect(JSON.stringify(list.json)).not.toContain(playerUid);

		await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/approve`, { cookie: playerCookie });
		const players = await api(env, 'GET', '/v1/caretaker/players', { cookie: caretakerCookie });
		expect(JSON.stringify(players.json)).not.toContain(caretakerUid);
		expect(JSON.stringify(players.json)).not.toContain(playerUid);
	});
});
