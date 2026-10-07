/*
  Caretaker routes with a Firebase ID token (Authorization: Bearer), as the
  companion app calls them, alongside the website's session cookie. The same
  three steps as for Players: authenticate the identity, resolve its account
  (never creating one), require the Caretaker role.
*/
import { describe, expect, it } from 'vitest';
import {
	api,
	createEnv,
	firebaseToken,
	mockGoogleAuthDeps,
	sessionCookie,
	signUp,
	tokenWithOtherKey,
} from './helpers';

type TestEnv = ReturnType<typeof createEnv>;

/** A Caretaker and a verified Player, with the Caretaker's bearer token. */
async function setup(env: TestEnv) {
	const caretakerId = await signUp(env, 'uid-c', 'caretaker');
	const playerId = await signUp(env, 'uid-p', 'player', { email: 'p@example.com' });
	const token = await firebaseToken('uid-c');
	const googleAuthDeps = mockGoogleAuthDeps({ 'p@example.com': 'uid-p' });
	return { caretakerId, playerId, token, googleAuthDeps };
}

describe("Caretaker routes accept a Caretaker's Firebase token", () => {
	it('the whole link lifecycle works with the token alone', async () => {
		const env = createEnv();
		const { playerId, token, googleAuthDeps } = await setup(env);

		const created = await api(env, 'POST', '/v1/caretaker/player-requests', {
			token,
			json: { email: 'p@example.com' },
			googleAuthDeps,
		});
		expect(created.status).toBe(201);

		const cancelled = await api(
			env,
			'POST',
			`/v1/caretaker/player-requests/${created.json.requestId}/cancel`,
			{
				token,
			},
		);
		expect(cancelled.status).toBe(200);

		const again = await api(env, 'POST', '/v1/caretaker/player-requests', {
			token,
			json: { email: 'p@example.com' },
			googleAuthDeps,
		});
		const playerCookie = await sessionCookie(env, 'uid-p', 'player', { email: 'p@example.com' });
		const approved = await api(env, 'POST', `/v1/me/caretaker-requests/${again.json.requestId}/approve`, {
			cookie: playerCookie,
		});
		expect(approved.status).toBe(200);

		const players = await api(env, 'GET', '/v1/caretaker/players', { token });
		expect(players.status).toBe(200);
		expect(players.json.players.map((p: { playerId: string }) => p.playerId)).toEqual([playerId]);

		const removed = await api(env, 'DELETE', `/v1/caretaker/players/${playerId}`, { token });
		expect(removed.status).toBe(200);
		expect((await api(env, 'GET', '/v1/caretaker/players', { token })).json.players).toEqual([]);
	});

	it("still accepts the website's Caretaker cookie", async () => {
		const env = createEnv();
		await setup(env);
		const cookie = await sessionCookie(env, 'uid-c', 'caretaker');
		expect((await api(env, 'GET', '/v1/caretaker/players', { cookie })).status).toBe(200);
	});

	it("refuses a Player's token with 409 role_conflict", async () => {
		const env = createEnv();
		await setup(env);
		const res = await api(env, 'GET', '/v1/caretaker/players', { token: await firebaseToken('uid-p') });
		expect(res.status).toBe(409);
		expect(res.json.error).toBe('role_conflict');
	});

	it('says 403 account_required for a sign-in with no account, creating nothing', async () => {
		const env = createEnv();
		const res = await api(env, 'GET', '/v1/caretaker/players', { token: await firebaseToken('uid-new') });
		expect(res.status).toBe(403);
		expect(res.json.error).toBe('account_required');
		expect(env.DB.rows('accounts')).toHaveLength(0);
	});

	it.each([
		['an expired token', () => firebaseToken('uid-c', { expPast: true })],
		["another project's token", () => firebaseToken('uid-c', { aud: 'other-project' })],
		['a token signed by another key', () => tokenWithOtherKey('uid-c')],
	])('refuses %s with 401', async (_label, makeToken) => {
		const env = createEnv();
		await setup(env);
		const res = await api(env, 'GET', '/v1/caretaker/players', { token: await makeToken() });
		expect(res.status).toBe(401);
	});

	it('refuses a missing token and cookie with 401', async () => {
		const env = createEnv();
		expect((await api(env, 'GET', '/v1/caretaker/players')).status).toBe(401);
	});

	it("uses the token's account, not a Player cookie sent alongside it", async () => {
		const env = createEnv();
		const { token } = await setup(env);
		const playerCookie = await sessionCookie(env, 'uid-p', 'player', { email: 'p@example.com' });
		const res = await api(env, 'GET', '/v1/caretaker/players', { token, cookie: playerCookie });
		expect(res.status).toBe(200);
	});

	it("scopes a token to its own Caretaker: another Caretaker's link can't be removed", async () => {
		const env = createEnv();
		const { playerId, googleAuthDeps } = await setup(env);
		const ownerCookie = await sessionCookie(env, 'uid-c', 'caretaker');
		const req = await api(env, 'POST', '/v1/caretaker/player-requests', {
			cookie: ownerCookie,
			json: { email: 'p@example.com' },
			googleAuthDeps,
		});
		const playerCookie = await sessionCookie(env, 'uid-p', 'player', { email: 'p@example.com' });
		await api(env, 'POST', `/v1/me/caretaker-requests/${req.json.requestId}/approve`, {
			cookie: playerCookie,
		});

		await signUp(env, 'uid-c2', 'caretaker');
		const other = await firebaseToken('uid-c2');
		const res = await api(env, 'DELETE', `/v1/caretaker/players/${playerId}`, { token: other });
		expect(res.status).toBe(400);
		expect(env.DB.rows('caretaker_player_bindings')).toHaveLength(1);
	});
});
