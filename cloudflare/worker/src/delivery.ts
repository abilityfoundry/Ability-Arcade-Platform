import type { Env } from './constants';
import { getGoogleAccessToken, SCOPE_FIREBASE_MESSAGING, type GoogleAuthDeps } from './firebaseAdmin';
import { ValidationError } from './validate';

/**
 * Delivery: push notifications to the companion app when a Player raises a
 * task, and the welcome email for a new account.
 *
 * Work is written to the outbox in the same D1 batch as what caused it
 * (outboxForNewTask, outboxForNewAccount), one job per event. It's attempted
 * straight after the response and swept by a cron every minute. A job is
 * claimed with a random token first; only that token may finish or
 * reschedule it, and a claim that outlives CLAIM_SEC can be taken again.
 *
 * Delivery is at least once, not exactly once: a provider can accept a
 * message and the Worker stop before recording it, and the retry sends it
 * again. Five attempts in total, never after the job's absolute expiry.
 *
 * Nothing here logs task text, email addresses, FCM tokens, OAuth tokens or
 * provider responses; last_error holds a code.
 */

export const CLAIM_SEC = 90;
export const MAX_ATTEMPTS = 5;
/** Waits after attempts 1-4, in minutes, before jitter. */
const BACKOFF_MIN = [1, 2, 5, 10];
export const TASK_PUSH_LIFETIME_MS = 60 * 60 * 1000;
export const WELCOME_EMAIL_LIFETIME_MS = 7 * 24 * 60 * 60 * 1000;
export const REGISTRATION_IDLE_DAYS = 60;
export const FINISHED_JOB_RETENTION_DAYS = 30;
const SWEEP_BATCH = 10;
const REQUEST_TIMEOUT_MS = 10_000;

export const EMAIL_FROM = 'Ability Arcade <hello@abilityarcade.com>';
export const EMAIL_REPLY_TO = 'info@abilityfoundry.org';

/** Cloudflare Email Service's send_email binding (the parts used here). */
export interface EmailSender {
	send(message: {
		to: string;
		from: string;
		replyTo?: string;
		subject: string;
		html: string;
		text: string;
	}): Promise<unknown>;
}

export interface DeliveryDeps extends GoogleAuthDeps {
	/** Randomness for retry jitter; tests pin it. */
	random?: () => number;
}

const iso = (ms: number) => new Date(ms).toISOString();
const DAY_MS = 24 * 60 * 60 * 1000;

/* --- Enqueueing (in the same batch as the event) ------------------------ */

/**
 * The outbox row for a task this request just created, by a Player. Part of
 * the task's own batch: it inserts only where the task row exists with this
 * request's created_at and was set by a Player, so a retry or a Caretaker's
 * task makes no job, and UNIQUE(kind, subject_id) keeps it to one.
 */
export function outboxForNewTask(env: Env, taskId: string, createdAt: string): D1PreparedStatement {
	return env.DB.prepare(
		`INSERT INTO outbox (job_id, kind, subject_id, account_id, next_attempt_at, expires_at, created_at)
     SELECT ?, 'task_created', task_id, player_id, ?, ?, ?
     FROM tasks WHERE task_id = ? AND created_at = ? AND created_by_role = 'player'
     ON CONFLICT (kind, subject_id) DO NOTHING`,
	).bind(
		crypto.randomUUID(),
		createdAt,
		iso(Date.parse(createdAt) + TASK_PUSH_LIFETIME_MS),
		createdAt,
		taskId,
		createdAt,
	);
}

/** The welcome email for an account created in the same batch. */
export function outboxForNewAccount(env: Env, accountId: string, createdAt: string): D1PreparedStatement {
	return env.DB.prepare(
		`INSERT INTO outbox (job_id, kind, subject_id, account_id, next_attempt_at, expires_at, created_at)
     VALUES (?, 'welcome_email', ?, ?, ?, ?, ?)
     ON CONFLICT (kind, subject_id) DO NOTHING`,
	).bind(
		crypto.randomUUID(),
		accountId,
		accountId,
		createdAt,
		iso(Date.parse(createdAt) + WELCOME_EMAIL_LIFETIME_MS),
		createdAt,
	);
}

/* --- Claiming ------------------------------------------------------------ */

type Job = {
	job_id: string;
	kind: 'task_created' | 'welcome_email';
	subject_id: string;
	attempts: number;
	expires_at: string;
	recipients_chosen_at: string | null;
};

/** Takes a due job, or returns null if someone else has it or it isn't due. */
export async function claimJob(
	env: Env,
	jobId: string,
	nowMs: number,
): Promise<{ job: Job; token: string } | null> {
	const token = crypto.randomUUID();
	const now = iso(nowMs);
	const result = await env.DB.prepare(
		`UPDATE outbox SET claim_token = ?, claim_expires_at = ?, attempts = attempts + 1
     WHERE job_id = ? AND status = 'pending' AND next_attempt_at <= ?
       AND (claim_token IS NULL OR claim_expires_at <= ?)`,
	)
		.bind(token, iso(nowMs + CLAIM_SEC * 1000), jobId, now, now)
		.run();
	if ((result.meta?.changes ?? 0) !== 1) return null;
	const job = await env.DB.prepare(
		`SELECT job_id, kind, subject_id, attempts, expires_at, recipients_chosen_at FROM outbox WHERE job_id = ?`,
	)
		.bind(jobId)
		.first<Job>();
	return job ? { job, token } : null;
}

/** Finishes a job, only for the claim that holds it. */
async function finish(
	env: Env,
	jobId: string,
	token: string,
	status: 'done' | 'failed' | 'dropped',
	code: string | null,
	nowMs: number,
) {
	const result = await env.DB.prepare(
		`UPDATE outbox SET status = ?, last_error = ?, finished_at = ?, claim_token = NULL, claim_expires_at = NULL
     WHERE job_id = ? AND claim_token = ?`,
	)
		.bind(status, code, iso(nowMs), jobId, token)
		.run();
	return (result.meta?.changes ?? 0) === 1;
}

/** Schedules the next attempt, only for the claim that holds it. */
async function reschedule(env: Env, jobId: string, token: string, nextMs: number, code: string) {
	const result = await env.DB.prepare(
		`UPDATE outbox SET next_attempt_at = ?, last_error = ?, claim_token = NULL, claim_expires_at = NULL
     WHERE job_id = ? AND claim_token = ?`,
	)
		.bind(iso(nextMs), code, jobId, token)
		.run();
	return (result.meta?.changes ?? 0) === 1;
}

/** When to try again after `attempts` attempts: backoff with ±20% jitter, at least Retry-After. */
function nextAttemptMs(attempts: number, nowMs: number, retryAfterSec: number, deps: DeliveryDeps): number {
	const base = BACKOFF_MIN[Math.min(attempts, BACKOFF_MIN.length) - 1] * 60_000;
	const jitter = 1 + ((deps.random ?? Math.random)() * 0.4 - 0.2);
	return nowMs + Math.max(base * jitter, retryAfterSec * 1000);
}

/* --- Push (FCM) ---------------------------------------------------------- */

export type PushOutcome =
	| { kind: 'sent' }
	| { kind: 'retry'; code: string; retryAfterSec: number }
	| { kind: 'invalid_token'; code: string }
	| { kind: 'failed'; code: string };

function retryAfterSeconds(response: Response): number {
	const value = Number(response.headers.get('Retry-After'));
	return Number.isFinite(value) && value > 0 ? value : 0;
}

/**
 * Sorts an FCM answer into sent, retry later, token no longer valid (the
 * registration should go), or failed (a payload problem: the registration
 * stays). Authentication and APNs configuration errors are retried: they're
 * the server's setup, not the phone.
 */
export async function classifyFcmResponse(response: Response): Promise<PushOutcome> {
	if (response.ok) return { kind: 'sent' };
	let status = '';
	let errorCode = '';
	let message = '';
	try {
		const body = (await response.json()) as {
			error?: { status?: string; message?: string; details?: { '@type'?: string; errorCode?: string }[] };
		};
		status = body.error?.status ?? '';
		message = body.error?.message ?? '';
		errorCode = body.error?.details?.find((d) => d.errorCode)?.errorCode ?? status;
	} catch {
		// No JSON: sorted by HTTP status below.
	}
	const code = errorCode || String(response.status);
	if (code === 'UNREGISTERED' || code === 'SENDER_ID_MISMATCH' || response.status === 404) {
		return { kind: 'invalid_token', code };
	}
	if (code === 'INVALID_ARGUMENT' || response.status === 400) {
		return /registration token/i.test(message)
			? { kind: 'invalid_token', code: 'INVALID_ARGUMENT_TOKEN' }
			: { kind: 'failed', code: 'INVALID_ARGUMENT_PAYLOAD' };
	}
	return { kind: 'retry', code, retryAfterSec: retryAfterSeconds(response) };
}

/** The message for one phone: a visible notification, IDs-only data. */
export function taskPushMessage(
	fcmToken: string,
	playerId: string,
	taskId: string,
	playerName: string | null,
	expiresAtMs: number,
	nowMs: number,
) {
	const ttlSec = Math.max(1, Math.floor((expiresAtMs - nowMs) / 1000));
	const tag = `player-${playerId}`;
	return {
		message: {
			token: fcmToken,
			notification: {
				// The request itself stays in the app: a locked phone shows only who.
				title: `${playerName || 'A player'} sent a request`,
				body: 'Open Ability Arcade to see it.',
			},
			data: { kind: 'task_created', taskId, playerId },
			android: {
				priority: 'HIGH',
				ttl: `${ttlSec}s`,
				notification: { tag, channel_id: 'requests' },
			},
			apns: {
				headers: {
					'apns-push-type': 'alert',
					'apns-priority': '10',
					'apns-expiration': String(Math.floor(expiresAtMs / 1000)),
					'apns-collapse-id': tag,
				},
				payload: { aps: { sound: 'default' } },
			},
		},
	};
}

async function sendPush(env: Env, deps: DeliveryDeps, body: unknown): Promise<PushOutcome> {
	const fetchImpl = deps.fetchImpl ?? fetch;
	let accessToken: string;
	try {
		accessToken = await getGoogleAccessToken(env, deps, SCOPE_FIREBASE_MESSAGING);
	} catch {
		return { kind: 'retry', code: 'OAUTH_FAILED', retryAfterSec: 0 };
	}
	try {
		const response = await fetchImpl(
			`https://fcm.googleapis.com/v1/projects/${env.FIREBASE_PROJECT_ID}/messages:send`,
			{
				method: 'POST',
				headers: { Authorization: `Bearer ${accessToken}`, 'Content-Type': 'application/json' },
				body: JSON.stringify(body),
				signal: AbortSignal.timeout(REQUEST_TIMEOUT_MS),
			},
		);
		return classifyFcmResponse(response);
	} catch {
		return { kind: 'retry', code: 'NETWORK', retryAfterSec: 0 };
	}
}

type DeliveryRow = { installation_id: string; recipient_account_id: string; token_version: number };

async function deliverTaskPush(env: Env, deps: DeliveryDeps, job: Job, token: string, nowMs: number) {
	const task = await env.DB.prepare(
		`SELECT t.task_id, t.player_id, t.status, p.display_name
     FROM tasks t JOIN players p ON p.player_id = t.player_id WHERE t.task_id = ?`,
	)
		.bind(job.subject_id)
		.first<{ task_id: string; player_id: string; status: string; display_name: string | null }>();
	if (!task || task.status !== 'open') return finish(env, job.job_id, token, 'dropped', 'TASK_CLOSED', nowMs);

	// Recipients are chosen once, at the first delivery that gets this far:
	// every phone of every Caretaker linked right now. Later retries only
	// re-check these; Caretakers linked afterwards aren't added.
	if (job.recipients_chosen_at === null) {
		await env.DB.batch([
			env.DB.prepare(
				`INSERT INTO outbox_deliveries (job_id, installation_id, recipient_account_id, token_version)
         SELECT ?, r.installation_id, r.account_id, r.token_version
         FROM caretaker_player_bindings b JOIN push_registrations r ON r.account_id = b.caretaker_id
         WHERE b.player_id = ?
         ON CONFLICT (job_id, installation_id) DO NOTHING`,
			).bind(job.job_id, task.player_id),
			env.DB.prepare(`UPDATE outbox SET recipients_chosen_at = ? WHERE job_id = ? AND claim_token = ?`).bind(
				iso(nowMs),
				job.job_id,
				token,
			),
		]);
	}

	const pending = await env.DB.prepare(
		`SELECT installation_id, recipient_account_id, token_version FROM outbox_deliveries
     WHERE job_id = ? AND status = 'pending'`,
	)
		.bind(job.job_id)
		.all<DeliveryRow>();

	let retryAfterSec = 0;
	let anyRetry = false;
	const expiresAtMs = Date.parse(job.expires_at);
	for (const d of pending.results ?? []) {
		// Still linked, and this install still signed in as this recipient. A
		// token FCM refreshed since goes to the new token; an install now signed
		// in as someone else doesn't get it.
		const reg = await env.DB.prepare(
			`SELECT r.fcm_token FROM push_registrations r
       JOIN caretaker_player_bindings b ON b.caretaker_id = r.account_id AND b.player_id = ?
       WHERE r.installation_id = ? AND r.account_id = ?`,
		)
			.bind(task.player_id, d.installation_id, d.recipient_account_id)
			.first<{ fcm_token: string }>();
		const mark = (status: string, code: string | null) =>
			env.DB.prepare(
				`UPDATE outbox_deliveries SET status = ?, last_error = ?, attempts = attempts + 1
         WHERE job_id = ? AND installation_id = ?`,
			)
				.bind(status, code, job.job_id, d.installation_id)
				.run();
		if (!reg) {
			await mark('dropped', 'RECIPIENT_CHANGED');
			continue;
		}
		const outcome = await sendPush(
			env,
			deps,
			taskPushMessage(reg.fcm_token, task.player_id, task.task_id, task.display_name, expiresAtMs, nowMs),
		);
		if (outcome.kind === 'sent') {
			await mark('sent', null);
		} else if (outcome.kind === 'invalid_token') {
			await mark('dropped', outcome.code);
			// Only if it's still the token that failed: a fresh replacement stays.
			await env.DB.prepare(`DELETE FROM push_registrations WHERE installation_id = ? AND fcm_token = ?`)
				.bind(d.installation_id, reg.fcm_token)
				.run();
		} else if (outcome.kind === 'failed') {
			await mark('failed', outcome.code);
		} else {
			anyRetry = true;
			retryAfterSec = Math.max(retryAfterSec, outcome.retryAfterSec);
			await env.DB.prepare(
				`UPDATE outbox_deliveries SET last_error = ?, attempts = attempts + 1 WHERE job_id = ? AND installation_id = ?`,
			)
				.bind(outcome.code, job.job_id, d.installation_id)
				.run();
		}
	}

	if (!anyRetry) return finish(env, job.job_id, token, 'done', null, nowMs);
	const next = nextAttemptMs(job.attempts, nowMs, retryAfterSec, deps);
	if (job.attempts >= MAX_ATTEMPTS || next >= expiresAtMs) {
		await env.DB.prepare(
			`UPDATE outbox_deliveries SET status = 'failed' WHERE job_id = ? AND status = 'pending'`,
		)
			.bind(job.job_id)
			.run();
		return finish(env, job.job_id, token, 'failed', 'RETRIES_EXHAUSTED', nowMs);
	}
	return reschedule(env, job.job_id, token, next, 'RETRY');
}

/* --- Email -------------------------------------------------------------- */

export function welcomeEmail(role: 'player' | 'caretaker', displayName: string | null) {
	const hello = displayName ? `Hello ${displayName},` : 'Hello,';
	const next =
		role === 'player'
			? 'You can play in your browser at abilityarcade.com/play, and link your VR headset at abilityarcade.com/link. Your progress is kept in one place.'
			: 'You can ask to connect with the players you support from your Caretaker account at abilityarcade.com/caretaker-account.';
	const kind = role === 'player' ? 'Player' : 'Caretaker';
	const text = `${hello}

Your Ability Arcade ${kind} account is ready.

${next}

Questions? Reply to this email.

Ability Arcade, from Ability Foundry
https://abilityarcade.com`;
	const escape = (s: string) => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
	const html = `<!doctype html><html lang="en"><body style="font-family: sans-serif; font-size: 18px; line-height: 1.5; color: #102a43;">
<p>${escape(hello)}</p>
<p>Your Ability Arcade ${kind} account is ready.</p>
<p>${escape(next)}</p>
<p>Questions? Reply to this email.</p>
<p>Ability Arcade, from Ability Foundry<br><a href="https://abilityarcade.com">abilityarcade.com</a></p>
</body></html>`;
	return { subject: `Your Ability Arcade ${kind} account is ready`, text, html };
}

async function deliverWelcome(env: Env, deps: DeliveryDeps, job: Job, token: string, nowMs: number) {
	const account = await env.DB.prepare(
		`SELECT a.role, COALESCE(p.email, c.email) AS email, COALESCE(p.display_name, c.display_name) AS display_name
     FROM accounts a
     LEFT JOIN players p ON p.player_id = a.account_id
     LEFT JOIN caretakers c ON c.caretaker_id = a.account_id
     WHERE a.account_id = ?`,
	)
		.bind(job.subject_id)
		.first<{ role: 'player' | 'caretaker'; email: string | null; display_name: string | null }>();
	if (!account || !account.email) return finish(env, job.job_id, token, 'dropped', 'NO_RECIPIENT', nowMs);
	if (!env.EMAIL)
		return reschedule(
			env,
			job.job_id,
			token,
			nextAttemptMs(job.attempts, nowMs, 0, deps),
			'EMAIL_NOT_CONFIGURED',
		);

	const message = welcomeEmail(account.role, account.display_name);
	try {
		await env.EMAIL.send({ to: account.email, from: EMAIL_FROM, replyTo: EMAIL_REPLY_TO, ...message });
		return finish(env, job.job_id, token, 'done', null, nowMs);
	} catch (err) {
		const code =
			typeof (err as { code?: unknown })?.code === 'string'
				? String((err as { code: string }).code)
				: 'SEND_FAILED';
		// A rejected recipient won't succeed on a retry.
		if (/recipient|address|invalid/i.test(code))
			return finish(env, job.job_id, token, 'dropped', code, nowMs);
		const next = nextAttemptMs(job.attempts, nowMs, 0, deps);
		if (job.attempts >= MAX_ATTEMPTS || next >= Date.parse(job.expires_at)) {
			return finish(env, job.job_id, token, 'failed', code, nowMs);
		}
		return reschedule(env, job.job_id, token, next, code);
	}
}

/* --- Running jobs -------------------------------------------------------- */

/** Claims and delivers one job. Returns false if it wasn't claimable. */
export async function deliverJob(
	env: Env,
	jobId: string,
	deps: DeliveryDeps = {},
	nowMs = (deps.now ?? Date.now)(),
) {
	const claimed = await claimJob(env, jobId, nowMs);
	if (!claimed) return false;
	const { job, token } = claimed;
	if (Date.parse(job.expires_at) <= nowMs) {
		await finish(env, job.job_id, token, 'dropped', 'EXPIRED', nowMs);
		return true;
	}
	if (job.kind === 'task_created') await deliverTaskPush(env, deps, job, token, nowMs);
	else await deliverWelcome(env, deps, job, token, nowMs);
	return true;
}

/** Delivers the job for an event straight away (after the response). */
export async function deliverFor(env: Env, kind: Job['kind'], subjectId: string, deps: DeliveryDeps = {}) {
	const row = await env.DB.prepare(`SELECT job_id FROM outbox WHERE kind = ? AND subject_id = ?`)
		.bind(kind, subjectId)
		.first<{ job_id: string }>();
	if (row) await deliverJob(env, row.job_id, deps);
}

/**
 * The cron's sweep: prune, then deliver a bounded batch of due jobs, so it
 * finishes well inside the time a scheduled run is given.
 */
export async function runDue(
	env: Env,
	deps: DeliveryDeps = {},
	nowMs = (deps.now ?? Date.now)(),
): Promise<number> {
	const now = iso(nowMs);
	await env.DB.batch([
		env.DB.prepare(`DELETE FROM outbox WHERE status <> 'pending' AND finished_at < ?`).bind(
			iso(nowMs - FINISHED_JOB_RETENTION_DAYS * DAY_MS),
		),
		env.DB.prepare(`DELETE FROM push_registrations WHERE last_seen_at < ?`).bind(
			iso(nowMs - REGISTRATION_IDLE_DAYS * DAY_MS),
		),
	]);
	const due = await env.DB.prepare(
		`SELECT job_id FROM outbox
     WHERE status = 'pending' AND next_attempt_at <= ? AND (claim_token IS NULL OR claim_expires_at <= ?)
     ORDER BY next_attempt_at LIMIT ?`,
	)
		.bind(now, now, SWEEP_BATCH)
		.all<{ job_id: string }>();
	let delivered = 0;
	for (const { job_id } of due.results ?? []) {
		if (await deliverJob(env, job_id, deps, nowMs)) delivered++;
	}
	return delivered;
}

/* --- Registrations (companion app) -------------------------------------- */

const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export interface RegistrationInput {
	installationId: string;
	fcmToken: string;
	platform: 'ios' | 'android';
	sequence: number;
}

export function parseRegistration(body: Record<string, unknown>): RegistrationInput {
	if (typeof body.installationId !== 'string' || !UUID.test(body.installationId)) {
		throw new ValidationError('installationId must be a UUID the app keeps for this install.');
	}
	if (typeof body.fcmToken !== 'string' || body.fcmToken.length < 1 || body.fcmToken.length > 4096) {
		throw new ValidationError('fcmToken is required.');
	}
	if (body.platform !== 'ios' && body.platform !== 'android')
		throw new ValidationError('platform must be ios or android.');
	if (typeof body.sequence !== 'number' || !Number.isInteger(body.sequence) || body.sequence < 0) {
		throw new ValidationError(
			'sequence must be a whole number that only goes up (for example, milliseconds since 1970).',
		);
	}
	return {
		installationId: body.installationId.toLowerCase(),
		fcmToken: body.fcmToken,
		platform: body.platform,
		sequence: body.sequence,
	};
}

/**
 * Registers (or refreshes) this install for `accountId`. A request older
 * than the last one for this install (a lower sequence) changes nothing, so
 * a delayed request from a previous sign-in can't undo a newer one. The same
 * token under another install moves here.
 */
export async function upsertRegistration(
	env: Env,
	accountId: string,
	input: RegistrationInput,
	nowMs = Date.now(),
) {
	const now = iso(nowMs);
	const results = await env.DB.batch([
		env.DB.prepare(
			`DELETE FROM push_registrations WHERE fcm_token = ? AND installation_id <> ?
       AND NOT EXISTS (SELECT 1 FROM push_registrations WHERE installation_id = ? AND client_sequence > ?)`,
		).bind(input.fcmToken, input.installationId, input.installationId, input.sequence),
		env.DB.prepare(
			`INSERT INTO push_registrations (installation_id, account_id, fcm_token, platform, token_version, client_sequence, created_at, last_seen_at)
       VALUES (?, ?, ?, ?, 1, ?, ?, ?)
       ON CONFLICT (installation_id) DO UPDATE SET
         token_version = CASE WHEN push_registrations.fcm_token <> excluded.fcm_token
                                OR push_registrations.account_id <> excluded.account_id
                              THEN push_registrations.token_version + 1 ELSE push_registrations.token_version END,
         account_id = excluded.account_id,
         fcm_token = excluded.fcm_token,
         platform = excluded.platform,
         client_sequence = excluded.client_sequence,
         last_seen_at = excluded.last_seen_at
       WHERE excluded.client_sequence >= push_registrations.client_sequence`,
		).bind(input.installationId, accountId, input.fcmToken, input.platform, input.sequence, now, now),
	]);
	return { applied: (results[1]?.meta?.changes ?? 0) === 1 };
}

/** Removes this install's registration, only if it's this account's. */
export async function deleteRegistration(env: Env, accountId: string, installationId: string) {
	await env.DB.prepare(`DELETE FROM push_registrations WHERE installation_id = ? AND account_id = ?`)
		.bind(installationId.toLowerCase(), accountId)
		.run();
}
