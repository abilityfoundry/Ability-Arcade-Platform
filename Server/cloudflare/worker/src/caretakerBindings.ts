import type { Env } from './constants';
import { authenticateCaretakerRequest, authenticateRequest, AuthError } from './auth';
import { lookupAccountByIdentity } from './accounts';
import { getFirebaseUserByEmail, type GoogleAuthDeps } from './firebaseAdmin';
import { json } from './http';
import { avatarOf } from './avatars';
import { ValidationError } from './validate';
import type * as jose from 'jose';

type RequestRow = {
	request_id: string;
	caretaker_id: string;
	player_id: string;
	status: 'pending' | 'approved' | 'rejected' | 'cancelled';
	created_at: string;
	responded_at: string | null;
};

/**
 * Same "not found" response whether the request truly doesn't exist or
 * belongs to someone else — never confirms another party's request exists.
 */
function notYoursError(): AuthError {
	return new AuthError('unauthorized', 'Request not found or does not belong to you.');
}

function isRecord(value: unknown): value is Record<string, unknown> {
	return typeof value === 'object' && value !== null && !Array.isArray(value);
}

/**
 * Caretaker sends a connection request to a Player, identified by email.
 *
 * Security notes (see the old-app audit this replaces):
 * - Authorization is the Caretaker's own session cookie, not a client-
 *   supplied caretakerId.
 * - The email is resolved server-side (Firebase Admin lookup, then the
 *   Firebase identity -> account mapping) and never stored as-is; only the
 *   resolved internal player_id is written.
 * - The target must be a Player account whose email is verified. Otherwise
 *   someone could sign up with another person's email, appear to be that
 *   Player and approve the request themselves.
 * - "No Firebase user", "email not verified", "no account" and "not a
 *   Player" all return the same error, so this endpoint can't be used to
 *   learn which emails have accounts.
 */
export async function handleCreateCaretakerPlayerRequest(
	request: Request,
	env: Env,
	deps: GoogleAuthDeps = {},
	getKey?: jose.JWTVerifyGetKey,
): Promise<Response> {
	const caretakerAuth = await authenticateCaretakerRequest(request, env, getKey);

	const raw = await request.text();
	let body: unknown;
	try {
		body = JSON.parse(raw || '{}');
	} catch {
		throw new ValidationError('Request body must be JSON.');
	}
	const email = isRecord(body) && typeof body.email === 'string' ? body.email.trim() : '';
	if (!email) {
		throw new ValidationError('email is required.');
	}

	const notFoundError = new ValidationError('No Player account found for that email.');

	const firebaseUser = await getFirebaseUserByEmail(env, email, deps);
	if (!firebaseUser || !firebaseUser.emailVerified) {
		throw notFoundError;
	}
	const target = await lookupAccountByIdentity(env, firebaseUser.uid);
	if (!target || target.role !== 'player') {
		throw notFoundError;
	}
	const playerId = target.accountId;

	const existingBinding = await env.DB.prepare(
		`SELECT 1 FROM caretaker_player_bindings WHERE caretaker_id = ? AND player_id = ?`,
	)
		.bind(caretakerAuth.caretakerId, playerId)
		.first();
	if (existingBinding) {
		throw new ValidationError('Already linked to this Player.');
	}

	const existingPending = await env.DB.prepare(
		`SELECT request_id FROM caretaker_player_requests
     WHERE caretaker_id = ? AND player_id = ? AND status = 'pending'`,
	)
		.bind(caretakerAuth.caretakerId, playerId)
		.first<{ request_id: string }>();
	if (existingPending) {
		return json({ requestId: existingPending.request_id, status: 'pending' }, 200);
	}

	const requestId = crypto.randomUUID();
	const nowIso = new Date().toISOString();

	try {
		await env.DB.prepare(
			`INSERT INTO caretaker_player_requests (request_id, caretaker_id, player_id, status, created_at)
       VALUES (?, ?, ?, 'pending', ?)`,
		)
			.bind(requestId, caretakerAuth.caretakerId, playerId, nowIso)
			.run();
	} catch (err) {
		// Concurrent request from the same Caretaker for the same Player raced
		// us here — the partial unique index on (caretaker_id, player_id) WHERE
		// status='pending' rejected the second insert. Converge on the winner.
		const winner = await env.DB.prepare(
			`SELECT request_id FROM caretaker_player_requests
       WHERE caretaker_id = ? AND player_id = ? AND status = 'pending'`,
		)
			.bind(caretakerAuth.caretakerId, playerId)
			.first<{ request_id: string }>();
		if (winner) {
			return json({ requestId: winner.request_id, status: 'pending' }, 200);
		}
		throw err;
	}

	return json({ requestId, status: 'pending' }, 201);
}

type RequestWithCaretakerRow = {
	request_id: string;
	status: RequestRow['status'];
	created_at: string;
	caretaker_id: string;
	caretaker_email: string | null;
	caretaker_display_name: string | null;
	avatar_preset: number | null;
	avatar_photo_id: string | null;
};

/**
 * Player's own pending-requests inbox. Only ever the caller's own player_id
 * — never any other Player's requests, never a Firebase UID.
 */
export async function handleListMyCaretakerRequests(
	request: Request,
	env: Env,
	getKey?: jose.JWTVerifyGetKey,
): Promise<Response> {
	const auth = await authenticateRequest(request, env, getKey);
	const rows = await env.DB.prepare(
		`SELECT r.request_id, r.status, r.created_at,
            c.caretaker_id, c.email AS caretaker_email, c.display_name AS caretaker_display_name,
            a.avatar_preset, a.avatar_photo_id
     FROM caretaker_player_requests r
     JOIN caretakers c ON c.caretaker_id = r.caretaker_id
     JOIN accounts a ON a.account_id = c.caretaker_id
     WHERE r.player_id = ? AND r.status = 'pending'
     ORDER BY r.created_at DESC`,
	)
		.bind(auth.playerId)
		.all<RequestWithCaretakerRow>();

	const requests = (rows.results ?? []).map((r) => ({
		requestId: r.request_id,
		status: r.status,
		createdAt: r.created_at,
		caretaker: {
			caretakerId: r.caretaker_id,
			email: r.caretaker_email,
			displayName: r.caretaker_display_name,
			avatar: avatarOf(r),
		},
	}));

	return json({ requests });
}

async function loadOwnedRequest(
	env: Env,
	requestId: string,
	ownerColumn: 'caretaker_id' | 'player_id',
	ownerId: string,
): Promise<RequestRow> {
	const row = await env.DB.prepare(
		`SELECT request_id, caretaker_id, player_id, status, created_at, responded_at
     FROM caretaker_player_requests WHERE request_id = ?`,
	)
		.bind(requestId)
		.first<RequestRow>();
	if (!row || row[ownerColumn] !== ownerId) {
		throw notYoursError();
	}
	return row;
}

/**
 * Player approves a pending request: transitions the request to 'approved'
 * and creates the caretaker_player_bindings row.
 *
 * Concurrency (see the two cases called out in review):
 *
 * Case A — the same request approved twice at once: the UPDATE below is
 * conditional on `status = 'pending'`. SQLite/D1 serializes writes, so only
 * one of the two concurrent calls' UPDATE can actually match and flip the
 * row; the other's `meta.changes` comes back 0, and that caller gets a
 * "no longer pending" error instead of a false success.
 *
 * Case B — two different pending requests for the same (caretaker, player)
 * pair, both approved concurrently: both UPDATEs succeed (they're different
 * rows), but the binding INSERT uses `ON CONFLICT (caretaker_id, player_id)
 * DO NOTHING` against the table's existing PRIMARY KEY — the second insert
 * is a no-op, so the database still ends with exactly one binding row. This
 * is enforced by the schema's uniqueness constraint, not a JS check. *
 * Case C — the request is rejected by the Player or cancelled by the
 * Caretaker between the read below and the write: the UPDATE matches no row,
 * and the binding INSERT selects from the request only where it is approved
 * with this approval's timestamp, so it inserts nothing. No link is created
 * for a request that ended any other way.
 */
export async function handleApproveCaretakerRequest(
	request: Request,
	env: Env,
	requestId: string,
	getKey?: jose.JWTVerifyGetKey,
): Promise<Response> {
	const auth = await authenticateRequest(request, env, getKey);
	const row = await loadOwnedRequest(env, requestId, 'player_id', auth.playerId);
	if (row.status !== 'pending') {
		throw new ValidationError('Only pending requests can be approved.');
	}

	const nowIso = new Date().toISOString();
	const results = await env.DB.batch([
		env.DB.prepare(
			`UPDATE caretaker_player_requests SET status = 'approved', responded_at = ?
       WHERE request_id = ? AND player_id = ? AND status = 'pending'
         AND NOT EXISTS (
           SELECT 1 FROM accounts
           WHERE account_id IN (caretaker_player_requests.caretaker_id, caretaker_player_requests.player_id)
             AND deleted_at IS NOT NULL)`,
		).bind(nowIso, requestId, auth.playerId),
		// The UPDATE approves nothing while either account is being deleted.
		// The link comes from the request row itself, and only if the UPDATE
		// above is what approved it: if a reject or cancel landed first, the
		// row isn't 'approved' with this approval's time, and nothing is
		// inserted. Both statements run in one atomic batch.
		env.DB.prepare(
			`INSERT INTO caretaker_player_bindings (caretaker_id, player_id, created_at)
       SELECT caretaker_id, player_id, ?
       FROM caretaker_player_requests
       WHERE request_id = ? AND player_id = ? AND status = 'approved' AND responded_at = ?
       ON CONFLICT (caretaker_id, player_id) DO NOTHING`,
		).bind(nowIso, requestId, auth.playerId, nowIso),
	]);

	const updateChanges = results[0]?.meta?.changes ?? 0;
	if (updateChanges === 0) {
		// Lost a race to another concurrent responder (approve/reject on this
		// same request) between the read above and this write.
		throw new ValidationError('Request is no longer pending.');
	}

	return json({ requestId, status: 'approved' }, 200);
}

/** Player rejects a pending request. Never creates a binding. */
export async function handleRejectCaretakerRequest(
	request: Request,
	env: Env,
	requestId: string,
	getKey?: jose.JWTVerifyGetKey,
): Promise<Response> {
	const auth = await authenticateRequest(request, env, getKey);
	const row = await loadOwnedRequest(env, requestId, 'player_id', auth.playerId);
	if (row.status !== 'pending') {
		throw new ValidationError('Only pending requests can be rejected.');
	}

	const nowIso = new Date().toISOString();
	const result = await env.DB.prepare(
		`UPDATE caretaker_player_requests SET status = 'rejected', responded_at = ?
     WHERE request_id = ? AND player_id = ? AND status = 'pending'`,
	)
		.bind(nowIso, requestId, auth.playerId)
		.run();

	if ((result.meta?.changes ?? 0) === 0) {
		throw new ValidationError('Request is no longer pending.');
	}

	return json({ requestId, status: 'rejected' }, 200);
}

/** Caretaker cancels their own pending request. Never touches a binding. */
export async function handleCancelCaretakerPlayerRequest(
	request: Request,
	env: Env,
	requestId: string,
	getKey?: jose.JWTVerifyGetKey,
): Promise<Response> {
	const auth = await authenticateCaretakerRequest(request, env, getKey);
	const row = await loadOwnedRequest(env, requestId, 'caretaker_id', auth.caretakerId);
	if (row.status !== 'pending') {
		throw new ValidationError('Only pending requests can be cancelled.');
	}

	const nowIso = new Date().toISOString();
	const result = await env.DB.prepare(
		`UPDATE caretaker_player_requests SET status = 'cancelled', responded_at = ?
     WHERE request_id = ? AND caretaker_id = ? AND status = 'pending'`,
	)
		.bind(nowIso, requestId, auth.caretakerId)
		.run();

	if ((result.meta?.changes ?? 0) === 0) {
		throw new ValidationError('Request is no longer pending.');
	}

	return json({ requestId, status: 'cancelled' }, 200);
}

/**
 * Caretaker's linked-Players list. Reuses the existing players columns
 * (no new schema) — enough for a "My Players" list (last activity/platform)
 * without inventing fields that don't exist yet (there is no Player display
 * name/email in D1 today; see the final report for that gap).
 */
type CaretakerPlayerListRow = {
	player_id: string;
	linked_at: string;
	player_created_at: string | null;
	last_seen_at: string | null;
	last_platform: string | null;
	last_game: string | null;
	email: string | null;
	display_name: string | null;
	avatar_preset: number | null;
	avatar_photo_id: string | null;
};

export async function handleListCaretakerPlayers(
	request: Request,
	env: Env,
	getKey?: jose.JWTVerifyGetKey,
): Promise<Response> {
	const auth = await authenticateCaretakerRequest(request, env, getKey);
	const rows = await env.DB.prepare(
		`SELECT b.player_id, b.created_at AS linked_at,
            p.created_at AS player_created_at, p.last_seen_at, p.last_platform, p.last_game,
            p.email, p.display_name, a.avatar_preset, a.avatar_photo_id
     FROM caretaker_player_bindings b
     JOIN players p ON p.player_id = b.player_id
     JOIN accounts a ON a.account_id = p.player_id
     WHERE b.caretaker_id = ?
     ORDER BY b.created_at DESC`,
	)
		.bind(auth.caretakerId)
		.all<CaretakerPlayerListRow>();

	const players = (rows.results ?? []).map((p) => ({
		playerId: p.player_id,
		email: p.email,
		displayName: p.display_name,
		avatar: avatarOf(p),
		linkedAt: p.linked_at,
		playerCreatedAt: p.player_created_at,
		lastSeenAt: p.last_seen_at,
		lastPlatform: p.last_platform,
		lastGame: p.last_game,
	}));

	return json({ players });
}

/**
 * Caretaker removes a binding. Only ever deletes the relationship row —
 * never the Player account, never the PlayerSave. A Caretaker can only ever
 * delete their own binding: the DELETE is scoped to auth.caretakerId, so a
 * caretakerId belonging to someone else simply matches zero rows.
 */
export async function handleDeleteCaretakerPlayerBinding(
	request: Request,
	env: Env,
	playerId: string,
	getKey?: jose.JWTVerifyGetKey,
): Promise<Response> {
	const auth = await authenticateCaretakerRequest(request, env, getKey);
	const result = await env.DB.prepare(
		`DELETE FROM caretaker_player_bindings WHERE caretaker_id = ? AND player_id = ?`,
	)
		.bind(auth.caretakerId, playerId)
		.run();

	if ((result.meta?.changes ?? 0) === 0) {
		throw new ValidationError('No such linked Player.');
	}

	return json({ ok: true }, 200);
}
