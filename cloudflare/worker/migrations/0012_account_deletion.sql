-- Account deletion: access ends at once, then everything the account owns
-- is removed in steps that are retried until they finish (src/deletion.ts).
--
-- accounts.deleted_at     set when deletion is asked for. From then on
--                         every sign-in, cookie and headset credential of
--                         the account is refused.
-- account_deletions       one row per deletion: which steps are done
--                         (Firebase sign-in, stored files, database rows),
--                         retry state, and the claim a cleanup worker holds.
--                         No personal data. Kept 30 days after it
--                         completes, so a receipt still answers and a
--                         restored backup can have its deletions reapplied;
--                         account_id is then no longer in any other table.
-- account_deletion_receipts  hashes of the receipts handed to the client,
--                         so it can show progress after signing out. Every
--                         request to delete gets its own.
-- deleted_identities      the sign-ins of a deleted account. Sign-up
--                         refuses them while expires_at is NULL (the
--                         Firebase user isn't deleted yet) or in the future
--                         (a Firebase ID token issued before the deletion
--                         may still be valid), so an old token can't
--                         recreate the account. Pruned once expired.
-- outbox.account_id       the account a job is about (the Player for a task
--                         push, the new account for a welcome email), so a
--                         deletion can remove its jobs in every status.

ALTER TABLE accounts ADD COLUMN deleted_at TEXT;

CREATE TABLE account_deletions (
  account_id TEXT NOT NULL PRIMARY KEY,
  role TEXT NOT NULL CHECK (role IN ('player', 'caretaker')),
  requested_at TEXT NOT NULL,
  firebase_done_at TEXT,
  storage_done_at TEXT,
  data_done_at TEXT,
  completed_at TEXT,
  attempts INTEGER NOT NULL DEFAULT 0 CHECK (attempts >= 0),
  next_attempt_at TEXT NOT NULL,
  claim_token TEXT,
  claim_expires_at TEXT,
  last_error TEXT,
  last_alert_at TEXT,
  CHECK ((claim_token IS NULL) = (claim_expires_at IS NULL)),
  CHECK (completed_at IS NULL
    OR (firebase_done_at IS NOT NULL AND storage_done_at IS NOT NULL AND data_done_at IS NOT NULL))
);

-- The cron's "what's due" query, and pruning completed rows.
CREATE INDEX idx_account_deletions_due
  ON account_deletions (next_attempt_at) WHERE completed_at IS NULL;

CREATE INDEX idx_account_deletions_completed
  ON account_deletions (completed_at) WHERE completed_at IS NOT NULL;

CREATE TABLE account_deletion_receipts (
  receipt_hash TEXT NOT NULL PRIMARY KEY CHECK (length(receipt_hash) = 64),
  account_id TEXT NOT NULL,
  created_at TEXT NOT NULL,
  FOREIGN KEY (account_id) REFERENCES account_deletions(account_id) ON DELETE CASCADE
);

CREATE INDEX idx_account_deletion_receipts_account
  ON account_deletion_receipts (account_id);

CREATE TABLE deleted_identities (
  provider TEXT NOT NULL,
  provider_uid TEXT NOT NULL,
  account_id TEXT NOT NULL,
  provider_deleted_at TEXT,
  expires_at TEXT,
  PRIMARY KEY (provider, provider_uid),
  CHECK ((provider_deleted_at IS NULL) = (expires_at IS NULL))
);

CREATE INDEX idx_deleted_identities_account
  ON deleted_identities (account_id);

ALTER TABLE outbox ADD COLUMN account_id TEXT;

UPDATE outbox SET account_id = subject_id WHERE kind = 'welcome_email';
UPDATE outbox
SET account_id = (SELECT player_id FROM tasks WHERE tasks.task_id = outbox.subject_id)
WHERE kind = 'task_created';

CREATE INDEX idx_outbox_account
  ON outbox (account_id) WHERE account_id IS NOT NULL;
