/*
  The accounts schema (migration 0006), tested on real SQLite with the real
  migration files: the constraints that make "one account, one role" hold
  inside the database, the guard that keeps the migration off a database
  with real data, and that recreating the tables kept every index,
  constraint and default.
*/
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { describe, expect, it } from 'vitest';
import { SqliteD1 } from './sqlite-d1';

const NOW = '2026-01-01T00:00:00.000Z';

function insertAccount(d1: SqliteD1, id: string | null, role: string) {
	d1.db.prepare(`INSERT INTO accounts (account_id, role, created_at) VALUES (?, ?, ?)`).run(id, role, NOW);
}
function insertPlayer(d1: SqliteD1, id: string | null) {
	d1.db
		.prepare(`INSERT INTO players (player_id, created_at, last_seen_at) VALUES (?, ?, ?)`)
		.run(id, NOW, NOW);
}
function insertCaretaker(d1: SqliteD1, id: string | null) {
	d1.db
		.prepare(`INSERT INTO caretakers (caretaker_id, created_at, last_seen_at) VALUES (?, ?, ?)`)
		.run(id, NOW, NOW);
}
function insertIdentity(d1: SqliteD1, uid: string, accountId: string) {
	d1.db
		.prepare(
			`INSERT INTO account_identities (provider, provider_uid, account_id, created_at) VALUES ('firebase', ?, ?, ?)`,
		)
		.run(uid, accountId, NOW);
}

describe('accounts schema', () => {
	it('links a Player row to a player account and a Caretaker row to a caretaker account', () => {
		const d1 = new SqliteD1();
		insertAccount(d1, 'a-player', 'player');
		insertPlayer(d1, 'a-player');
		insertAccount(d1, 'a-caretaker', 'caretaker');
		insertCaretaker(d1, 'a-caretaker');
		expect(d1.rows('players')).toHaveLength(1);
		expect(d1.rows('caretakers')).toHaveLength(1);
	});

	it('refuses a Player row for a caretaker account, and the reverse', () => {
		const d1 = new SqliteD1();
		insertAccount(d1, 'a-caretaker', 'caretaker');
		insertAccount(d1, 'a-player', 'player');
		expect(() => insertPlayer(d1, 'a-caretaker')).toThrow(/FOREIGN KEY/);
		expect(() => insertCaretaker(d1, 'a-player')).toThrow(/FOREIGN KEY/);
	});

	it('refuses a Player or Caretaker row with no account', () => {
		const d1 = new SqliteD1();
		expect(() => insertPlayer(d1, 'nobody')).toThrow(/FOREIGN KEY/);
		expect(() => insertCaretaker(d1, 'nobody')).toThrow(/FOREIGN KEY/);
	});

	it('refuses NULL IDs everywhere, so nothing can skip the foreign keys', () => {
		const d1 = new SqliteD1();
		expect(() => insertAccount(d1, null, 'player')).toThrow(/NOT NULL/);
		expect(() => insertPlayer(d1, null)).toThrow(/NOT NULL/);
		expect(() => insertCaretaker(d1, null)).toThrow(/NOT NULL/);
	});

	it('refuses a role other than player or caretaker, and a role row claiming the other role', () => {
		const d1 = new SqliteD1();
		expect(() => insertAccount(d1, 'x', 'admin')).toThrow(/CHECK/);
		insertAccount(d1, 'a-caretaker', 'caretaker');
		expect(() =>
			d1.db
				.prepare(
					`INSERT INTO players (player_id, role, created_at, last_seen_at) VALUES (?, 'caretaker', ?, ?)`,
				)
				.run('a-caretaker', NOW, NOW),
		).toThrow(/CHECK/);
	});

	it('lets one identity belong to only one account', () => {
		const d1 = new SqliteD1();
		insertAccount(d1, 'a1', 'player');
		insertAccount(d1, 'a2', 'caretaker');
		insertIdentity(d1, 'uid-1', 'a1');
		expect(() => insertIdentity(d1, 'uid-1', 'a2')).toThrow(/UNIQUE|PRIMARY KEY/);
	});

	it('lets one account have several identities', () => {
		const d1 = new SqliteD1();
		insertAccount(d1, 'a1', 'player');
		insertIdentity(d1, 'uid-1', 'a1');
		insertIdentity(d1, 'uid-2', 'a1');
		expect(d1.rows('account_identities')).toHaveLength(2);
	});

	it("refuses an identity for an account that doesn't exist", () => {
		const d1 = new SqliteD1();
		expect(() => insertIdentity(d1, 'uid-1', 'nobody')).toThrow(/FOREIGN KEY/);
	});

	it('refuses deleting an account that still has its role row', () => {
		const d1 = new SqliteD1();
		insertAccount(d1, 'a1', 'player');
		insertPlayer(d1, 'a1');
		expect(() => d1.db.prepare(`DELETE FROM accounts WHERE account_id = 'a1'`).run()).toThrow(/FOREIGN KEY/);
	});
});

describe('migration 0006 guard', () => {
	it('applies to an empty database', () => {
		const d1 = new SqliteD1('0005_display_name.sql');
		expect(() => d1.applyMigration('0006_accounts.sql')).not.toThrow();
	});

	it('applies with one Player and nothing else (the test account)', () => {
		const d1 = new SqliteD1('0005_display_name.sql');
		d1.db
			.prepare(`INSERT INTO players (player_id, created_at, last_seen_at) VALUES ('p', ?, ?)`)
			.run(NOW, NOW);
		expect(() => d1.applyMigration('0006_accounts.sql')).not.toThrow();
	});

	it.each([
		[
			'two Players',
			`INSERT INTO players (player_id, created_at, last_seen_at) VALUES ('p1', '${NOW}', '${NOW}'), ('p2', '${NOW}', '${NOW}')`,
		],
		[
			'a Caretaker',
			`INSERT INTO caretakers (caretaker_id, created_at, last_seen_at) VALUES ('c', '${NOW}', '${NOW}')`,
		],
		[
			'a session',
			`INSERT INTO players (player_id, created_at, last_seen_at) VALUES ('p', '${NOW}', '${NOW}');
       INSERT INTO sessions (session_id, player_id, game, platform, started_at, received_at, updated_at)
       VALUES ('s', 'p', 'monster_mash', 'vr', '${NOW}', '${NOW}', '${NOW}')`,
		],
	])('refuses, changing nothing, when the database has %s', (_label, seed) => {
		const d1 = new SqliteD1('0005_display_name.sql');
		d1.db.exec(seed);
		const before = d1.db.prepare(`SELECT name FROM sqlite_master ORDER BY name`).all();
		expect(() => d1.db.exec(`BEGIN; ${readMigration()} COMMIT;`)).toThrow(/CHECK/);
		d1.db.exec('ROLLBACK');
		expect(d1.db.prepare(`SELECT name FROM sqlite_master ORDER BY name`).all()).toEqual(before);
	});
});

describe('migration 0006 keeps the recreated tables whole', () => {
	const RECREATED = ['sessions', 'gameplay_events', 'caretaker_player_bindings', 'caretaker_player_requests'];

	function describeTable(d1: SqliteD1, table: string) {
		const columns = d1.db.prepare(`PRAGMA table_xinfo(${table})`).all();
		const foreignKeys = d1.db.prepare(`PRAGMA foreign_key_list(${table})`).all();
		const indexes = d1.db
			.prepare(
				`SELECT name, sql FROM sqlite_master WHERE type = 'index' AND tbl_name = ? AND sql IS NOT NULL ORDER BY name`,
			)
			.all(table);
		const createSql = (
			d1.db.prepare(`SELECT sql FROM sqlite_master WHERE type = 'table' AND name = ?`).get(table) as {
				sql: string;
			}
		).sql;
		const checks = createSql.match(/CHECK\s*\([^)]*\)/g) ?? [];
		return { columns, foreignKeys, indexes, checks };
	}

	it.each(RECREATED)('%s: same columns, defaults, foreign keys, CHECKs and indexes', (table) => {
		const before = new SqliteD1('0005_display_name.sql');
		const after = new SqliteD1();
		const normalize = (value: unknown) => JSON.parse(JSON.stringify(value).replace(/\s+/g, ' '));
		expect(normalize(describeTable(after, table))).toEqual(normalize(describeTable(before, table)));
	});

	it('keeps all 11 secondary indexes on the recreated tables', () => {
		const d1 = new SqliteD1();
		const count = d1.db
			.prepare(
				`SELECT count(*) AS n FROM sqlite_master WHERE type = 'index' AND sql IS NOT NULL
         AND tbl_name IN ('sessions', 'gameplay_events', 'caretaker_player_bindings', 'caretaker_player_requests')`,
			)
			.get() as { n: number };
		expect(count.n).toBe(11);
	});

	it('keeps the players and caretakers columns, adding only the role column', () => {
		const before = new SqliteD1('0005_display_name.sql');
		const after = new SqliteD1();
		for (const table of ['players', 'caretakers']) {
			const names = (d1: SqliteD1) =>
				(d1.db.prepare(`PRAGMA table_info(${table})`).all() as { name: string }[]).map((c) => c.name).sort();
			expect(names(after)).toEqual([...names(before), 'role'].sort());
		}
	});

	it('removes the old per-role identity tables', () => {
		const d1 = new SqliteD1();
		const tables = (
			d1.db.prepare(`SELECT name FROM sqlite_master WHERE type = 'table'`).all() as { name: string }[]
		).map((t) => t.name);
		expect(tables).not.toContain('auth_identities');
		expect(tables).not.toContain('caretaker_auth_identities');
		expect(tables).not.toContain('migration_0006_guard');
	});
});

function readMigration(): string {
	return readFileSync(join(import.meta.dirname, '..', 'migrations', '0006_accounts.sql'), 'utf8');
}

describe('0010: clears names guessed from the email', () => {
	it('clears a name equal to the email before "@", and keeps any other name', () => {
		const d1 = new SqliteD1('0009_delivery.sql');
		const people: [string, string, string | null, string | null][] = [
			['players', 'p1', 'sam.lee@example.com', 'sam.lee'],
			['players', 'p2', 'pat@example.com', 'Pat'],
			['players', 'p3', null, 'Jo'],
			['caretakers', 'c1', 'alex@example.com', 'alex'],
			['caretakers', 'c2', 'kim@example.com', 'Kim Park'],
		];
		for (const [table, id, email, name] of people) {
			const role = table === 'players' ? 'player' : 'caretaker';
			const idColumn = table === 'players' ? 'player_id' : 'caretaker_id';
			insertAccount(d1, id, role);
			d1.db
				.prepare(
					`INSERT INTO ${table} (${idColumn}, role, created_at, last_seen_at, email, display_name) VALUES (?, ?, ?, ?, ?, ?)`,
				)
				.run(id, role, NOW, NOW, email, name);
		}
		d1.db.exec(
			readFileSync(join(import.meta.dirname, '..', 'migrations', '0010_clear_email_names.sql'), 'utf8'),
		);
		const names = (table: string, idColumn: string) =>
			Object.fromEntries(
				(
					d1.db.prepare(`SELECT ${idColumn} AS id, display_name FROM ${table}`).all() as {
						id: string;
						display_name: string | null;
					}[]
				).map((r) => [r.id, r.display_name]),
			);
		expect(names('players', 'player_id')).toEqual({ p1: null, p2: 'Pat', p3: 'Jo' });
		expect(names('caretakers', 'caretaker_id')).toEqual({ c1: null, c2: 'Kim Park' });
	});
});

describe('0011: avatars', () => {
	const ID_A = '11111111-1111-4111-8111-111111111111';
	const ID_B = '22222222-2222-4222-8222-222222222222';
	const set = (d1: SqliteD1, id: string, preset: number | null, photo: string | null) =>
		d1.db
			.prepare(`UPDATE accounts SET avatar_preset = ?, avatar_photo_id = ? WHERE account_id = ?`)
			.run(preset, photo, id);

	it('existing accounts start with no avatar', () => {
		const d1 = new SqliteD1('0010_clear_email_names.sql');
		insertAccount(d1, 'p1', 'player');
		d1.applyMigration('0011_avatars.sql');
		expect(d1.db.prepare(`SELECT avatar_preset, avatar_photo_id FROM accounts`).get()).toEqual({
			avatar_preset: null,
			avatar_photo_id: null,
		});
	});

	it('allows presets 1-5 or a photo ID, never both, and each photo belongs to one account', () => {
		const d1 = new SqliteD1();
		insertAccount(d1, 'p1', 'player');
		insertAccount(d1, 'p2', 'player');
		set(d1, 'p1', 1, null);
		set(d1, 'p1', 5, null);
		set(d1, 'p1', null, ID_A);
		set(d1, 'p1', null, null);
		expect(() => set(d1, 'p1', 0, null)).toThrow(/CHECK/);
		expect(() => set(d1, 'p1', 6, null)).toThrow(/CHECK/);
		expect(() => set(d1, 'p1', 2, ID_A)).toThrow(/CHECK/);
		expect(() => set(d1, 'p1', null, 'short')).toThrow(/CHECK/);
		set(d1, 'p1', null, ID_A);
		expect(() => set(d1, 'p2', null, ID_A)).toThrow(/UNIQUE/);
		set(d1, 'p2', null, ID_B);
	});
});

describe('0012: account deletion', () => {
	it('fills in whose each existing job is, and keeps a deletion row consistent', () => {
		const d1 = new SqliteD1('0011_avatars.sql');
		insertAccount(d1, 'p1', 'player');
		d1.db.prepare(`INSERT INTO players (player_id, created_at, last_seen_at) VALUES ('p1', ?, ?)`).run(NOW, NOW);
		d1.db
			.prepare(
				`INSERT INTO tasks (task_id, player_id, created_by_account_id, created_by_role, source, category, text, created_at, updated_at)
         VALUES ('11111111-1111-4111-8111-111111111111', 'p1', 'p1', 'player', 'headset', 'other', 'Help', ?, ?)`,
			)
			.run(NOW, NOW);
		const job = (id: string, kind: string, subject: string) =>
			d1.db
				.prepare(
					`INSERT INTO outbox (job_id, kind, subject_id, next_attempt_at, expires_at, created_at) VALUES (?, ?, ?, ?, ?, ?)`,
				)
				.run(id, kind, subject, NOW, NOW, NOW);
		job('j1', 'welcome_email', 'p1');
		job('j2', 'task_created', '11111111-1111-4111-8111-111111111111');
		job('j3', 'task_created', '22222222-2222-4222-8222-222222222222');
		d1.applyMigration('0012_account_deletion.sql');

		const owners = Object.fromEntries(
			(d1.db.prepare(`SELECT job_id, account_id FROM outbox`).all() as { job_id: string; account_id: string | null }[]).map(
				(r) => [r.job_id, r.account_id],
			),
		);
		expect(owners).toEqual({ j1: 'p1', j2: 'p1', j3: null });

		const deletion = (fields: string) =>
			d1.db.exec(
				`INSERT INTO account_deletions (account_id, role, requested_at, next_attempt_at${fields ? ', ' + fields.split('=')[0] : ''})
         VALUES ('p1', 'player', '${NOW}', '${NOW}'${fields ? ", '" + fields.split('=')[1] + "'" : ''})`,
			);
		expect(() => deletion('completed_at=2026-01-02')).toThrow(/CHECK/);
		expect(() => deletion('claim_token=x')).toThrow(/CHECK/);
		deletion('');
		expect(() =>
			d1.db
				.prepare(`INSERT INTO deleted_identities (provider, provider_uid, account_id, expires_at) VALUES ('firebase', 'u', 'p1', ?)`)
				.run(NOW),
		).toThrow(/CHECK/);
	});
});
