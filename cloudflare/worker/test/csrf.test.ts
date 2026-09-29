/*
  Cross-site request forgery. Session cookies are SameSite=Lax, so a browser
  doesn't send them on another site's POST. And any request that changes
  something (POST, PUT, DELETE) and carries an Origin header must come from
  one of ALLOWED_ORIGINS. Browsers always send Origin on those requests;
  the headset and companion app don't, and they authenticate with tokens.
*/
import { describe, expect, it } from 'vitest';
import { api, createEnv, firebaseToken, sampleSession, sessionCookie, signUp } from './helpers';
import { handleRequest } from '../src/index';
import { testKeys } from './helpers';

const SITE = 'http://localhost:4321';
const EVIL = 'https://evil.example';

async function withOrigin(
	env: ReturnType<typeof createEnv>,
	method: string,
	path: string,
	origin: string | null,
	headers: Record<string, string>,
	body?: unknown,
) {
	const { getKey } = await testKeys();
	const h: Record<string, string> = { 'Content-Type': 'text/plain', ...headers };
	if (origin !== null) h.Origin = origin;
	const res = await handleRequest(
		new Request(`https://example.com${path}`, {
			method,
			headers: h,
			body: body === undefined ? undefined : JSON.stringify(body),
		}),
		env,
		getKey,
	);
	return { status: res.status, json: (await res.json().catch(() => null)) as { error?: string } | null };
}

describe('session cookies', () => {
	it('are SameSite=Lax, HttpOnly and Secure over HTTPS', async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		const res = await api(env, 'POST', '/v1/auth/session', {
			json: { idToken: await firebaseToken('uid-p') },
		});
		const setCookie = (res.headers.get('Set-Cookie') || '').toLowerCase();
		expect(setCookie).toContain('samesite=lax');
		expect(setCookie).not.toContain('samesite=none');
		expect(setCookie).toContain('httponly');
		expect(setCookie).toContain('secure');
	});
});

describe('requests that change something must come from the site', () => {
	it("refuses another site's POST with a Player cookie, storing nothing", async () => {
		const env = createEnv();
		const playerId = await signUp(env, 'uid-p', 'player');
		const cookie = await sessionCookie(env, 'uid-p', 'player');
		const res = await withOrigin(
			env,
			'POST',
			'/v1/sync',
			EVIL,
			{ Cookie: cookie },
			{
				sessions: [sampleSession(playerId, 'planted')],
				events: [],
			},
		);
		expect(res.status).toBe(403);
		expect(res.json?.error).toBe('forbidden_origin');
		expect(env.DB.rows('sessions')).toHaveLength(0);
	});

	it("refuses another site's POST with a Caretaker cookie", async () => {
		const env = createEnv();
		await signUp(env, 'uid-c', 'caretaker');
		const cookie = await sessionCookie(env, 'uid-c', 'caretaker');
		const res = await withOrigin(
			env,
			'POST',
			'/v1/caretaker/player-requests',
			EVIL,
			{ Cookie: cookie },
			{
				email: 'someone@example.com',
			},
		);
		expect(res.status).toBe(403);
		expect(env.DB.rows('caretaker_player_requests')).toHaveLength(0);
	});

	it.each(['POST', 'PUT', 'DELETE'])('refuses a %s from another site', async (method) => {
		const env = createEnv();
		const res = await withOrigin(env, method, '/v1/save', EVIL, {});
		expect(res.status).toBe(403);
	});

	it('refuses an opaque Origin (null), as sent by sandboxed frames', async () => {
		const env = createEnv();
		const res = await withOrigin(env, 'POST', '/v1/auth/logout', 'null', {});
		expect(res.status).toBe(403);
	});

	it("refuses another site's sign-in exchange (login forgery)", async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		const res = await withOrigin(
			env,
			'POST',
			'/v1/auth/session',
			EVIL,
			{},
			{ idToken: await firebaseToken('uid-p') },
		);
		expect(res.status).toBe(403);
	});

	it('accepts the same POST from the site', async () => {
		const env = createEnv();
		const playerId = await signUp(env, 'uid-p', 'player');
		const cookie = await sessionCookie(env, 'uid-p', 'player');
		const res = await withOrigin(
			env,
			'POST',
			'/v1/sync',
			SITE,
			{ Cookie: cookie },
			{
				sessions: [sampleSession(playerId, 'real')],
				events: [],
			},
		);
		expect(res.status).toBe(200);
		expect(env.DB.rows('sessions')).toHaveLength(1);
	});

	it('accepts a request with no Origin, as the headset and app send', async () => {
		const env = createEnv();
		const playerId = await signUp(env, 'uid-p', 'player');
		const res = await withOrigin(
			env,
			'POST',
			'/v1/sync',
			null,
			{ Authorization: `Bearer ${await firebaseToken('uid-p')}` },
			{
				sessions: [sampleSession(playerId, 'from-headset')],
				events: [],
			},
		);
		expect(res.status).toBe(200);
	});

	it("lets another site's GET through, without CORS headers, so a browser can't read it", async () => {
		const env = createEnv();
		const { getKey } = await testKeys();
		const res = await handleRequest(
			new Request('https://example.com/v1/me/summary', { headers: { Origin: EVIL } }),
			env,
			getKey,
		);
		expect(res.status).toBe(401);
		expect(res.headers.get('Access-Control-Allow-Origin')).toBeNull();
	});
});
