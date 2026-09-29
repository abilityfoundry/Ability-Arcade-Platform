/*
  A D1Database backed by real SQLite (node:sqlite), the engine D1 runs on.
  It applies the repository's own migration files in order, with foreign
  keys enforced as D1 enforces them, so tests exercise the real schema, real
  constraints and real SQL rather than an imitation of them.

  Covers the parts of the D1 API the Worker uses: prepare/bind with
  first/all/run, and batch, which runs every statement in one transaction
  and rolls all of them back if any fails, as D1 does.
*/
import { readdirSync, readFileSync } from "node:fs";
import { join } from "node:path";
import { DatabaseSync, type SQLInputValue } from "node:sqlite";

const MIGRATIONS_DIR = join(import.meta.dirname, "..", "migrations");

/** Migration file names in the order wrangler applies them. */
export function migrationFiles(): string[] {
  return readdirSync(MIGRATIONS_DIR)
    .filter((name) => name.endsWith(".sql"))
    .sort();
}

type Row = Record<string, unknown>;

function meta(changes = 0, lastRowId = 0) {
  return {
    changes,
    last_row_id: lastRowId,
    changed_db: changes > 0,
    duration: 0,
    size_after: 0,
    rows_read: 0,
    rows_written: changes,
  };
}

class SqliteStatement {
  constructor(
    private readonly db: DatabaseSync,
    private readonly sql: string,
    private readonly params: SQLInputValue[] = []
  ) {}

  bind(...values: unknown[]): SqliteStatement {
    for (const value of values) {
      if (value === undefined) {
        // D1 rejects undefined bindings too; catching it here keeps tests honest.
        throw new Error(`D1_TYPE_ERROR: undefined bound in: ${this.sql}`);
      }
    }
    return new SqliteStatement(this.db, this.sql, values as SQLInputValue[]);
  }

  async first<T = Row>(column?: string): Promise<T | null> {
    const row = this.db.prepare(this.sql).get(...this.params) as Row | undefined;
    if (!row) return null;
    return (column ? row[column] : row) as T;
  }

  async all<T = Row>() {
    const results = this.db.prepare(this.sql).all(...this.params) as T[];
    return { results, success: true as const, meta: meta() };
  }

  async run() {
    return this.execute();
  }

  /** Synchronous run, used inside batch transactions. */
  execute() {
    const stmt = this.db.prepare(this.sql);
    if (/^\s*(SELECT|WITH)\b/i.test(this.sql) || /\bRETURNING\b/i.test(this.sql)) {
      const results = stmt.all(...this.params) as Row[];
      return { results, success: true as const, meta: meta() };
    }
    const info = stmt.run(...this.params);
    return {
      results: [] as Row[],
      success: true as const,
      meta: meta(Number(info.changes), Number(info.lastInsertRowid)),
    };
  }
}

export class SqliteD1 {
  readonly db: DatabaseSync;

  /**
   * @param throughMigration apply migrations up to and including this file
   *   name (for testing a migration against the schema before it); all of
   *   them when omitted.
   */
  constructor(throughMigration?: string) {
    this.db = new DatabaseSync(":memory:");
    this.db.exec("PRAGMA foreign_keys = ON;");
    for (const name of migrationFiles()) {
      this.applyMigration(name);
      if (name === throughMigration) break;
    }
  }

  applyMigration(name: string): void {
    this.db.exec(readFileSync(join(MIGRATIONS_DIR, name), "utf8"));
  }

  prepare(sql: string): SqliteStatement {
    return new SqliteStatement(this.db, sql);
  }

  async batch(statements: SqliteStatement[]) {
    this.db.exec("BEGIN");
    try {
      const results = statements.map((stmt) => stmt.execute());
      this.db.exec("COMMIT");
      return results;
    } catch (err) {
      this.db.exec("ROLLBACK");
      throw err;
    }
  }

  async exec(sql: string) {
    this.db.exec(sql);
    return { count: 0, duration: 0 };
  }

  /** Test convenience: every row of a table. */
  rows<T = Row>(table: string): T[] {
    return this.db.prepare(`SELECT * FROM ${table}`).all() as T[];
  }
}
