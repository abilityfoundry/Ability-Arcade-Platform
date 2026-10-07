import type { Env } from './constants';
import { outboxForNewAccount } from './delivery';
import { getAvatar, type Avatar } from './avatars';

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
 * an unverified email, an account of the other role, or an account that is
 * deleted or being deleted.
 */
export class AccountError extends Error {
	constructor(
		public readonly code: 'account_required' | 'email_unverified' | 'role_conflict' | 'account_deleted',
		message: string,
	) {
		super(message);
		this.name = 'AccountError';
	}
}

export function isRole(value: unknown): value is Role {
	return value === 'player' || value === 'caretaker';
}

export async function lookupAccountByIdentity(
	env: Env,
	providerUid: string,
	provider = AUTH_PROVIDER_FIREBASE,
): Promise<Account | null> {
	const found = await lookupIdentityAnyState(env, providerUid, provider);
	return found && !found.deletedAt ? { accountId: found.accountId, role: found.role } : null;
}

/**
 * The account an identity maps to, including one being deleted, for the
 * two places that must tell "never registered" from "being deleted":
 * sign-in and the deletion request itself. Nothing else may use it.
 */
export async function lookupIdentityAnyState(
	env: Env,
	providerUid: string,
	provider = AUTH_PROVIDER_FIREBASE,
): Promise<(Account & { deletedAt: string | null }) | null> {
	const row = await env.DB.prepare(
		`SELECT a.account_id, a.role, a.deleted_at
     FROM account_identities i
     JOIN accounts a ON a.account_id = i.account_id
     WHERE i.provider = ? AND i.provider_uid = ?`,
	)
		.bind(provider, providerUid)
		.first<{ account_id: string; role: Role; deleted_at: string | null }>();
	return row ? { accountId: row.account_id, role: row.role, deletedAt: row.deleted_at } : null;
}

/** Whether the account exists and isn't deleted or being deleted. */
export async function isAccountActive(env: Env, accountId: string): Promise<boolean> {
	const row = await env.DB.prepare(`SELECT 1 FROM accounts WHERE account_id = ? AND deleted_at IS NULL`)
		.bind(accountId)
		.first();
	return row !== null;
}

/**
 * A sign-in of a deleted account, refused at sign-up while the Firebase
 * user still exists or a token it issued may still be valid.
 */
async function identityIsDeleted(
	env: Env,
	providerUid: string,
	nowIso: string,
	provider = AUTH_PROVIDER_FIREBASE,
): Promise<boolean> {
	const row = await env.DB.prepare(
		`SELECT 1 FROM deleted_identities
     WHERE provider = ? AND provider_uid = ? AND (expires_at IS NULL OR expires_at > ?)`,
	)
		.bind(provider, providerUid, nowIso)
		.first();
	return row !== null;
}

function deletedError(): AccountError {
	return new AccountError('account_deleted', 'This account has been deleted.');
}

/**
 * The account with this ID, with its role row present and not deleted.
 * Null otherwise, e.g. a session cookie for an account that is gone.
 */
export async function lookupAccountById(env: Env, accountId: string): Promise<Account | null> {
	const row = await env.DB.prepare(
		`SELECT a.account_id, a.role
     FROM accounts a
     LEFT JOIN players p ON p.player_id = a.account_id
     LEFT JOIN caretakers c ON c.caretaker_id = a.account_id
     WHERE a.account_id = ? AND a.deleted_at IS NULL
       AND (p.player_id IS NOT NULL OR c.caretaker_id IS NOT NULL)`,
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
 * Resolves a signed-in identity to its account, or throws account_required
 * (none) or account_deleted (deleted or being deleted). Never creates. Mirrors the token's email onto the role row. display_name
 * is never guessed from the email; it stays null until the person sets one.
 */
export async function resolveAccount(env: Env, providerUid: string, email?: string): Promise<Account> {
	const found = await lookupIdentityAnyState(env, providerUid);
	if (found?.deletedAt) throw deletedError();
	if (!found) {
		// A token issued before its account was deleted, still inside its hour.
		if (await identityIsDeleted(env, providerUid, new Date().toISOString())) throw deletedError();
		throw new AccountError('account_required', 'This sign-in has no Ability Arcade account yet.');
	}
	const account: Account = { accountId: found.accountId, role: found.role };
	if (email) {
		const table = account.role === 'player' ? 'players' : 'caretakers';
		const idColumn = account.role === 'player' ? 'player_id' : 'caretaker_id';
		await env.DB.prepare(`UPDATE ${table} SET email = ? WHERE ${idColumn} = ?`)
			.bind(email, account.accountId)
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
 * existing account, or role_conflict if it has the other role. A sign-in
 * whose account is deleted or being deleted is account_deleted, checked
 * again inside the batch. Any other database failure is rethrown.
 */
export async function registerAccount(
	env: Env,
	input: RegisterInput,
	nowIso = new Date().toISOString(),
): Promise<{ account: Account; created: boolean }> {
	if (!input.emailVerified) {
		throw new AccountError('email_unverified', 'Verify your email address before choosing an account type.');
	}

	const existing = await lookupIdentityAnyState(env, input.providerUid);
	if (existing?.deletedAt) throw deletedError();
	if (existing) {
		const account: Account = { accountId: existing.accountId, role: existing.role };
		requireRole(account, input.role);
		return { account, created: false };
	}
	if (await identityIsDeleted(env, input.providerUid, nowIso)) throw deletedError();

	let accountId = crypto.randomUUID();
	while (accountId === input.providerUid) accountId = crypto.randomUUID();

	const email = input.email ?? null;
	const roleRow =
		input.role === 'player'
			? env.DB.prepare(
					`INSERT INTO players (player_id, created_at, last_seen_at, email) VALUES (?, ?, ?, ?)`,
				).bind(accountId, nowIso, nowIso, email)
			: env.DB.prepare(
					`INSERT INTO caretakers (caretaker_id, created_at, last_seen_at, email) VALUES (?, ?, ?, ?)`,
				).bind(accountId, nowIso, nowIso, email);

	try {
		await env.DB.batch([
			// Inserts nothing for a deleted sign-in, so the identity insert below
			// fails its foreign key and the whole batch rolls back.
			env.DB.prepare(
				`INSERT INTO accounts (account_id, role, created_at)
         SELECT ?, ?, ?
         WHERE NOT EXISTS (
           SELECT 1 FROM deleted_identities
           WHERE provider = ? AND provider_uid = ? AND (expires_at IS NULL OR expires_at > ?))`,
			).bind(accountId, input.role, nowIso, AUTH_PROVIDER_FIREBASE, input.providerUid, nowIso),
			env.DB.prepare(
				`INSERT INTO account_identities (provider, provider_uid, account_id, created_at) VALUES (?, ?, ?, ?)`,
			).bind(AUTH_PROVIDER_FIREBASE, input.providerUid, accountId, nowIso),
			roleRow,
			// The welcome email, stored with the account or not at all (delivery.ts).
			outboxForNewAccount(env, accountId, nowIso),
		]);
	} catch (err) {
		const winner = await lookupIdentityAnyState(env, input.providerUid);
		if (winner?.deletedAt || (!winner && (await identityIsDeleted(env, input.providerUid, nowIso)))) {
			throw deletedError();
		}
		if (!winner) throw err;
		const account: Account = { accountId: winner.accountId, role: winner.role };
		requireRole(account, input.role);
		return { account, created: false };
	}

	return { account: { accountId, role: input.role }, created: true };
}

export interface AccountProfile extends Account {
	email: string | null;
	displayName: string | null;
	avatar: Avatar;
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
	return {
		...account,
		email: row?.email ?? null,
		displayName: row?.display_name ?? null,
		avatar: await getAvatar(env, account.accountId),
	};
}
