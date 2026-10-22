import type * as jose from 'jose';
import type { Env } from './constants';
import { AUTH_PROVIDER_FIREBASE, lookupIdentityAnyState, type Role } from './accounts';
import { AuthError, bearerFrom, isDeviceToken, verifyFirebaseIdToken } from './auth';
import { avatarPrefix } from './avatars';
import { EMAIL_FROM, EMAIL_REPLY_TO } from './delivery';
import { DeviceError } from './devices';
import { deleteFirebaseUser, type GoogleAuthDeps } from './firebaseAdmin';
import { json } from './http';
import { deletePrefix, savePrefix } from './r2';
import { ValidationError } from './validate';

/**
 * Account deletion. Deletion is asked for with a fresh sign-in; access ends
 * at once in one batch (revoke), and everything the account owns is then
 * removed straight away, in the same request, by three steps:
 *
 *   firebase  the Firebase user (by UID), after which its old ID tokens are
 *             refused for two hours (deleted_identities).
 *   storage   everything under the account's prefixes in R2 (the save and
 *             every avatar photo).
 *   data      every database row, children first, in one batch, after the
 *             storage step. An insert still in flight either lands before
 *             it (and is deleted by it) or fails its foreign keys after it.
 *
 * When all three are done the deletion is complete and reported as
 * deleted. A step that fails is retried by the cron until it finishes; the
 * steps are independent, so a Firebase failure doesn't hold back the
 * erasure of history and files. A deletion still unfinished after a day is
 * logged and the operator is emailed, once a day.
 *
 * Behind the scenes, about a minute after completing, the cron sweeps the
 * account's stored files once more, for an upload that was still in
 * progress and failed to remove itself (see setAvatarPhoto and putSave).
 * It never changes what the person is told.
 */

/** What the client sends with the Delete button (never typed by the person). */
export const DELETE_CONFIRMATION = 'delete my account';
/** A deletion needs a sign-in at most this old. */
export const RECENT_SIGN_IN_SEC = 5 * 60;
const CLOCK_SKEW_SEC = 30;
/** The background sweep runs this long after a deletion completes. */
export const FINAL_SWEEP_DELAY_MS = 60 * 1000;
/** Old tokens of a deleted Firebase user stay refused this long (1-hour tokens, plus skew). */
export const DELETED_IDENTITY_TTL_MS = 2 * 60 * 60 * 1000;
const CLAIM_MS = 5 * 60 * 1000;
const MAX_BACKOFF_MS = 60 * 60 * 1000;
export const STUCK_AFTER_MS = 24 * 60 * 60 * 1000;
const ALERT_EVERY_MS = 24 * 60 * 60 * 1000;
/** Completed rows (and their receipts) are kept this long, then removed. */
const COMPLETED_RETENTION_MS = 30 * 24 * 60 * 60 * 1000;
const SWEEP_BATCH = 10;
/** Where a stuck deletion is reported. */
export const OPERATOR_EMAIL = EMAIL_REPLY_TO;

export interface DeletionDeps extends GoogleAuthDeps {
	now?: () => number;
}

const iso = (ms: number) => new Date(ms).toISOString();

async function sha256Hex(value: string): Promise<string> {
	const digest = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(value));
	return [...new Uint8Array(digest)].map((b) => b.toString(16).padStart(2, '0')).join('');
}

function randomReceipt(): string {
	const bytes = crypto.getRandomValues(new Uint8Array(32));
	return [...bytes].map((b) => b.toString(16).padStart(2, '0')).join('');
}

/* --- Asking for deletion -------------------------------------------------- */

/**
 * Revokes the account and records its deletion, in one batch, and returns a
 * new receipt. If the account is already being deleted, only a new receipt
 * is added: the existing cleanup, its claim and its progress are untouched.
 */
export async function requestDeletion(
	env: Env,
	accountId: string,
	role: Role,
	nowMs = Date.now(),
): Promise<string> {
	const now = iso(nowMs);
	const receipt = randomReceipt();
	const receiptHash = await sha256Hex(receipt);
	const addReceipt = env.DB.prepare(
		`INSERT INTO account_deletion_receipts (receipt_hash, account_id, created_at) VALUES (?, ?, ?)`,
	).bind(receiptHash, accountId, now);

	try {
		await env.DB.batch([
			// Fails the batch (primary key) if a deletion was already asked for.
			env.DB.prepare(
				`INSERT INTO account_deletions (account_id, role, requested_at, next_attempt_at) VALUES (?, ?, ?, ?)`,
			).bind(accountId, role, now, now),
			addReceipt,
			env.DB.prepare(`UPDATE accounts SET deleted_at = ? WHERE account_id = ? AND deleted_at IS NULL`).bind(
				now,
				accountId,
			),
			env.DB.prepare(
				`INSERT OR IGNORE INTO deleted_identities (provider, provider_uid, account_id)
         SELECT provider, provider_uid, account_id FROM account_identities WHERE account_id = ?`,
			).bind(accountId),
			env.DB.prepare(
				`UPDATE devices SET revoked_at = ? WHERE owner_account_id = ? AND revoked_at IS NULL`,
			).bind(now, accountId),
			env.DB.prepare(`DELETE FROM caretaker_player_bindings WHERE caretaker_id = ? OR player_id = ?`).bind(
				accountId,
				accountId,
			),
			env.DB.prepare(`DELETE FROM caretaker_player_requests WHERE caretaker_id = ? OR player_id = ?`).bind(
				accountId,
				accountId,
			),
			env.DB.prepare(`DELETE FROM push_registrations WHERE account_id = ?`).bind(accountId),
			env.DB.prepare(`DELETE FROM outbox_deliveries WHERE recipient_account_id = ?`).bind(accountId),
			env.DB.prepare(`DELETE FROM outbox WHERE account_id = ?`).bind(accountId),
			// A Caretaker's tasks go with them; a Player's own requests stay.
			env.DB.prepare(
				`DELETE FROM tasks WHERE created_by_account_id = ? AND created_by_role = 'caretaker'`,
			).bind(accountId),
		]);
	} catch (err) {
		const existing = await env.DB.prepare(`SELECT 1 FROM account_deletions WHERE account_id = ?`)
			.bind(accountId)
			.first();
		if (!existing) throw err;
		await addReceipt.run();
	}
	return receipt;
}

/**
 * DELETE /v1/account { confirm: "delete my account" }, with a Firebase ID
 * token from a sign-in at most five minutes old. Access ends, then the
 * whole deletion runs before answering: 200 { status: "deleted", receipt }
 * when it finished, or 202 { status: "deleting", receipt } when a step
 * failed and the cron will finish it. A sign-in whose sign-up never
 * finished has only a Firebase user, which is deleted: 200 { status:
 * "deleted" }.
 */
export async function handleDeleteAccount(
	request: Request,
	env: Env,
	getKey?: jose.JWTVerifyGetKey,
	deps: DeletionDeps = {},
): Promise<Response> {
	const token = bearerFrom(request);
	if (token && isDeviceToken(token)) {
		throw new DeviceError('device_not_allowed', 'A headset can’t do this. Use the website or the app.');
	}
	if (!token) {
		throw new AuthError('unauthorized', 'Sign in again to delete your account.');
	}
	const identity = await verifyFirebaseIdToken(token, env.FIREBASE_PROJECT_ID, getKey);
	const nowMs = (deps.now ?? Date.now)();
	const nowSec = Math.floor(nowMs / 1000);
	const authTime = identity.authTime;
	if (
		authTime === undefined ||
		!Number.isFinite(authTime) ||
		authTime > nowSec + CLOCK_SKEW_SEC ||
		nowSec - authTime > RECENT_SIGN_IN_SEC
	) {
		return json({ error: 'recent_sign_in_required', message: 'Sign in again to delete your account.' }, 401);
	}

	let body: unknown;
	try {
		body = JSON.parse((await request.text()) || '{}');
	} catch {
		throw new ValidationError('Request body must be JSON.');
	}
	const confirm =
		typeof body === 'object' && body !== null ? (body as { confirm?: unknown }).confirm : undefined;
	if (confirm !== DELETE_CONFIRMATION) {
		throw new ValidationError(`confirm must be "${DELETE_CONFIRMATION}".`);
	}

	// The account, or, once its rows are gone but the deletion isn't finished
	// (say Firebase is still being retried), the deletion it belongs to.
	const account =
		(await lookupIdentityAnyState(env, identity.sub)) ??
		(await env.DB.prepare(
			`SELECT d.account_id AS accountId, d.role
       FROM deleted_identities i JOIN account_deletions d ON d.account_id = i.account_id
       WHERE i.provider = ? AND i.provider_uid = ?`,
		)
			.bind(AUTH_PROVIDER_FIREBASE, identity.sub)
			.first<{ accountId: string; role: Role }>());
	if (!account) {
		await deleteFirebaseUser(env, identity.sub, deps);
		return json({ status: 'deleted' }, 200);
	}
	const receipt = await requestDeletion(env, account.accountId, account.role, nowMs);
	let complete = false;
	try {
		complete = await runDeletion(env, account.accountId, deps);
	} catch {
		// Access has ended; the cron finishes the rest.
	}
	return complete ? json({ status: 'deleted', receipt }, 200) : json({ status: 'deleting', receipt }, 202);
}

/**
 * GET /v1/account-deletions/{receipt}: "deleting" or "deleted". Needs no
 * sign-in (the person has signed out by then) and says nothing else; an
 * unknown receipt is 404.
 */
export async function handleDeletionStatus(env: Env, receipt: string): Promise<Response> {
	const notFound = () =>
		json({ error: 'not_found', message: 'No such deletion.' }, 404, { 'Cache-Control': 'no-store' });
	if (!/^[0-9a-f]{64}$/.test(receipt)) return notFound();
	const row = await env.DB.prepare(
		`SELECT d.completed_at FROM account_deletion_receipts r
     JOIN account_deletions d ON d.account_id = r.account_id
     WHERE r.receipt_hash = ?`,
	)
		.bind(await sha256Hex(receipt))
		.first<{ completed_at: string | null }>();
	if (!row) return notFound();
	return json({ status: row.completed_at ? 'deleted' : 'deleting' }, 200, { 'Cache-Control': 'no-store' });
}

/* --- Cleanup -------------------------------------------------------------- */

type DeletionRow = {
	account_id: string;
	role: Role;
	requested_at: string;
	firebase_done_at: string | null;
	storage_done_at: string | null;
	data_done_at: string | null;
	attempts: number;
};

/** A code safe to store and log: never a message from a provider. */
function errorCode(err: unknown, fallback: string): string {
	const message = err instanceof Error ? err.message : '';
	return /^[A-Z0-9_]{3,60}$/.test(message) ? message : fallback;
}

/**
 * The database rows, children first, in one batch. Everything is found by
 * the account ID, including rows that have no foreign key to the account
 * (jobs, deliveries, deleted-task markers), so nothing is missed.
 */
function dataStatements(env: Env, accountId: string, now: string): D1PreparedStatement[] {
	const s = (sql: string, ...values: unknown[]) => env.DB.prepare(sql).bind(...values);
	const id = accountId;
	return [
		s(`DELETE FROM gameplay_events WHERE player_id = ?`, id),
		s(`DELETE FROM sessions WHERE player_id = ?`, id),
		s(`DELETE FROM outbox_deliveries WHERE recipient_account_id = ?`, id),
		s(
			`DELETE FROM outbox
       WHERE account_id = ?
          OR (kind = 'welcome_email' AND subject_id = ?)
          OR (kind = 'task_created' AND subject_id IN (
                SELECT task_id FROM tasks WHERE player_id = ? OR created_by_account_id = ?))`,
			id,
			id,
			id,
			id,
		),
		s(`DELETE FROM deleted_task_ids WHERE player_id = ?`, id),
		s(
			`DELETE FROM tasks WHERE player_id = ? OR (created_by_account_id = ? AND created_by_role = 'caretaker')`,
			id,
			id,
		),
		s(`UPDATE tasks SET created_by_account_id = NULL WHERE created_by_account_id = ?`, id),
		s(`UPDATE tasks SET done_by_account_id = NULL WHERE done_by_account_id = ?`, id),
		s(`DELETE FROM device_authorizations WHERE approved_account_id = ?`, id),
		s(`DELETE FROM devices WHERE owner_account_id = ?`, id),
		s(`DELETE FROM code_entry_attempts WHERE account_id = ?`, id),
		s(`DELETE FROM caretaker_player_requests WHERE caretaker_id = ? OR player_id = ?`, id, id),
		s(`DELETE FROM caretaker_player_bindings WHERE caretaker_id = ? OR player_id = ?`, id, id),
		s(`DELETE FROM push_registrations WHERE account_id = ?`, id),
		s(`DELETE FROM players WHERE player_id = ?`, id),
		s(`DELETE FROM caretakers WHERE caretaker_id = ?`, id),
		s(`DELETE FROM account_identities WHERE account_id = ?`, id),
		s(`DELETE FROM accounts WHERE account_id = ?`, id),
		s(`UPDATE account_deletions SET data_done_at = ? WHERE account_id = ?`, now, id),
	];
}

async function deleteFirebaseUsers(env: Env, accountId: string, deps: DeletionDeps, nowMs: number) {
	const pending = await env.DB.prepare(
		`SELECT provider, provider_uid FROM deleted_identities WHERE account_id = ? AND provider_deleted_at IS NULL`,
	)
		.bind(accountId)
		.all<{ provider: string; provider_uid: string }>();
	for (const identity of pending.results ?? []) {
		if (identity.provider !== AUTH_PROVIDER_FIREBASE) throw new Error('UNKNOWN_PROVIDER');
		await deleteFirebaseUser(env, identity.provider_uid, deps);
		await env.DB.prepare(
			`UPDATE deleted_identities SET provider_deleted_at = ?, expires_at = ?
       WHERE provider = ? AND provider_uid = ?`,
		)
			.bind(iso(nowMs), iso(nowMs + DELETED_IDENTITY_TTL_MS), identity.provider, identity.provider_uid)
			.run();
	}
}

async function sweepStorage(env: Env, accountId: string) {
	await deletePrefix(env.SAVES, savePrefix(accountId));
	await deletePrefix(env.AVATARS, avatarPrefix(accountId));
}

/**
 * Works on one deletion, if it's due and not claimed by another worker.
 * Every step is safe to repeat, so a worker whose claim expired can at
 * worst repeat work, never undo it. Returns true when it completed.
 */
export async function runDeletion(env: Env, accountId: string, deps: DeletionDeps = {}): Promise<boolean> {
	const nowMs = (deps.now ?? Date.now)();
	const now = iso(nowMs);
	const claim = crypto.randomUUID();
	const claimed = await env.DB.prepare(
		`UPDATE account_deletions SET claim_token = ?, claim_expires_at = ?
     WHERE account_id = ? AND completed_at IS NULL AND next_attempt_at <= ?
       AND (claim_token IS NULL OR claim_expires_at <= ?)`,
	)
		.bind(claim, iso(nowMs + CLAIM_MS), accountId, now, now)
		.run();
	if ((claimed.meta?.changes ?? 0) !== 1) return false;
	const row = await env.DB.prepare(`SELECT * FROM account_deletions WHERE account_id = ?`)
		.bind(accountId)
		.first<DeletionRow>();
	if (!row) return false;

	const errors: string[] = [];

	if (!row.firebase_done_at) {
		try {
			await deleteFirebaseUsers(env, accountId, deps, nowMs);
			row.firebase_done_at = now;
		} catch (err) {
			errors.push(errorCode(err, 'FIREBASE_FAILED'));
		}
	}

	if (!row.storage_done_at) {
		try {
			await sweepStorage(env, accountId);
			row.storage_done_at = now;
		} catch (err) {
			errors.push(errorCode(err, 'STORAGE_FAILED'));
		}
	}

	if (row.storage_done_at && !row.data_done_at) {
		try {
			await env.DB.batch(dataStatements(env, accountId, now));
			row.data_done_at = now;
		} catch (err) {
			errors.push(errorCode(err, 'DATA_FAILED'));
		}
	}

	const complete = Boolean(row.firebase_done_at && row.storage_done_at && row.data_done_at);
	const failed = errors.length > 0;
	const attempts = failed ? row.attempts + 1 : row.attempts;
	const backoffMs = Math.min(MAX_BACKOFF_MS, 60_000 * 2 ** Math.min(attempts, 10));
	const next = complete || !failed ? now : iso(nowMs + backoffMs);
	await env.DB.prepare(
		`UPDATE account_deletions
     SET firebase_done_at = ?, storage_done_at = ?, completed_at = ?, attempts = ?, next_attempt_at = ?,
         last_error = ?, claim_token = NULL, claim_expires_at = NULL
     WHERE account_id = ? AND claim_token = ?`,
	)
		.bind(
			row.firebase_done_at,
			row.storage_done_at,
			complete ? now : null,
			attempts,
			next,
			failed ? errors.join(',').slice(0, 200) : null,
			accountId,
			claim,
		)
		.run();
	return complete;
}

/** Tells the operator a deletion has been stuck for a day. No personal data. */
async function alertStuck(
	env: Env,
	row: { account_id: string; requested_at: string; last_error: string | null },
) {
	console.error(
		JSON.stringify({ event: 'account_deletion_stuck', accountId: row.account_id, lastError: row.last_error }),
	);
	if (!env.EMAIL) return;
	const text = [
		'An account deletion has not finished after a day.',
		'',
		`Account ID: ${row.account_id}`,
		`Asked for: ${row.requested_at}`,
		`Last error: ${row.last_error ?? 'none recorded'}`,
		'',
		'It is retried automatically. To find out why it is stuck, see "Account deletion" in',
		'Server/cloudflare/worker/README.md.',
	].join('\n');
	await env.EMAIL.send({
		to: OPERATOR_EMAIL,
		from: EMAIL_FROM,
		subject: 'An Ability Arcade account deletion is stuck',
		text,
		html: `<pre>${text.replace(/&/g, '&amp;').replace(/</g, '&lt;')}</pre>`,
	});
}

/**
 * The cron's share: prune finished records and expired sign-in markers, work
 * on due deletions (a failure in one never stops the others), and report
 * any stuck for a day. Returns how many completed.
 */
export async function runDeletions(env: Env, deps: DeletionDeps = {}): Promise<number> {
	const nowMs = (deps.now ?? Date.now)();
	const now = iso(nowMs);
	// The background sweep, about a minute after each completed deletion.
	const toSweep = await env.DB.prepare(
		`SELECT account_id FROM account_deletions
     WHERE completed_at IS NOT NULL AND final_sweep_done_at IS NULL AND completed_at <= ?
     LIMIT ?`,
	)
		.bind(iso(nowMs - FINAL_SWEEP_DELAY_MS), SWEEP_BATCH)
		.all<{ account_id: string }>();
	for (const { account_id } of toSweep.results ?? []) {
		try {
			await sweepStorage(env, account_id);
			await env.DB.prepare(`UPDATE account_deletions SET final_sweep_done_at = ? WHERE account_id = ?`)
				.bind(now, account_id)
				.run();
		} catch (err) {
			// Tried again next minute.
			console.error(
				JSON.stringify({
					event: 'account_deletion_sweep_error',
					accountId: account_id,
					code: errorCode(err, 'STORAGE_FAILED'),
				}),
			);
		}
	}

	await env.DB.batch([
		env.DB.prepare(
			`DELETE FROM account_deletions
       WHERE completed_at IS NOT NULL AND completed_at < ? AND final_sweep_done_at IS NOT NULL`,
		).bind(iso(nowMs - COMPLETED_RETENTION_MS)),
		env.DB.prepare(`DELETE FROM deleted_identities WHERE expires_at IS NOT NULL AND expires_at <= ?`).bind(
			now,
		),
	]);

	const due = await env.DB.prepare(
		`SELECT account_id FROM account_deletions
     WHERE completed_at IS NULL AND next_attempt_at <= ? AND (claim_token IS NULL OR claim_expires_at <= ?)
     ORDER BY next_attempt_at LIMIT ?`,
	)
		.bind(now, now, SWEEP_BATCH)
		.all<{ account_id: string }>();
	let completed = 0;
	for (const { account_id } of due.results ?? []) {
		try {
			if (await runDeletion(env, account_id, deps)) completed++;
		} catch (err) {
			console.error(
				JSON.stringify({
					event: 'account_deletion_error',
					accountId: account_id,
					code: errorCode(err, 'UNEXPECTED'),
				}),
			);
		}
	}

	const stuck = await env.DB.prepare(
		`SELECT account_id, requested_at, last_error FROM account_deletions
     WHERE completed_at IS NULL AND requested_at <= ? AND (last_alert_at IS NULL OR last_alert_at <= ?)`,
	)
		.bind(iso(nowMs - STUCK_AFTER_MS), iso(nowMs - ALERT_EVERY_MS))
		.all<{ account_id: string; requested_at: string; last_error: string | null }>();
	for (const row of stuck.results ?? []) {
		try {
			await alertStuck(env, row);
		} catch {
			// Logged above; the email is tried again tomorrow.
		}
		await env.DB.prepare(`UPDATE account_deletions SET last_alert_at = ? WHERE account_id = ?`)
			.bind(now, row.account_id)
			.run();
	}
	return completed;
}
