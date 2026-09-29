/*
  Approving a Caretaker's link request races with the Player rejecting it and
  the Caretaker cancelling it. Whichever answer lands first wins, and a link
  exists only if the approval won.
*/
import { describe, expect, it } from 'vitest';
import { api, createEnv, mockGoogleAuthDeps, sessionCookie, signUp } from './helpers';

type TestEnv = ReturnType<typeof createEnv>;

async function pendingRequest(env: TestEnv) {
	await signUp(env, 'uid-c', 'caretaker');
	await signUp(env, 'uid-p', 'player', { email: 'p@example.com' });
	const caretakerCookie = await sessionCookie(env, 'uid-c', 'caretaker');
	const playerCookie = await sessionCookie(env, 'uid-p', 'player', { email: 'p@example.com' });
	const res = await api(env, 'POST', '/v1/caretaker/player-requests', {
		cookie: caretakerCookie,
		json: { email: 'p@example.com' },
		googleAuthDeps: mockGoogleAuthDeps({ 'p@example.com': 'uid-p' }),
	});
	return { requestId: res.json.requestId as string, playerCookie, caretakerCookie };
}

/**
 * Makes the next database batch lose a race: just before it runs, the
 * request is answered with `status` by someone else.
 */
function answerFirst(env: TestEnv, requestId: string, status: 'rejected' | 'cancelled') {
	const original = env.DB.batch.bind(env.DB);
	env.DB.batch = (async (statements: Parameters<typeof original>[0]) => {
		env.DB.batch = original;
		env.DB.db
			.prepare(`UPDATE caretaker_player_requests SET status = ?, responded_at = ? WHERE request_id = ?`)
			.run(status, new Date().toISOString(), requestId);
		return original(statements);
	}) as typeof env.DB.batch;
}

describe('approving a link request races with other answers', () => {
	it.each(['rejected', 'cancelled'] as const)(
		"an approval that loses to %s creates no link and reports the request isn't pending",
		async (status) => {
			const env = createEnv();
			const { requestId, playerCookie } = await pendingRequest(env);
			answerFirst(env, requestId, status);

			const res = await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/approve`, {
				cookie: playerCookie,
			});

			expect(res.status).toBe(400);
			expect(res.json.message).toBe('Request is no longer pending.');
			expect(env.DB.rows('caretaker_player_bindings')).toHaveLength(0);
			expect(env.DB.rows<{ status: string }>('caretaker_player_requests')[0].status).toBe(status);
		},
	);

	it('an approval that wins creates exactly one link', async () => {
		const env = createEnv();
		const { requestId, playerCookie } = await pendingRequest(env);
		const res = await api(env, 'POST', `/v1/me/caretaker-requests/${requestId}/approve`, {
			cookie: playerCookie,
		});
		expect(res.status).toBe(200);
		expect(env.DB.rows('caretaker_player_bindings')).toHaveLength(1);
	});
});
