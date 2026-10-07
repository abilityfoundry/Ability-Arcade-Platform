/*
  Accounts and roles, end to end through the API on real SQLite: explicit
  sign-up, one role per account, resolve-only everywhere else, role-checked
  session cookies, verified email, and several sign-in identities per account.
*/
import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { describe, expect, it } from 'vitest';
import { CARETAKER_COOKIE_NAME, COOKIE_NAME } from '../src/constants';
import {
	api,
	createEnv,
	firebaseToken,
	mockGoogleAuthDeps,
	sampleSave,
	SESSION_SECRET,
	sessionCookie,
	signUp,
	tokenWithOtherKey,
} from './helpers';

type TestEnv = ReturnType<typeof createEnv>;

function counts(env: TestEnv) {
	const n = (table: string) => env.DB.rows(table).length;
	return {
		accounts: n('accounts'),
		identities: n('account_identities'),
		players: n('players'),
		caretakers: n('caretakers'),
	};
}
const EMPTY = { accounts: 0, identities: 0, players: 0, caretakers: 0 };

async function register(env: TestEnv, uid: string, body: unknown, tokenOptions = {}) {
	return api(env, 'POST', '/v1/accounts', { token: await firebaseToken(uid, tokenOptions), json: body });
}

/** Moves a session cookie's value under another cookie name. */
function renamed(cookie: string, name: string): string {
	return `${name}=${cookie.slice(cookie.indexOf('=') + 1)}`;
}

describe('POST /v1/accounts (sign-up)', () => {
	it.each(['player', 'caretaker'] as const)(
		'creates a %s account with its identity and role row',
		async (role) => {
			const env = createEnv();
			const res = await register(env, 'uid-1', { role });
			expect(res.status).toBe(201);
			expect(res.json.role).toBe(role);
			expect(res.json.accountId).toMatch(/^[0-9a-f-]{36}$/);
			expect(res.json.accountId).not.toBe('uid-1');
			expect(counts(env)).toEqual({
				accounts: 1,
				identities: 1,
				players: role === 'player' ? 1 : 0,
				caretakers: role === 'caretaker' ? 1 : 0,
			});
		},
	);

	it('returns the same account when repeated with the same role (a retry after a lost response)', async () => {
		const env = createEnv();
		const first = await register(env, 'uid-1', { role: 'player' });
		const again = await register(env, 'uid-1', { role: 'player' });
		expect(again.status).toBe(200);
		expect(again.json.accountId).toBe(first.json.accountId);
		expect(counts(env)).toEqual({ accounts: 1, identities: 1, players: 1, caretakers: 0 });
	});

	it('refuses the other role with 409 role_conflict, leaving the account unchanged', async () => {
		const env = createEnv();
		await register(env, 'uid-1', { role: 'player' });
		const res = await register(env, 'uid-1', { role: 'caretaker' });
		expect(res.status).toBe(409);
		expect(res.json.error).toBe('role_conflict');
		expect(env.DB.rows<{ role: string }>('accounts').map((a) => a.role)).toEqual(['player']);
		expect(counts(env)).toEqual({ accounts: 1, identities: 1, players: 1, caretakers: 0 });
	});

	it('converges on one account when the same sign-up races itself', async () => {
		const env = createEnv();
		const [a, b] = await Promise.all([
			register(env, 'uid-1', { role: 'player' }),
			register(env, 'uid-1', { role: 'player' }),
		]);
		expect([a.status, b.status].sort()).toEqual([200, 201]);
		expect(a.json.accountId).toBe(b.json.accountId);
		expect(counts(env)).toEqual({ accounts: 1, identities: 1, players: 1, caretakers: 0 });
	});

	it('leaves exactly one account when opposite-role sign-ups race', async () => {
		const env = createEnv();
		const results = await Promise.all([
			register(env, 'uid-1', { role: 'player' }),
			register(env, 'uid-1', { role: 'caretaker' }),
		]);
		expect(results.map((r) => r.status).sort()).toEqual([201, 409]);
		const c = counts(env);
		expect(c.accounts).toBe(1);
		expect(c.identities).toBe(1);
		expect(c.players + c.caretakers).toBe(1);
	});

	/**
	 * Makes a sign-up lose the race at the database: just before its batch
	 * runs, a competing sign-up for the same identity lands first.
	 */
	function loseRaceTo(env: TestEnv, uid: string, role: 'player' | 'caretaker'): string {
		const winnerId = 'winner-account';
		const original = env.DB.batch.bind(env.DB);
		env.DB.batch = (async (statements: Parameters<typeof original>[0]) => {
			env.DB.batch = original;
			const now = new Date().toISOString();
			env.DB.db
				.prepare(`INSERT INTO accounts (account_id, role, created_at) VALUES (?, ?, ?)`)
				.run(winnerId, role, now);
			env.DB.db
				.prepare(
					`INSERT INTO account_identities (provider, provider_uid, account_id, created_at) VALUES ('firebase', ?, ?, ?)`,
				)
				.run(uid, winnerId, now);
			const table = role === 'player' ? 'players (player_id,' : 'caretakers (caretaker_id,';
			env.DB.db
				.prepare(`INSERT INTO ${table} created_at, last_seen_at) VALUES (?, ?, ?)`)
				.run(winnerId, now, now);
			return original(statements);
		}) as typeof env.DB.batch;
		return winnerId;
	}

	it("returns the winner's account when it loses a race to a same-role sign-up", async () => {
		const env = createEnv();
		const winnerId = loseRaceTo(env, 'uid-1', 'player');
		const res = await register(env, 'uid-1', { role: 'player' });
		expect(res.status).toBe(200);
		expect(res.json.accountId).toBe(winnerId);
		expect(counts(env)).toEqual({ accounts: 1, identities: 1, players: 1, caretakers: 0 });
	});

	it('returns 409 when it loses a race to an opposite-role sign-up, leaving only the winner', async () => {
		const env = createEnv();
		loseRaceTo(env, 'uid-1', 'caretaker');
		const res = await register(env, 'uid-1', { role: 'player' });
		expect(res.status).toBe(409);
		expect(res.json.error).toBe('role_conflict');
		expect(counts(env)).toEqual({ accounts: 1, identities: 1, players: 0, caretakers: 1 });
	});

	it('rolls everything back when the last insert fails, and reports a server error, not a conflict', async () => {
		const env = createEnv();
		env.DB.db.exec(
			`CREATE TRIGGER fail_players BEFORE INSERT ON players BEGIN SELECT RAISE(ABORT, 'disk full'); END;`,
		);
		const res = await register(env, 'uid-1', { role: 'player' });
		expect(res.status).toBe(500);
		expect(counts(env)).toEqual(EMPTY);
	});

	it('requires a verified email, creating nothing until then', async () => {
		const env = createEnv();
		const unverified = await register(env, 'uid-1', { role: 'player' }, { emailVerified: false });
		expect(unverified.status).toBe(403);
		expect(unverified.json.error).toBe('email_unverified');
		const noEmail = await register(env, 'uid-2', { role: 'player' }, { email: null });
		expect(noEmail.status).toBe(403);
		expect(noEmail.json.error).toBe('email_unverified');
		expect(counts(env)).toEqual(EMPTY);

		const verified = await register(env, 'uid-1', { role: 'player' });
		expect(verified.status).toBe(201);
	});

	it.each([
		['an unknown role', { role: 'admin' }],
		['a missing role', {}],
		['a client-chosen account ID', { role: 'player', accountId: 'mine' }],
		['a client-supplied UID', { role: 'player', uid: 'someone-else' }],
		['a client-supplied email', { role: 'player', email: 'someone@example.com' }],
		['not an object', ['player']],
	])('refuses %s with 400, creating nothing', async (_label, body) => {
		const env = createEnv();
		const res = await register(env, 'uid-1', body);
		expect(res.status).toBe(400);
		expect(counts(env)).toEqual(EMPTY);
	});

	it('refuses malformed JSON with 400', async () => {
		const env = createEnv();
		const res = await api(env, 'POST', '/v1/accounts', { token: await firebaseToken('uid-1'), body: '{' });
		expect(res.status).toBe(400);
	});

	it('takes the email from the verified token, not the request', async () => {
		const env = createEnv();
		await register(env, 'uid-1', { role: 'player' }, { email: 'real@example.com' });
		expect(env.DB.rows<{ email: string }>('players')[0].email).toBe('real@example.com');
	});

	it.each([
		['no token', async () => undefined],
		['an expired token', () => firebaseToken('uid-1', { expPast: true })],
		["another project's token", () => firebaseToken('uid-1', { aud: 'other-project' })],
		['a token signed by another key', () => tokenWithOtherKey('uid-1')],
	])('refuses %s with 401', async (_label, makeToken) => {
		const env = createEnv();
		const res = await api(env, 'POST', '/v1/accounts', {
			token: await makeToken(),
			json: { role: 'player' },
		});
		expect(res.status).toBe(401);
		expect(counts(env)).toEqual(EMPTY);
	});

	it('refuses a session cookie: sign-up needs the Firebase token', async () => {
		const env = createEnv();
		await signUp(env, 'uid-1', 'player');
		const cookie = await sessionCookie(env, 'uid-1', 'player');
		const res = await api(env, 'POST', '/v1/accounts', { cookie, json: { role: 'player' } });
		expect(res.status).toBe(401);
	});
});

describe('GET /v1/account', () => {
	it.each(['player', 'caretaker'] as const)(
		"returns a %s account's ID, role, email and display name",
		async (role) => {
			const env = createEnv();
			const accountId = await signUp(env, 'uid-1', role, { email: 'sam.lee@example.com' });
			const res = await api(env, 'GET', '/v1/account', {
				token: await firebaseToken('uid-1', { email: 'sam.lee@example.com' }),
			});
			expect(res.status).toBe(200);
			expect(res.json).toEqual({ accountId, role, email: 'sam.lee@example.com', displayName: null, avatar: null });
		},
	);

	it("says 403 account_required for a sign-in that hasn't finished sign-up, creating nothing", async () => {
		const env = createEnv();
		const res = await api(env, 'GET', '/v1/account', { token: await firebaseToken('uid-1') });
		expect(res.status).toBe(403);
		expect(res.json.error).toBe('account_required');
		expect(counts(env)).toEqual(EMPTY);
	});

	it('refuses a missing token with 401', async () => {
		const env = createEnv();
		expect((await api(env, 'GET', '/v1/account')).status).toBe(401);
	});
});

describe('resolve only: nothing but sign-up creates an account', () => {
	it.each([
		['/v1/auth/session', 'player'],
		['/v1/caretaker/auth/session', 'caretaker'],
	])('%s with no account: 403 account_required, nothing created', async (path) => {
		const env = createEnv();
		const res = await api(env, 'POST', path, { json: { idToken: await firebaseToken('uid-1') } });
		expect(res.status).toBe(403);
		expect(res.json.error).toBe('account_required');
		expect(counts(env)).toEqual(EMPTY);
	});

	it.each([
		['GET', '/v1/save', undefined],
		['GET', '/v1/me/summary', undefined],
		['PUT', '/v1/save', 'save'],
		['POST', '/v1/sync', { sessions: [], events: [] }],
	])(
		'%s %s with a token but no account: 403 account_required, nothing created',
		async (method, path, body) => {
			const env = createEnv();
			const json = body === 'save' ? sampleSave('', '2026-09-17T05:00:00.000Z') : body;
			const res = await api(env, method, path, { token: await firebaseToken('uid-1'), json });
			expect(res.status).toBe(403);
			expect(res.json.error).toBe('account_required');
			expect(counts(env)).toEqual(EMPTY);
		},
	);

	it('signs a Caretaker in on the Caretaker exchange and refuses them on the Player one (409)', async () => {
		const env = createEnv();
		await signUp(env, 'uid-c', 'caretaker');
		const idToken = await firebaseToken('uid-c');
		expect((await api(env, 'POST', '/v1/caretaker/auth/session', { json: { idToken } })).status).toBe(200);
		const wrong = await api(env, 'POST', '/v1/auth/session', { json: { idToken } });
		expect(wrong.status).toBe(409);
		expect(wrong.json.error).toBe('role_conflict');
	});

	it('signs a Player in on the Player exchange and refuses them on the Caretaker one (409)', async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		const idToken = await firebaseToken('uid-p');
		expect((await api(env, 'POST', '/v1/auth/session', { json: { idToken } })).status).toBe(200);
		const wrong = await api(env, 'POST', '/v1/caretaker/auth/session', { json: { idToken } });
		expect(wrong.status).toBe(409);
		expect(wrong.json.error).toBe('role_conflict');
	});

	it("refuses a Caretaker's token on Player routes with 409", async () => {
		const env = createEnv();
		await signUp(env, 'uid-c', 'caretaker');
		const res = await api(env, 'GET', '/v1/me/summary', { token: await firebaseToken('uid-c') });
		expect(res.status).toBe(409);
		expect(res.json.error).toBe('role_conflict');
	});
});

describe('session cookies carry and enforce the role', () => {
	it('refuses a Player cookie moved to the Caretaker cookie name', async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		const cookie = await sessionCookie(env, 'uid-p', 'player');
		const res = await api(env, 'GET', '/v1/caretaker/players', {
			cookie: renamed(cookie, CARETAKER_COOKIE_NAME),
		});
		expect(res.status).toBe(401);
	});

	it('refuses a Caretaker cookie moved to the Player cookie name', async () => {
		const env = createEnv();
		await signUp(env, 'uid-c', 'caretaker');
		const cookie = await sessionCookie(env, 'uid-c', 'caretaker');
		const res = await api(env, 'GET', '/v1/me/summary', { cookie: renamed(cookie, COOKIE_NAME) });
		expect(res.status).toBe(401);
	});

	it('refuses a cookie for an account that no longer exists', async () => {
		const env = createEnv();
		const playerId = await signUp(env, 'uid-p', 'player');
		const cookie = await sessionCookie(env, 'uid-p', 'player');
		env.DB.db.exec(`
      DELETE FROM account_identities WHERE account_id = '${playerId}';
      DELETE FROM players WHERE player_id = '${playerId}';
      DELETE FROM accounts WHERE account_id = '${playerId}';
    `);
		const res = await api(env, 'GET', '/v1/me/summary', { cookie });
		expect(res.status).toBe(401);
	});

	it('refuses a correctly signed cookie with no role (the old cookie format)', async () => {
		const env = createEnv();
		const playerId = await signUp(env, 'uid-p', 'player');
		const cookie = `${COOKIE_NAME}=${await signLegacyCookie(playerId)}`;
		const res = await api(env, 'GET', '/v1/me/summary', { cookie });
		expect(res.status).toBe(401);
	});
});

describe('several sign-in identities per account', () => {
	it('resolves a second identity to the same account and its internal ID', async () => {
		const env = createEnv();
		const accountId = await signUp(env, 'uid-first', 'player');
		env.DB.db
			.prepare(
				`INSERT INTO account_identities (provider, provider_uid, account_id, created_at) VALUES ('firebase', 'uid-second', ?, ?)`,
			)
			.run(accountId, new Date().toISOString());

		const token = await firebaseToken('uid-second');
		const summary = await api(env, 'GET', '/v1/me/summary', { token });
		expect(summary.status).toBe(200);
		expect(summary.json.playerId).toBe(accountId);

		const put = await api(env, 'PUT', '/v1/save', {
			token,
			json: sampleSave(accountId, '2026-09-17T05:00:00.000Z'),
		});
		expect(put.status).toBe(200);
	});

	it('refuses a save whose playerId is the Firebase UID rather than the account ID', async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player');
		const res = await api(env, 'PUT', '/v1/save', {
			token: await firebaseToken('uid-p'),
			json: sampleSave('uid-p', '2026-09-17T05:00:00.000Z'),
		});
		expect(res.status).toBe(401);
	});
});

describe('linking by email requires a verified Player', () => {
	async function requestLink(
		env: TestEnv,
		targetEmail: string,
		lookup: Parameters<typeof mockGoogleAuthDeps>[0],
	) {
		await signUp(env, 'uid-c', 'caretaker');
		const cookie = await sessionCookie(env, 'uid-c', 'caretaker');
		return api(env, 'POST', '/v1/caretaker/player-requests', {
			cookie,
			json: { email: targetEmail },
			googleAuthDeps: mockGoogleAuthDeps(lookup),
		});
	}

	it('creates the request for a verified Player', async () => {
		const env = createEnv();
		await signUp(env, 'uid-p', 'player', { email: 'p@example.com' });
		expect((await requestLink(env, 'p@example.com', { 'p@example.com': 'uid-p' })).status).toBe(201);
	});

	it.each([
		[
			'an unverified email',
			async (env: TestEnv) => signUp(env, 'uid-p', 'player'),
			{ uid: 'uid-p', emailVerified: false },
		],
		['a Caretaker account', async (env: TestEnv) => signUp(env, 'uid-p', 'caretaker'), 'uid-p'],
		['a sign-in with no account', async () => undefined, 'uid-p'],
		['no Firebase user', async () => undefined, undefined],
	])('refuses %s with the same message', async (_label, seed, user) => {
		const env = createEnv();
		await seed(env);
		const lookup: Parameters<typeof mockGoogleAuthDeps>[0] =
			user === undefined ? {} : { 'p@example.com': user };
		const res = await requestLink(env, 'p@example.com', lookup);
		expect(res.status).toBe(400);
		expect(res.json.message).toBe('No Player account found for that email.');
		expect(env.DB.rows('caretaker_player_requests')).toHaveLength(0);
	});
});

describe('a role never changes', () => {
	it('no code changes a role; only the avatar and deletion change an accounts row; only deletion removes one', () => {
		const srcDir = join(import.meta.dirname, '..', 'src');
		const files = readdirSync(srcDir).filter((name) => name.endsWith('.ts'));
		const read = (name: string) => readFileSync(join(srcDir, name), 'utf8');
		const all = files.map(read).join('\n');
		expect(all).not.toMatch(/SET\s+role\b/i);

		const updates = [...all.matchAll(/UPDATE\s+accounts\s+SET\s+([^\n]*?)\s*(?:WHERE|$)/gim)];
		expect(updates.length).toBeGreaterThan(0);
		for (const [, assignments] of updates) {
			const columns = assignments.split(',').map((part) => part.split('=')[0].trim());
			expect([['avatar_preset', 'avatar_photo_id'], ['deleted_at']]).toContainEqual(columns);
		}
		expect(all.match(/UPDATE\s+accounts\b/gi)?.length).toBe(updates.length);

		const removesAccounts = /DELETE\s+FROM\s+(accounts|players|caretakers|account_identities)\b/i;
		expect(files.filter((name) => removesAccounts.test(read(name)))).toEqual(['deletion.ts']);
	});
});

/** A session cookie value in the old format ({ sub, exp }, no role), signed with the real secret. */
async function signLegacyCookie(sub: string): Promise<string> {
	const b64url = (bytes: Uint8Array) =>
		Buffer.from(bytes).toString('base64').replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/g, '');
	const payload = b64url(
		new TextEncoder().encode(JSON.stringify({ sub, exp: Math.floor(Date.now() / 1000) + 3600 })),
	);
	const key = await crypto.subtle.importKey(
		'raw',
		new TextEncoder().encode(SESSION_SECRET),
		{ name: 'HMAC', hash: 'SHA-256' },
		false,
		['sign'],
	);
	const sig = new Uint8Array(await crypto.subtle.sign('HMAC', key, new TextEncoder().encode(payload)));
	return `${payload}.${b64url(sig)}`;
}
