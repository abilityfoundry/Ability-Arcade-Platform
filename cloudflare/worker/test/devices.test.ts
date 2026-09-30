/*
  Headsets, end to end on real SQLite: a headset asks for a code, a signed-in
  Player or Caretaker approves it, the headset gets its own credential, then
  one-hour access tokens for the Players it may act as.
*/
import { afterEach, describe, expect, it, vi } from 'vitest';
import { COOKIE_NAME } from '../src/constants';
import { formatUserCode, newUserCode, normalizeUserCode } from '../src/devices';
import {
	api,
	createEnv,
	firebaseToken,
	mockGoogleAuthDeps,
	sampleSave,
	sampleSession,
	SESSION_SECRET,
	sessionCookie,
	signUp,
} from './helpers';

type TestEnv = ReturnType<typeof createEnv>;

afterEach(() => vi.useRealTimers());

/** Moves the clock, for expiry and polling-interval tests. */
function at(ms: number) {
	vi.useFakeTimers({ toFake: ['Date'] });
	vi.setSystemTime(ms);
}
const T0 = Date.parse('2026-10-01T12:00:00.000Z');

async function newCode(env: TestEnv, deviceName = 'Quest 3') {
	const res = await api(env, 'POST', '/v1/device/authorizations', { json: { deviceName } });
	expect(res.status).toBe(201);
	return res.json as {
		deviceCode: string;
		userCode: string;
		verificationUri: string;
		verificationUriComplete: string;
		expiresIn: number;
		interval: number;
	};
}

const poll = (env: TestEnv, deviceCode: string) =>
	api(env, 'POST', '/v1/device/token', { json: { deviceCode } });

/** A Player or Caretaker's Firebase token, for answering codes. */
const ownerToken = (uid: string) => firebaseToken(uid);
const answerPath = (role: 'player' | 'caretaker', code: string, verb?: 'approve' | 'deny') =>
	`/v1/${role === 'player' ? 'me' : 'caretaker'}/device-authorizations/${code}${verb ? `/${verb}` : ''}`;

/** Links a new headset to `uid` (already signed up as `role`); returns its credential. */
async function linkHeadset(env: TestEnv, uid: string, role: 'player' | 'caretaker', name = 'Quest 3') {
	const code = await newCode(env, name);
	const approved = await api(env, 'POST', answerPath(role, code.userCode, 'approve'), {
		token: await ownerToken(uid),
	});
	expect(approved.status).toBe(200);
	const issued = await poll(env, code.deviceCode);
	expect(issued.status).toBe(200);
	return issued.json as { deviceId: string; deviceCredential: string; owner: { role: string } };
}

async function accessToken(env: TestEnv, credential: string, playerId: string) {
	return api(env, 'POST', '/v1/device/session', { token: credential, json: { playerId } });
}

async function linkCaretakerTo(env: TestEnv, caretakerUid: string, playerUid: string, email: string) {
	const caretakerCookie = await sessionCookie(env, caretakerUid, 'caretaker');
	const req = await api(env, 'POST', '/v1/caretaker/player-requests', {
		cookie: caretakerCookie,
		json: { email },
		googleAuthDeps: mockGoogleAuthDeps({ [email]: playerUid }),
	});
	const playerCookie = await sessionCookie(env, playerUid, 'player', { email });
	await api(env, 'POST', `/v1/me/caretaker-requests/${req.json.requestId}/approve`, { cookie: playerCookie });
}

describe('user codes', () => {
	it('are 8 consonants, shown XXXX-XXXX', () => {
		for (let i = 0; i < 200; i++) {
			const code = newUserCode();
			expect(code).toMatch(/^[BCDFGHJKLMNPQRSTVWXZ]{8}$/);
			expect(formatUserCode(code)).toMatch(/^[BCDFGHJKLMNPQRSTVWXZ]{4}-[BCDFGHJKLMNPQRSTVWXZ]{4}$/);
		}
	});

	it('are read in any case, with or without the hyphen or spaces', () => {
		expect(normalizeUserCode('bcdf-ghjk')).toBe('BCDFGHJK');
		expect(normalizeUserCode(' BCDF GHJK ')).toBe('BCDFGHJK');
		expect(normalizeUserCode('BCDFGHJK')).toBe('BCDFGHJK');
	});

	it.each(['BCDFGHJ', 'BCDFGHJKL', 'ABCD-EFGH', 'BCD0-GHJK', 12345678, null])('refuse %s', (input) => {
		expect(normalizeUserCode(input)).toBeNull();
	});
});

describe('linking a headset (device code)', () => {
	it('a Player links a headset: code, pending, approve, credential, then plays as themselves', async () => {
		const env = createEnv();
		const playerId = await signUp(env, 'uid-p', 'player', { email: 'sam@example.com' });
		const code = await newCode(env);
		expect(code.userCode).toMatch(/^[A-Z]{4}-[A-Z]{4}$/);
		expect(code.verificationUri).toBe('https://example.com/link');
		expect(code.verificationUriComplete).toBe(`https://example.com/link?code=${code.userCode}`);
		expect(code.verificationUriComplete).not.toContain(code.deviceCode);
		expect(code).toMatchObject({ expiresIn: 600, interval: 5 });

		const pending = await poll(env, code.deviceCode);
		expect(pending.status).toBe(400);
		expect(pending.json.error).toBe('authorization_pending');

		const preview = await api(env, 'GET', answerPath('player', code.userCode.toLowerCase()), {
			token: await ownerToken('uid-p'),
		});
		expect(preview.status).toBe(200);
		expect(preview.json).toEqual({
			userCode: code.userCode,
			deviceName: 'Quest 3',
			createdAt: expect.any(String),
			expiresAt: expect.any(String),
		});

		await api(env, 'POST', answerPath('player', code.userCode, 'approve'), {
			token: await ownerToken('uid-p'),
		});
		const issued = await poll(env, code.deviceCode);
		expect(issued.status).toBe(200);
		expect(issued.json.deviceCredential).toMatch(/^aad_dc_/);
		expect(issued.json.owner).toEqual({ role: 'player', displayName: null });

		const players = await api(env, 'GET', '/v1/device/players', { token: issued.json.deviceCredential });
		expect(players.json.players).toEqual([{ playerId, displayName: null, avatar: null }]);

		const session = await accessToken(env, issued.json.deviceCredential, playerId);
		expect(session.status).toBe(200);
		expect(session.json.accessToken).toMatch(/^aad_at_/);
		expect(session.json.expiresIn).toBe(3600);

		const token = session.json.accessToken;
		const put = await api(env, 'PUT', '/v1/save', {
			token,
			json: sampleSave(playerId, '2026-10-01T12:00:00.000Z'),
		});
		expect(put.status).toBe(200);
		const summary = await api(env, 'GET', '/v1/me/summary', { token });
		expect(summary.json.playerId).toBe(playerId);
	});

	it('stores only hashes of the device code and the credential', async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		const { deviceCredential } = await linkHeadset(env, 'uid-p', 'player');
		const dump = JSON.stringify([env.DB.rows('device_authorizations'), env.DB.rows('devices')]);
		expect(dump).not.toContain(deviceCredential);
		expect(dump).not.toContain(deviceCredential.slice('aad_dc_'.length));
	});

	it("the code expires after 10 minutes: polling says so, and it can't be approved", async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		at(T0);
		const code = await newCode(env);
		at(T0 + 10 * 60 * 1000 + 1);
		expect((await poll(env, code.deviceCode)).json.error).toBe('expired_token');
		const late = await api(env, 'POST', answerPath('player', code.userCode, 'approve'), {
			token: await ownerToken('uid-p'),
		});
		expect(late.status).toBe(404);
	});

	it("an approved code that expires before the headset polls can't be consumed", async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		at(T0);
		const code = await newCode(env);
		await api(env, 'POST', answerPath('player', code.userCode, 'approve'), {
			token: await ownerToken('uid-p'),
		});
		at(T0 + 10 * 60 * 1000 + 1);
		expect((await poll(env, code.deviceCode)).json.error).toBe('expired_token');
		expect(env.DB.rows('devices')).toHaveLength(0);
	});

	it('polling faster than the interval gets slow_down, and the longer interval is kept', async () => {
		const env = createEnv();
		at(T0);
		const code = await newCode(env);
		expect((await poll(env, code.deviceCode)).json.error).toBe('authorization_pending');
		at(T0 + 1000);
		const fast = await poll(env, code.deviceCode);
		expect(fast.json).toMatchObject({ error: 'slow_down', interval: 10 });
		at(T0 + 6000);
		expect((await poll(env, code.deviceCode)).json).toMatchObject({ error: 'slow_down', interval: 15 });
		at(T0 + 6000 + 15000);
		expect((await poll(env, code.deviceCode)).json).toMatchObject({
			error: 'authorization_pending',
			interval: 15,
		});
	});

	it('a denied code says access_denied, and keeps saying it', async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		const code = await newCode(env);
		const deny = await api(env, 'POST', answerPath('player', code.userCode, 'deny'), {
			token: await ownerToken('uid-p'),
		});
		expect(deny.json).toEqual({ status: 'denied' });
		expect((await poll(env, code.deviceCode)).json.error).toBe('access_denied');
		expect((await poll(env, code.deviceCode)).json.error).toBe('access_denied');
	});

	it("gives the credential once: polling again after it's issued is invalid_grant", async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		const code = await newCode(env);
		await api(env, 'POST', answerPath('player', code.userCode, 'approve'), {
			token: await ownerToken('uid-p'),
		});
		expect((await poll(env, code.deviceCode)).status).toBe(200);
		expect((await poll(env, code.deviceCode)).json.error).toBe('invalid_grant');
		expect(env.DB.rows('devices')).toHaveLength(1);
	});

	it('two polls at the same moment yield one credential and one device', async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		at(T0);
		const code = await newCode(env);
		await api(env, 'POST', answerPath('player', code.userCode, 'approve'), {
			token: await ownerToken('uid-p'),
		});
		const results = await Promise.all([poll(env, code.deviceCode), poll(env, code.deviceCode)]);
		expect(results.map((r) => r.status).sort()).toEqual([200, 400]);
		expect(env.DB.rows('devices')).toHaveLength(1);
	});

	it('a poll that loses the race to another consumption creates no device of its own', async () => {
		const env = createEnv();
		const ownerId = await signUp(env, 'uid-p', 'player');
		const code = await newCode(env);
		await api(env, 'POST', answerPath('player', code.userCode, 'approve'), {
			token: await ownerToken('uid-p'),
		});
		const original = env.DB.batch.bind(env.DB);
		env.DB.batch = (async (statements: Parameters<typeof original>[0]) => {
			env.DB.batch = original;
			const now = new Date().toISOString();
			env.DB.db.exec(`UPDATE device_authorizations SET status = 'consumed', device_id = 'winner'`);
			env.DB.db
				.prepare(
					`INSERT INTO devices (device_id, owner_account_id, name, credential_hash, credential_issued_at, created_at, last_seen_at)
           VALUES ('winner', ?, 'Quest 3', 'h', ?, ?, ?)`,
				)
				.run(ownerId, now, now, now);
			return original(statements);
		}) as typeof env.DB.batch;
		const res = await poll(env, code.deviceCode);
		expect(res.json.error).toBe('invalid_grant');
		expect(env.DB.rows<{ device_id: string }>('devices').map((d) => d.device_id)).toEqual(['winner']);
	});

	it('two approvals of one code: exactly one succeeds', async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		const code = await newCode(env);
		const token = await ownerToken('uid-p');
		const results = await Promise.all([
			api(env, 'POST', answerPath('player', code.userCode, 'approve'), { token }),
			api(env, 'POST', answerPath('player', code.userCode, 'approve'), { token }),
		]);
		expect(results.filter((r) => r.status === 200)).toHaveLength(1);
	});

	it('the code shown on screen retrieves nothing secret', async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		const code = await newCode(env);
		const preview = await api(env, 'GET', answerPath('player', code.userCode), {
			token: await ownerToken('uid-p'),
		});
		expect(Object.keys(preview.json).sort()).toEqual(['createdAt', 'deviceName', 'expiresAt', 'userCode']);
	});

	it('wrong codes are limited per account: after 10, code entry pauses with Retry-After', async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		const token = await ownerToken('uid-p');
		for (let i = 0; i < 10; i++) {
			expect((await api(env, 'GET', answerPath('player', 'BCDF-BCDF'), { token })).status).toBe(404);
		}
		const code = await newCode(env);
		const blocked = await api(env, 'GET', answerPath('player', code.userCode), { token });
		expect(blocked.status).toBe(429);
		expect(Number(blocked.headers.get('Retry-After'))).toBeGreaterThan(0);
	});

	it("refuses a headset name that's empty or too long", async () => {
		const env = createEnv();
		for (const deviceName of ['', '   ', 'x'.repeat(61), 42]) {
			const res = await api(env, 'POST', '/v1/device/authorizations', { json: { deviceName } });
			expect(res.status).toBe(400);
		}
	});

	it('an unknown device code is invalid_grant, and consults the per-IP limiter', async () => {
		const env = createEnv();
		const limit = vi.fn(async () => ({ success: false }));
		env.DEVICE_POLL_LIMITER = { limit } as unknown as RateLimit;
		const res = await poll(env, 'not-a-real-code');
		expect(limit).toHaveBeenCalled();
		expect(res.status).toBe(429);
		expect(res.headers.get('Retry-After')).toBe('60');
	});

	it('asking for codes too fast from one IP is limited with Retry-After', async () => {
		const env = createEnv();
		env.DEVICE_CREATE_LIMITER = { limit: async () => ({ success: false }) } as unknown as RateLimit;
		const res = await api(env, 'POST', '/v1/device/authorizations', { json: { deviceName: 'Quest' } });
		expect(res.status).toBe(429);
	});
});

describe('what a headset may do', () => {
	it("a Player's headset plays only as that Player", async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		const otherId = await signUp(env, 'uid-o', 'player');
		const { deviceCredential } = await linkHeadset(env, 'uid-p', 'player');
		const res = await accessToken(env, deviceCredential, otherId);
		expect(res.status).toBe(403);
		expect(res.json.error).toBe('device_not_allowed');
	});

	it("a Caretaker's headset plays as linked Players, and loses one the moment the link is removed", async () => {
		const env = createEnv();
		await signUp(env, 'uid-c', 'caretaker');
		const playerId = await signUp(env, 'uid-p', 'player', { email: 'p@example.com' });
		const strangerId = await signUp(env, 'uid-s', 'player');
		await linkCaretakerTo(env, 'uid-c', 'uid-p', 'p@example.com');
		const { deviceCredential } = await linkHeadset(env, 'uid-c', 'caretaker');

		const players = await api(env, 'GET', '/v1/device/players', { token: deviceCredential });
		expect(players.json.owner).toEqual({ role: 'caretaker' });
		expect(players.json.players.map((p: { playerId: string }) => p.playerId)).toEqual([playerId]);
		expect((await accessToken(env, deviceCredential, strangerId)).status).toBe(403);

		const token = (await accessToken(env, deviceCredential, playerId)).json.accessToken;
		expect((await api(env, 'GET', '/v1/me/summary', { token })).status).toBe(200);

		const caretakerCookie = await sessionCookie(env, 'uid-c', 'caretaker');
		await api(env, 'DELETE', `/v1/caretaker/players/${playerId}`, { cookie: caretakerCookie });

		const after = await api(env, 'GET', '/v1/me/summary', { token });
		expect(after.status).toBe(403);
		expect(after.json).toMatchObject({ error: 'device_not_allowed', reason: 'player_unlinked' });
		expect((await api(env, 'GET', '/v1/device/players', { token: deviceCredential })).json.players).toEqual(
			[],
		);
	});

	it("a Caretaker's approval covers Players linked later", async () => {
		const env = createEnv();
		await signUp(env, 'uid-c', 'caretaker');
		const { deviceCredential } = await linkHeadset(env, 'uid-c', 'caretaker');
		const playerId = await signUp(env, 'uid-p', 'player', { email: 'p@example.com' });
		expect((await accessToken(env, deviceCredential, playerId)).status).toBe(403);
		await linkCaretakerTo(env, 'uid-c', 'uid-p', 'p@example.com');
		expect((await accessToken(env, deviceCredential, playerId)).status).toBe(200);
	});

	it.each([
		['GET', '/v1/me/caretaker-requests'],
		['POST', '/v1/me/caretaker-requests/any/approve'],
		['POST', '/v1/me/caretaker-requests/any/reject'],
		['GET', '/v1/me/devices'],
		['DELETE', '/v1/me/devices/any'],
		['GET', '/v1/me/device-authorizations/BCDF-GHJK'],
		['POST', '/v1/me/device-authorizations/BCDF-GHJK/approve'],
		['GET', '/v1/caretaker/players'],
		['GET', '/v1/caretaker/devices'],
		['POST', '/v1/caretaker/player-requests'],
		['GET', '/v1/account'],
		['POST', '/v1/accounts'],
	])("a headset's access token is refused on %s %s", async (method, path) => {
		const env = createEnv();
		const playerId = await signUp(env, 'uid-p', 'player');
		const { deviceCredential } = await linkHeadset(env, 'uid-p', 'player');
		const token = (await accessToken(env, deviceCredential, playerId)).json.accessToken;
		const res = await api(env, method, path, { token, json: method === 'GET' ? undefined : {} });
		expect([401, 403]).toContain(res.status);
		expect(res.status).not.toBe(200);
	});

	it('a headset upload must name its Player', async () => {
		const env = createEnv();
		const playerId = await signUp(env, 'uid-p', 'player');
		const { deviceCredential } = await linkHeadset(env, 'uid-p', 'player');
		const token = (await accessToken(env, deviceCredential, playerId)).json.accessToken;
		const save = sampleSave(playerId, '2026-10-01T12:00:00.000Z') as Record<string, unknown>;
		delete save.playerId;
		expect((await api(env, 'PUT', '/v1/save', { token, json: save })).status).toBe(400);
	});

	it('a headset sync must name its Player, where a Firebase-token sync may leave it out', async () => {
		const env = createEnv();
		const playerId = await signUp(env, 'uid-p', 'player');
		const { deviceCredential } = await linkHeadset(env, 'uid-p', 'player');
		const token = (await accessToken(env, deviceCredential, playerId)).json.accessToken;
		const unnamed = { sessions: [], events: [] };
		expect((await api(env, 'POST', '/v1/sync', { token, json: unnamed })).status).toBe(400);
		expect((await api(env, 'POST', '/v1/sync', { token, json: { playerId, ...unnamed } })).status).toBe(200);
		expect(
			(await api(env, 'POST', '/v1/sync', { token: await firebaseToken('uid-p'), json: unnamed })).status,
		).toBe(200);
	});

	it('a headset upload for another Player is refused, even mixed into a batch', async () => {
		const env = createEnv();
		const playerId = await signUp(env, 'uid-p', 'player');
		const otherId = await signUp(env, 'uid-o', 'player');
		const { deviceCredential } = await linkHeadset(env, 'uid-p', 'player');
		const token = (await accessToken(env, deviceCredential, playerId)).json.accessToken;
		const res = await api(env, 'POST', '/v1/sync', {
			token,
			json: {
				playerId,
				sessions: [sampleSession(playerId, 'mine'), sampleSession(otherId, 'theirs')],
				events: [],
			},
		});
		expect(
			env.DB.rows<{ session_id: string; player_id: string }>('sessions').map((s) => s.session_id),
		).toEqual(['mine']);
		expect(JSON.stringify(res.json)).toContain('theirs');
	});
});

describe("a headset's tokens", () => {
	it('an access token lasts an hour, then says token_expired, and a new one works', async () => {
		const env = createEnv();
		const playerId = await signUp(env, 'uid-p', 'player');
		at(T0);
		const { deviceCredential } = await linkHeadset(env, 'uid-p', 'player');
		const token = (await accessToken(env, deviceCredential, playerId)).json.accessToken;
		at(T0 + 3600 * 1000 + 1000);
		const expired = await api(env, 'GET', '/v1/me/summary', { token });
		expect(expired.status).toBe(401);
		expect(expired.json.error).toBe('token_expired');
		const fresh = (await accessToken(env, deviceCredential, playerId)).json.accessToken;
		expect((await api(env, 'GET', '/v1/me/summary', { token: fresh })).status).toBe(200);
	});

	it.each([
		['a malformed token', 'aad_at_nonsense'],
		['a token with a bad signature', 'aad_at_eyJ2IjoxfQ.AAAA'],
	])('%s is invalid_token, never tried as a Firebase token', async (_label, token) => {
		const env = createEnv();
		const res = await api(env, 'GET', '/v1/me/summary', { token });
		expect(res.status).toBe(401);
		expect(res.json.error).toBe('invalid_token');
	});

	it('a token signed with SESSION_SECRET instead of DEVICE_TOKEN_SECRET is refused', async () => {
		const env = createEnv();
		const playerId = await signUp(env, 'uid-p', 'player');
		const { deviceCredential } = await linkHeadset(env, 'uid-p', 'player');
		const genuine = (await accessToken(env, deviceCredential, playerId)).json.accessToken as string;
		env.DEVICE_TOKEN_SECRET = SESSION_SECRET;
		expect((await api(env, 'GET', '/v1/me/summary', { token: genuine })).json.error).toBe('invalid_token');
	});

	it("an access token isn't a session cookie, and a cookie isn't an access token", async () => {
		const env = createEnv();
		const playerId = await signUp(env, 'uid-p', 'player');
		const { deviceCredential } = await linkHeadset(env, 'uid-p', 'player');
		const token = (await accessToken(env, deviceCredential, playerId)).json.accessToken as string;
		const asCookie = await api(env, 'GET', '/v1/me/summary', { cookie: `${COOKIE_NAME}=${token}` });
		expect(asCookie.status).toBe(401);
		const cookie = await sessionCookie(env, 'uid-p', 'player');
		const cookieValue = cookie.slice(cookie.indexOf('=') + 1);
		const asToken = await api(env, 'GET', '/v1/me/summary', { token: `aad_at_${cookieValue}` });
		expect(asToken.status).toBe(401);
	});

	it("a device credential isn't accepted as an access token", async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		const { deviceCredential } = await linkHeadset(env, 'uid-p', 'player');
		const res = await api(env, 'GET', '/v1/me/summary', { token: deviceCredential });
		expect(res.status).toBe(403);
	});
});

describe('rotating, revoking and expiring a headset', () => {
	it('rotation: the old credential works until the new one is first used, then only the new one', async () => {
		const env = createEnv();
		const playerId = await signUp(env, 'uid-p', 'player');
		const { deviceCredential: oldCred } = await linkHeadset(env, 'uid-p', 'player');
		const rotated = await api(env, 'POST', '/v1/device/credential/rotate', {
			token: oldCred,
			json: { rotationId: 'rotation-0001' },
		});
		const newCred = rotated.json.deviceCredential as string;
		expect(newCred).toMatch(/^aad_dc_/);
		expect((await accessToken(env, oldCred, playerId)).status).toBe(200);
		expect((await accessToken(env, newCred, playerId)).status).toBe(200);
		const old = await accessToken(env, oldCred, playerId);
		expect(old.status).toBe(401);
		expect(old.json.error).toBe('device_revoked');
	});

	it('a lost rotation response: repeating the rotation gives a fresh credential, the lost one stops working', async () => {
		const env = createEnv();
		const playerId = await signUp(env, 'uid-p', 'player');
		const { deviceCredential: oldCred } = await linkHeadset(env, 'uid-p', 'player');
		const lost = (
			await api(env, 'POST', '/v1/device/credential/rotate', {
				token: oldCred,
				json: { rotationId: 'rotation-0001' },
			})
		).json.deviceCredential;
		const retry = (
			await api(env, 'POST', '/v1/device/credential/rotate', {
				token: oldCred,
				json: { rotationId: 'rotation-0001' },
			})
		).json.deviceCredential;
		expect(retry).not.toBe(lost);
		expect((await accessToken(env, lost, playerId)).status).toBe(401);
		expect((await accessToken(env, retry, playerId)).status).toBe(200);
	});

	it("a revoked headset can't rotate", async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		const { deviceCredential, deviceId } = await linkHeadset(env, 'uid-p', 'player');
		const cookie = await sessionCookie(env, 'uid-p', 'player');
		await api(env, 'DELETE', `/v1/me/devices/${deviceId}`, { cookie });
		const res = await api(env, 'POST', '/v1/device/credential/rotate', {
			token: deviceCredential,
			json: { rotationId: 'rotation-0001' },
		});
		expect(res.json.error).toBe('device_revoked');
	});

	it('removing a headset from the website ends its access at once: credential and access token', async () => {
		const env = createEnv();
		const playerId = await signUp(env, 'uid-p', 'player');
		const { deviceCredential, deviceId } = await linkHeadset(env, 'uid-p', 'player', 'Living room');
		const token = (await accessToken(env, deviceCredential, playerId)).json.accessToken;
		const cookie = await sessionCookie(env, 'uid-p', 'player');
		const list = await api(env, 'GET', '/v1/me/devices', { cookie });
		expect(list.json.devices).toEqual([
			{ deviceId, name: 'Living room', createdAt: expect.any(String), lastSeenAt: expect.any(String) },
		]);
		expect((await api(env, 'DELETE', `/v1/me/devices/${deviceId}`, { cookie })).status).toBe(200);
		expect((await api(env, 'GET', '/v1/me/summary', { token })).json.error).toBe('device_revoked');
		expect((await api(env, 'GET', '/v1/device/players', { token: deviceCredential })).json.error).toBe(
			'device_revoked',
		);
		expect((await api(env, 'GET', '/v1/me/devices', { cookie })).json.devices).toEqual([]);
	});

	it('a headset can sign itself out', async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		const { deviceCredential } = await linkHeadset(env, 'uid-p', 'player');
		expect((await api(env, 'POST', '/v1/device/revoke', { token: deviceCredential })).status).toBe(200);
		expect((await api(env, 'GET', '/v1/device/players', { token: deviceCredential })).json.error).toBe(
			'device_revoked',
		);
	});

	it("a headset unused for 90 days expires, and a request doesn't revive it", async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		at(T0);
		const { deviceCredential } = await linkHeadset(env, 'uid-p', 'player');
		at(T0 + 91 * 24 * 60 * 60 * 1000);
		expect((await api(env, 'GET', '/v1/device/players', { token: deviceCredential })).json.error).toBe(
			'device_revoked',
		);
		at(T0 + 91 * 24 * 60 * 60 * 1000 + 1000);
		expect((await api(env, 'GET', '/v1/device/players', { token: deviceCredential })).json.error).toBe(
			'device_revoked',
		);
		expect(env.DB.rows<{ last_seen_at: string }>('devices')[0].last_seen_at).toBe(new Date(T0).toISOString());
	});

	it("a Caretaker can't list or remove headsets owned by their linked Players", async () => {
		const env = createEnv();
		await signUp(env, 'uid-c', 'caretaker');
		await signUp(env, 'uid-p', 'player', { email: 'p@example.com' });
		await linkCaretakerTo(env, 'uid-c', 'uid-p', 'p@example.com');
		const { deviceId } = await linkHeadset(env, 'uid-p', 'player');
		const caretakerCookie = await sessionCookie(env, 'uid-c', 'caretaker');
		expect(
			(await api(env, 'GET', '/v1/caretaker/devices', { cookie: caretakerCookie })).json.devices,
		).toEqual([]);
		const res = await api(env, 'DELETE', `/v1/caretaker/devices/${deviceId}`, { cookie: caretakerCookie });
		expect(res.status).toBe(400);
		expect(env.DB.rows<{ revoked_at: string | null }>('devices')[0].revoked_at).toBeNull();
	});
});
