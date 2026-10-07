/*
  Avatars end to end on real SQLite: choosing a built-in picture, uploading
  a photo, replacing and removing it, who may see a photo, a Caretaker
  setting a linked Player's avatar, the headset's view, and the limits.
*/
import { describe, expect, it } from 'vitest';
import { avatarObjectKey, setAvatarPhoto } from '../src/avatars';
import { api, avatarFixture, createEnv, firebaseToken, mockGoogleAuthDeps, sessionCookie, signUp } from './helpers';

type TestEnv = ReturnType<typeof createEnv>;

const JPEG = { 'Content-Type': 'image/jpeg' };

async function requestLink(env: TestEnv, caretakerUid: string, playerUid: string, email: string) {
	const req = await api(env, 'POST', '/v1/caretaker/player-requests', {
		token: await firebaseToken(caretakerUid),
		json: { email },
		googleAuthDeps: mockGoogleAuthDeps({ [email]: playerUid }),
	});
	return req.json.requestId as string;
}

async function approve(env: TestEnv, playerUid: string, requestId: string) {
	await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/approve`, {
		token: await firebaseToken(playerUid),
	});
}

/** Player "p" and Caretaker "c", not linked. */
async function people(env: TestEnv) {
	const playerId = await signUp(env, 'p', 'player', { email: 'p@example.com' });
	const caretakerId = await signUp(env, 'c', 'caretaker');
	return {
		playerId,
		caretakerId,
		player: await firebaseToken('p'),
		caretaker: await firebaseToken('c'),
	};
}

async function linked(env: TestEnv) {
	const who = await people(env);
	await approve(env, 'p', await requestLink(env, 'c', 'p', 'p@example.com'));
	return who;
}

async function uploadPhoto(env: TestEnv, token: string, path = '/v1/me/avatar') {
	return api(env, 'PUT', path, { token, headers: JPEG, body: avatarFixture('photo-256.jpg') });
}

async function headset(env: TestEnv, approverUid: string, role: 'me' | 'caretaker', playerId: string) {
	const code = (await api(env, 'POST', '/v1/device/authorizations', { json: { deviceName: 'Clinic 1' } })).json;
	await api(env, 'POST', `/v1/${role}/device-authorizations/${code.userCode}/approve`, {
		token: await firebaseToken(approverUid),
	});
	const credential = (await api(env, 'POST', '/v1/device/token', { json: { deviceCode: code.deviceCode } })).json
		.deviceCredential as string;
	const accessToken = (await api(env, 'POST', '/v1/device/session', { token: credential, json: { playerId } }))
		.json.accessToken as string;
	return { credential, accessToken };
}

describe('built-in pictures', () => {
	it('a new account has no avatar; choosing one shows on the account', async () => {
		const env = createEnv();
		const { player } = await people(env);
		expect((await api(env, 'GET', '/v1/account', { token: player })).json.avatar).toBeNull();

		const set = await api(env, 'PUT', '/v1/me/avatar', { token: player, json: { preset: 3 } });
		expect(set.status).toBe(200);
		expect(set.json.avatar).toEqual({ kind: 'preset', preset: 3 });
		expect((await api(env, 'GET', '/v1/account', { token: player })).json.avatar).toEqual({
			kind: 'preset',
			preset: 3,
		});
	});

	it('refuses a number outside 1-5, a non-number, and other fields', async () => {
		const env = createEnv();
		const { player } = await people(env);
		for (const json of [{ preset: 0 }, { preset: 6 }, { preset: 2.5 }, { preset: '2' }, {}, { preset: 1, url: 'x' }]) {
			const res = await api(env, 'PUT', '/v1/me/avatar', { token: player, json });
			expect(res.status).toBe(400);
		}
	});

	it('a Caretaker sets their own, on their own route only', async () => {
		const env = createEnv();
		const { caretaker, player } = await people(env);
		const res = await api(env, 'PUT', '/v1/caretaker/avatar', { token: caretaker, json: { preset: 5 } });
		expect(res.json.avatar).toEqual({ kind: 'preset', preset: 5 });
		expect((await api(env, 'PUT', '/v1/me/avatar', { token: caretaker, json: { preset: 1 } })).status).toBe(409);
		expect((await api(env, 'PUT', '/v1/caretaker/avatar', { token: player, json: { preset: 1 } })).status).toBe(
			409,
		);
	});

	it('works with the website session cookie', async () => {
		const env = createEnv();
		await people(env);
		const cookie = await sessionCookie(env, 'p', 'player', { email: 'p@example.com' });
		const res = await api(env, 'PUT', '/v1/me/avatar', { cookie, json: { preset: 2 } });
		expect(res.json.avatar).toEqual({ kind: 'preset', preset: 2 });
	});
});

describe('photos', () => {
	it('uploads a photo, stores it without its metadata, and serves it to the owner', async () => {
		const env = createEnv();
		const { player, playerId } = await people(env);
		const res = await uploadPhoto(env, player);
		expect(res.status).toBe(200);
		expect(res.json.avatar.kind).toBe('photo');
		const url: string = res.json.avatar.url;
		expect(url).toMatch(/^\/v1\/avatars\/[0-9a-f-]{36}$/);

		const key = avatarObjectKey(playerId, url.split('/').pop()!);
		const stored = env.AVATARS.bytes(key)!;
		expect(Buffer.from(stored).includes(Buffer.from('Exif'))).toBe(false);
		expect(Buffer.from(stored).includes(Buffer.from('TestPhone'))).toBe(false);
		const object = await env.AVATARS.get(key);
		expect(object?.httpMetadata?.contentType).toBe('image/jpeg');
		expect(object?.customMetadata).toEqual({ accountId: playerId });

		const got = await api(env, 'GET', url, { token: player });
		expect(got.status).toBe(200);
		expect(got.headers.get('Content-Type')).toBe('image/jpeg');
		expect(got.headers.get('Cache-Control')).toBe('private, max-age=86400');
		expect(got.headers.get('X-Content-Type-Options')).toBe('nosniff');
		expect(Buffer.from(got.bytes).equals(Buffer.from(stored))).toBe(true);
		expect((await api(env, 'GET', '/v1/account', { token: player })).json.avatar).toEqual({ kind: 'photo', url });
	});

	it('accepts WebP and PNG, and a Content-Type with parameters', async () => {
		const env = createEnv();
		const { player } = await people(env);
		const webp = await api(env, 'PUT', '/v1/me/avatar', {
			token: player,
			headers: { 'Content-Type': 'image/webp' },
			body: avatarFixture('photo-256.webp'),
		});
		expect(webp.json.avatar.kind).toBe('photo');
		const png = await api(env, 'PUT', '/v1/me/avatar', {
			token: player,
			headers: { 'Content-Type': 'Image/PNG; charset=binary' },
			body: avatarFixture('photo-128.png'),
		});
		expect(png.json.avatar.kind).toBe('photo');
	});

	it('a new photo, a built-in picture, or removing the avatar deletes the old photo', async () => {
		const env = createEnv();
		const { player, playerId } = await people(env);
		const first = (await uploadPhoto(env, player)).json.avatar.url as string;
		const second = (await uploadPhoto(env, player)).json.avatar.url as string;
		expect(second).not.toBe(first);
		expect(env.AVATARS.keys()).toEqual([avatarObjectKey(playerId, second.split('/').pop()!)]);
		expect((await api(env, 'GET', first, { token: player })).status).toBe(404);

		await api(env, 'PUT', '/v1/me/avatar', { token: player, json: { preset: 1 } });
		expect(env.AVATARS.keys()).toEqual([]);
		expect((await api(env, 'GET', second, { token: player })).status).toBe(404);

		await uploadPhoto(env, player);
		const removed = await api(env, 'DELETE', '/v1/me/avatar', { token: player });
		expect(removed.json.avatar).toBeNull();
		expect(env.AVATARS.keys()).toEqual([]);
		expect((await api(env, 'GET', '/v1/account', { token: player })).json.avatar).toBeNull();
	});

	it('refuses other body types, oversized and invalid images, and keeps the current avatar', async () => {
		const env = createEnv();
		const { player } = await people(env);
		await api(env, 'PUT', '/v1/me/avatar', { token: player, json: { preset: 4 } });

		const text = await api(env, 'PUT', '/v1/me/avatar', {
			token: player,
			headers: { 'Content-Type': 'text/plain' },
			body: 'hello',
		});
		expect([text.status, text.json.error]).toEqual([415, 'unsupported_image_type']);
		const gif = await api(env, 'PUT', '/v1/me/avatar', {
			token: player,
			headers: { 'Content-Type': 'image/gif' },
			body: avatarFixture('photo-256.jpg'),
		});
		expect(gif.status).toBe(415);
		const big = await api(env, 'PUT', '/v1/me/avatar', {
			token: player,
			headers: { 'Content-Type': 'image/png' },
			body: avatarFixture('too-large.png'),
		});
		expect([big.status, big.json.error]).toEqual([413, 'image_too_large']);
		const wide = await api(env, 'PUT', '/v1/me/avatar', {
			token: player,
			headers: JPEG,
			body: avatarFixture('too-wide.jpg'),
		});
		expect([wide.status, wide.json.error]).toEqual([400, 'invalid_image']);

		expect(env.AVATARS.keys()).toEqual([]);
		expect((await api(env, 'GET', '/v1/account', { token: player })).json.avatar).toEqual({
			kind: 'preset',
			preset: 4,
		});
	});

	it('refuses a body larger than the limit from its Content-Length alone', async () => {
		const env = createEnv();
		const { player } = await people(env);
		const res = await api(env, 'PUT', '/v1/me/avatar', {
			token: player,
			headers: { 'Content-Type': 'image/jpeg', 'Content-Length': String(10 * 1024 * 1024) },
			body: avatarFixture('photo-256.jpg'),
		});
		expect(res.status).toBe(413);
	});

	it('removes the stored photo again when the account is gone before it is saved', async () => {
		const env = createEnv();
		await expect(
			setAvatarPhoto(env, 'no-such-account', avatarFixture('photo-256.jpg'), 'image/jpeg'),
		).rejects.toThrow();
		expect(env.AVATARS.keys()).toEqual([]);
	});

	it('a headset can’t change the avatar', async () => {
		const env = createEnv();
		const { playerId } = await people(env);
		const { accessToken, credential } = await headset(env, 'p', 'me', playerId);
		for (const token of [accessToken, credential]) {
			const res = await api(env, 'PUT', '/v1/me/avatar', { token, json: { preset: 1 } });
			expect(res.status).toBe(403);
		}
	});

	it('limits how often an avatar changes', async () => {
		const env = createEnv();
		const { player } = await people(env);
		let calls = 0;
		env.AVATAR_WRITE_LIMITER = { limit: async () => ({ success: ++calls <= 2 }) } as RateLimit;
		expect((await api(env, 'PUT', '/v1/me/avatar', { token: player, json: { preset: 1 } })).status).toBe(200);
		expect((await api(env, 'DELETE', '/v1/me/avatar', { token: player })).status).toBe(200);
		const third = await api(env, 'PUT', '/v1/me/avatar', { token: player, json: { preset: 2 } });
		expect([third.status, third.json.error]).toEqual([429, 'rate_limited']);
	});
});

describe('who may see a photo', () => {
	it('nobody signed out, and no other Player', async () => {
		const env = createEnv();
		const { player } = await people(env);
		const url = (await uploadPhoto(env, player)).json.avatar.url as string;
		expect((await api(env, 'GET', url)).status).toBe(401);
		await signUp(env, 'other', 'player');
		expect((await api(env, 'GET', url, { token: await firebaseToken('other') })).status).toBe(404);
	});

	it('a Caretaker only once the Player approved, and not after unlinking', async () => {
		const env = createEnv();
		const { player, caretaker, playerId } = await people(env);
		const url = (await uploadPhoto(env, player)).json.avatar.url as string;

		expect((await api(env, 'GET', url, { token: caretaker })).status).toBe(404);
		const requestId = await requestLink(env, 'c', 'p', 'p@example.com');
		expect((await api(env, 'GET', url, { token: caretaker })).status).toBe(404);

		await approve(env, 'p', requestId);
		expect((await api(env, 'GET', url, { token: caretaker })).status).toBe(200);

		await api(env, 'DELETE', `/v1/caretaker/players/${playerId}`, { token: caretaker });
		expect((await api(env, 'GET', url, { token: caretaker })).status).toBe(404);
	});

	it('a Player sees the photo of a Caretaker asking to link, and of a linked one', async () => {
		const env = createEnv();
		const { player, caretaker } = await people(env);
		const url = (await uploadPhoto(env, caretaker, '/v1/caretaker/avatar')).json.avatar.url as string;
		expect((await api(env, 'GET', url, { token: player })).status).toBe(404);

		const requestId = await requestLink(env, 'c', 'p', 'p@example.com');
		const inbox = await api(env, 'GET', '/v1/me/caretaker-requests', { token: player });
		expect(inbox.json.requests[0].caretaker.avatar).toEqual({ kind: 'photo', url });
		expect((await api(env, 'GET', url, { token: player })).status).toBe(200);

		await approve(env, 'p', requestId);
		expect((await api(env, 'GET', url, { token: player })).status).toBe(200);
	});

	it('another Caretaker never, and an unknown or malformed ID is a 404', async () => {
		const env = createEnv();
		const { caretaker } = await linked(env);
		const url = (await uploadPhoto(env, caretaker, '/v1/caretaker/avatar')).json.avatar.url as string;
		await signUp(env, 'c2', 'caretaker');
		expect((await api(env, 'GET', url, { token: await firebaseToken('c2') })).status).toBe(404);
		expect((await api(env, 'GET', '/v1/avatars/00000000-0000-4000-8000-000000000000', { token: caretaker })).status).toBe(404);
		expect((await api(env, 'GET', '/v1/avatars/..%2Fsaves', { token: caretaker })).status).toBe(404);
	});

	it('a browser with an expired Player cookie and a good Caretaker cookie still gets in', async () => {
		const env = createEnv();
		const { player } = await linked(env);
		const url = (await uploadPhoto(env, player)).json.avatar.url as string;
		const caretakerCookie = await sessionCookie(env, 'c', 'caretaker');
		const res = await api(env, 'GET', url, { cookie: `xogo_session=expired.value; ${caretakerCookie}` });
		expect(res.status).toBe(200);
	});
});

describe('a Caretaker and a linked Player', () => {
	it('the Caretaker’s list shows each Player’s avatar', async () => {
		const env = createEnv();
		const { player, caretaker } = await linked(env);
		await api(env, 'PUT', '/v1/me/avatar', { token: player, json: { preset: 2 } });
		const list = await api(env, 'GET', '/v1/caretaker/players', { token: caretaker });
		expect(list.json.players[0].avatar).toEqual({ kind: 'preset', preset: 2 });
	});

	it('the Caretaker sets and removes the Player’s avatar for them', async () => {
		const env = createEnv();
		const { player, caretaker, playerId } = await linked(env);
		const path = `/v1/caretaker/players/${playerId}/avatar`;
		expect((await api(env, 'PUT', path, { token: caretaker, json: { preset: 5 } })).json.avatar).toEqual({
			kind: 'preset',
			preset: 5,
		});
		const photo = await uploadPhoto(env, caretaker, path);
		expect((await api(env, 'GET', '/v1/account', { token: player })).json.avatar).toEqual(photo.json.avatar);
		expect((await api(env, 'DELETE', path, { token: caretaker })).json.avatar).toBeNull();
		expect(env.AVATARS.keys()).toEqual([]);
	});

	it('an unlinked Caretaker can’t, and nothing is stored', async () => {
		const env = createEnv();
		const { caretaker, playerId } = await people(env);
		const path = `/v1/caretaker/players/${playerId}/avatar`;
		expect((await api(env, 'PUT', path, { token: caretaker, json: { preset: 1 } })).status).toBe(400);
		expect((await uploadPhoto(env, caretaker, path)).status).toBe(400);
		expect((await api(env, 'DELETE', path, { token: caretaker })).status).toBe(400);
		expect(env.AVATARS.keys()).toEqual([]);
	});
});

describe('the headset', () => {
	it('lists each Player with their avatar, and shows their photo', async () => {
		const env = createEnv();
		const { player, playerId } = await linked(env);
		const url = (await uploadPhoto(env, player)).json.avatar.url as string;
		const { credential, accessToken } = await headset(env, 'c', 'caretaker', playerId);

		const players = await api(env, 'GET', '/v1/device/players', { token: credential });
		expect(players.json.players).toEqual([{ playerId, displayName: null, avatar: { kind: 'photo', url } }]);
		expect((await api(env, 'GET', url, { token: credential })).status).toBe(200);
		expect((await api(env, 'GET', url, { token: accessToken })).status).toBe(200);
	});

	it('a headset linked by one Player can’t see another Player’s photo', async () => {
		const env = createEnv();
		const { player } = await people(env);
		const url = (await uploadPhoto(env, player)).json.avatar.url as string;
		const otherId = await signUp(env, 'q', 'player');
		const { credential, accessToken } = await headset(env, 'q', 'me', otherId);
		expect((await api(env, 'GET', url, { token: credential })).status).toBe(404);
		expect((await api(env, 'GET', url, { token: accessToken })).status).toBe(404);
	});
});
