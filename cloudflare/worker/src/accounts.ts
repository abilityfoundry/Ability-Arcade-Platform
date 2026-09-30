import type { Env } from './constants';
import { outboxForNewAccount } from './delivery';

/**
 * Accounts: one internal account per person, with exactly one role.
 *
 * A sign-in identity (today a Firebase UID) maps to an account through
 * account_identities. The account ID is random and used for all data; the
 * Firebase UID appears only in account_identities. Accounts are created only
 * by explicit sign-up (registerAccount); every other path only resolves an
 * existing one and never creates. A role is set at sign-up and nothing in
 * the API changes it.
 */

export const AUTH_PROVIDER_FIREBASE = 'firebase';

export type Role = 'player' | 'caretaker';
export const ROLES: readonly Role[] = ['player', 'caretaker'];

export interface Account {
	accountId: string;
	role: Role;
}

/**
 * Errors about the caller's account rather than their credentials. Each maps
 * to its own status in mapHandlerError: a valid sign-in with no account yet,
 * an unverified email, or an account of the other role.
 */
export class AccountError extends Error {
	constructor(
		public readonly code: 'account_required' | 'email_unverified' | 'role_conflict',
		message: string,
	) {
		super(message);
		this.name = 'AccountError';
	}
}

export function isRole(value: unknown): value is Role {
	return value === 'player' || value === 'caretaker';
}

/** Everything before the first "@". Used only as an initial display_name default. */
export function deriveDisplayNameFromEmail(email: string): string {
	const at = email.indexOf('@');
	return at > 0 ? email.slice(0, at) : email;
}

export async function lookupAccountByIdentity(
	env: Env,
	providerUid: string,
	provider = AUTH_PROVIDER_FIREBASE,
): Promise<Account | null> {
	const row = await env.DB.prepare(
		`SELECT a.account_id, a.role
     FROM account_identities i
     JOIN accounts a ON a.account_id = i.account_id
     WHERE i.provider = ? AND i.provider_uid = ?`,
	)
		.bind(provider, providerUid)
		.first<{ account_id: string; role: Role }>();
	return row ? { accountId: row.account_id, role: row.role } : null;
}

/**
 * The account with this ID, with its role row present. Null when either is
 * missing, e.g. a session cookie for an account that no longer exists.
 */
export async function lookupAccountById(env: Env, accountId: string): Promise<Account | null> {
	const row = await env.DB.prepare(
		`SELECT a.account_id, a.role
     FROM accounts a
     LEFT JOIN players p ON p.player_id = a.account_id
     LEFT JOIN caretakers c ON c.caretaker_id = a.account_id
     WHERE a.account_id = ? AND (p.player_id IS NOT NULL OR c.caretaker_id IS NOT NULL)`,
	)
		.bind(accountId)
		.first<{ account_id: string; role: Role }>();
	return row ? { accountId: row.account_id, role: row.role } : null;
}

export function requireRole(account: Account, role: Role): void {
	if (account.role !== role) {
		const actual = account.role === 'player' ? 'a Player' : 'a Caretaker';
		throw new AccountError('role_conflict', `This is ${actual} account.`);
	}
}

/**
 * Resolves a signed-in identity to its account, or throws account_required.
 * Never creates. Mirrors the token's email onto the role row, filling
 * display_name only while it's unset.
 */
export async function resolveAccount(env: Env, providerUid: string, email?: string): Promise<Account> {
	const account = await lookupAccountByIdentity(env, providerUid);
	if (!account) {
		throw new AccountError('account_required', 'This sign-in has no Ability Arcade account yet.');
	}
	if (email) {
		const table = account.role === 'player' ? 'players' : 'caretakers';
		const idColumn = account.role === 'player' ? 'player_id' : 'caretaker_id';
		await env.DB.prepare(
			`UPDATE ${table} SET email = ?, display_name = COALESCE(display_name, ?) WHERE ${idColumn} = ?`,
		)
			.bind(email, deriveDisplayNameFromEmail(email), account.accountId)
			.run();
	}
	return account;
}

export interface RegisterInput {
	providerUid: string;
	email?: string;
	emailVerified: boolean;
	role: Role;
}

/**
 * Explicit sign-up. Creates the account, its identity and its role row in
 * one atomic batch. The identity and email come only from a verified token;
 * the account ID is generated here.
 *
 * Already registered (found first, or a concurrent sign-up won the race on
 * the identity's primary key and this batch rolled back): returns the
 * existing account, or role_conflict if it has the other role. Any other
 * database failure is rethrown.
 */
export async function registerAccount(
	env: Env,
	input: RegisterInput,
	nowIso = new Date().toISOString(),
): Promise<{ account: Account; created: boolean }> {
	if (!input.emailVerified) {
		throw new AccountError('email_unverified', 'Verify your email address before choosing an account type.');
	}

	const existing = await lookupAccountByIdentity(env, input.providerUid);
	if (existing) {
		requireRole(existing, input.role);
		return { account: existing, created: false };
	}

	let accountId = crypto.randomUUID();
	while (accountId === input.providerUid) accountId = crypto.randomUUID();

	const email = input.email ?? null;
	const displayName = input.email ? deriveDisplayNameFromEmail(input.email) : null;
	const roleRow =
		input.role === 'player'
			? env.DB.prepare(
					`INSERT INTO players (player_id, created_at, last_seen_at, email, display_name) VALUES (?, ?, ?, ?, ?)`,
				).bind(accountId, nowIso, nowIso, email, displayName)
			: env.DB.prepare(
					`INSERT INTO caretakers (caretaker_id, created_at, last_seen_at, email, display_name) VALUES (?, ?, ?, ?, ?)`,
				).bind(accountId, nowIso, nowIso, email, displayName);

	try {
		await env.DB.batch([
			env.DB.prepare(`INSERT INTO accounts (account_id, role, created_at) VALUES (?, ?, ?)`).bind(
				accountId,
				input.role,
				nowIso,
			),
			env.DB.prepare(
				`INSERT INTO account_identities (provider, provider_uid, account_id, created_at) VALUES (?, ?, ?, ?)`,
			).bind(AUTH_PROVIDER_FIREBASE, input.providerUid, accountId, nowIso),
			roleRow,
			// The welcome email, stored with the account or not at all (delivery.ts).
			outboxForNewAccount(env, accountId, nowIso),
		]);
	} catch (err) {
		const winner = await lookupAccountByIdentity(env, input.providerUid);
		if (!winner) throw err;
		requireRole(winner, input.role);
		return { account: winner, created: false };
	}

	return { account: { accountId, role: input.role }, created: true };
}

export interface AccountProfile extends Account {
	email: string | null;
	displayName: string | null;
}

export async function accountProfile(env: Env, account: Account): Promise<AccountProfile> {
	const row =
		account.role === 'player'
			? await env.DB.prepare(`SELECT email, display_name FROM players WHERE player_id = ?`)
					.bind(account.accountId)
					.first<{ email: string | null; display_name: string | null }>()
			: await env.DB.prepare(`SELECT email, display_name FROM caretakers WHERE caretaker_id = ?`)
					.bind(account.accountId)
					.first<{ email: string | null; display_name: string | null }>();
	return { ...account, email: row?.email ?? null, displayName: row?.display_name ?? null };
}
