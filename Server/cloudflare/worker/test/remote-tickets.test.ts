/*
  The Caretaker app's remote on the same Wi-Fi: the app gets a five-minute
  ticket, shows it to the headset, and the headset asks the server whether that
  Caretaker may drive the Player it is playing as.
*/
import { afterEach, describe, expect, it, vi } from 'vitest';
import { api, createEnv, firebaseToken, mockGoogleAuthDeps, sessionCookie, signUp } from './helpers';

type TestEnv = ReturnType<typeof createEnv>;

afterEach(() => vi.useRealTimers());

function at(ms: number) {
	vi.useFakeTimers({ toFake: ['Date'] });
	vi.setSystemTime(ms);
}
const T0 = Date.parse('2026-10-01T12:00:00.000Z');

/** A Player's own headset, linked and playing as them; returns its access token. */
async function playerHeadsetToken(env: TestEnv, uid: string, playerId: string) {
	const code = await api(env, 'POST', '/v1/device/authorizations', { json: { deviceName: 'Quest 3' } });
	await api(env, 'POST', `/v1/me/device-authorizations/${code.json.userCode}/approve`, {
		token: await firebaseToken(uid),
	});
	const issued = await api(env, 'POST', '/v1/device/token', { json: { deviceCode: code.json.deviceCode } });
	const session = await api(env, 'POST', '/v1/device/session', {
		token: issued.json.deviceCredential,
		json: { playerId },
	});
	expect(session.status).toBe(200);
	return session.json.accessToken as string;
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

async function ticketFor(env: TestEnv, caretakerUid: string) {
	const res = await api(env, 'POST', '/v1/caretaker/remote-tickets', { token: await firebaseToken(caretakerUid) });
	expect(res.status).toBe(201);
	expect(res.json.expiresIn).toBe(300);
	return res.json.ticket as string;
}

const verify = (env: TestEnv, headsetToken: string, ticket: unknown) =>
	api(env, 'POST', '/v1/device/remote-tickets/verify', { token: headsetToken, json: { ticket } });

describe('remote tickets', () => {
	it("a linked Caretaker's ticket is accepted by the Player's headset", async () => {
		const env = createEnv();
		const caretakerId = await signUp(env, 'uid-c', 'caretaker');
		const playerId = await signUp(env, 'uid-p', 'player', { email: 'p@example.com' });
		await link(env, 'uid-c', 'uid-p', 'p@example.com');
		const headset = await playerHeadsetToken(env, 'uid-p', playerId);

		const res = await verify(env, headset, await ticketFor(env, 'uid-c'));
		expect(res.status).toBe(200);
		expect(res.json).toEqual({ caretakerId });
	});

	it("a Caretaker who isn't linked to the Player is refused, and so is one unlinked later", async () => {
		const env = createEnv();
		await signUp(env, 'uid-c', 'caretaker');
		await signUp(env, 'uid-x', 'caretaker');
		const playerId = await signUp(env, 'uid-p', 'player', { email: 'p@example.com' });
		await link(env, 'uid-c', 'uid-p', 'p@example.com');
		const headset = await playerHeadsetToken(env, 'uid-p', playerId);

		const stranger = await verify(env, headset, await ticketFor(env, 'uid-x'));
		expect(stranger.status).toBe(403);
		expect(stranger.json.error).toBe('invalid_ticket');

		const ticket = await ticketFor(env, 'uid-c');
		const caretakerCookie = await sessionCookie(env, 'uid-c', 'caretaker');
		await api(env, 'DELETE', `/v1/caretaker/players/${playerId}`, { cookie: caretakerCookie });
		expect((await verify(env, headset, ticket)).json.error).toBe('invalid_ticket');
	});

	it('a ticket lasts five minutes', async () => {
		const env = createEnv();
		await signUp(env, 'uid-c', 'caretaker');
		const playerId = await signUp(env, 'uid-p', 'player', { email: 'p@example.com' });
		await link(env, 'uid-c', 'uid-p', 'p@example.com');
		at(T0);
		const headset = await playerHeadsetToken(env, 'uid-p', playerId);
		const ticket = await ticketFor(env, 'uid-c');

		at(T0 + 299_000);
		expect((await verify(env, headset, ticket)).status).toBe(200);
		at(T0 + 300_000);
		expect((await verify(env, headset, ticket)).json.error).toBe('invalid_ticket');
	});

	it("a changed ticket, an access token and a missing ticket are all refused; a ticket isn't an access token", async () => {
		const env = createEnv();
		await signUp(env, 'uid-c', 'caretaker');
		const playerId = await signUp(env, 'uid-p', 'player', { email: 'p@example.com' });
		await link(env, 'uid-c', 'uid-p', 'p@example.com');
		const headset = await playerHeadsetToken(env, 'uid-p', playerId);
		const ticket = await ticketFor(env, 'uid-c');

		const [payload, sig] = ticket.split('.');
		const flipped = `${payload}.${sig.startsWith('A') ? 'B' : 'A'}${sig.slice(1)}`;
		expect((await verify(env, headset, flipped)).json.error).toBe('invalid_ticket');
		expect((await verify(env, headset, headset)).json.error).toBe('invalid_ticket');
		expect((await verify(env, headset, undefined)).json.error).toBe('invalid_ticket');

		const asToken = await api(env, 'GET', '/v1/me/summary', { token: ticket });
		expect(asToken.status).toBe(403);
		expect(asToken.json.error).toBe('device_not_allowed');
	});

	it('only a Caretaker gets tickets, and only a headset can check one', async () => {
		const env = createEnv();
		await signUp(env, 'uid-c', 'caretaker');
		await signUp(env, 'uid-p', 'player');
		const asPlayer = await api(env, 'POST', '/v1/caretaker/remote-tickets', { token: await firebaseToken('uid-p') });
		expect(asPlayer.status).toBe(409);
		expect(asPlayer.json.error).toBe('role_conflict');

		const ticket = await ticketFor(env, 'uid-c');
		const noHeadset = await api(env, 'POST', '/v1/device/remote-tickets/verify', { json: { ticket } });
		expect(noHeadset.status).toBe(401);
	});
});
