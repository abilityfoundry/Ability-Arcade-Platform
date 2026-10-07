-- Delivery: push notifications to the companion app, and email.
--
-- push_registrations  one row per app install (installation_id, chosen by the
--                     app), carrying its current FCM token and the account
--                     signed in on it. token_version goes up whenever the
--                     token or the account changes, so a delivery chosen for
--                     an older registration is never sent to its replacement.
--                     client_sequence only increases, so a delayed request
--                     from a previous sign-in can't undo a newer one.
-- outbox              work to deliver, written in the same batch as what
--                     caused it (a Player's new task, a new account), one job
--                     per event. A job is claimed with a random claim_token
--                     before it's worked on; only that token may finish or
--                     reschedule it, and an expired claim can be taken again.
--                     expires_at is absolute: nothing is delivered after it.
-- outbox_deliveries   one row per recipient phone of a push job, so a phone
--                     that got it isn't sent it again when another failed.
--
-- Delivery is at least once, not exactly once: a provider can accept a
-- message and the Worker stop before recording it, and the retry sends it
-- again. last_error holds a code, never message content.

CREATE TABLE push_registrations (
  installation_id TEXT NOT NULL PRIMARY KEY CHECK (length(installation_id) = 36),
  account_id TEXT NOT NULL,
  fcm_token TEXT NOT NULL UNIQUE CHECK (length(fcm_token) BETWEEN 1 AND 4096),
  platform TEXT NOT NULL CHECK (platform IN ('ios', 'android')),
  token_version INTEGER NOT NULL DEFAULT 1 CHECK (token_version >= 1),
  client_sequence INTEGER NOT NULL CHECK (client_sequence >= 0),
  created_at TEXT NOT NULL,
  last_seen_at TEXT NOT NULL,
  FOREIGN KEY (account_id) REFERENCES accounts(account_id) ON DELETE CASCADE
);

CREATE INDEX idx_push_registrations_account
  ON push_registrations (account_id);

CREATE INDEX idx_push_registrations_last_seen
  ON push_registrations (last_seen_at);

CREATE TABLE outbox (
  job_id TEXT NOT NULL PRIMARY KEY,
  kind TEXT NOT NULL CHECK (kind IN ('task_created', 'welcome_email')),
  subject_id TEXT NOT NULL,
  status TEXT NOT NULL DEFAULT 'pending'
    CHECK (status IN ('pending', 'done', 'failed', 'dropped')),
  attempts INTEGER NOT NULL DEFAULT 0 CHECK (attempts >= 0),
  next_attempt_at TEXT NOT NULL,
  expires_at TEXT NOT NULL,
  claim_token TEXT,
  claim_expires_at TEXT,
  last_error TEXT,
  -- Set when a push job's recipients were chosen (at its first delivery).
  recipients_chosen_at TEXT,
  created_at TEXT NOT NULL,
  finished_at TEXT,
  UNIQUE (kind, subject_id),
  CHECK ((claim_token IS NULL) = (claim_expires_at IS NULL))
);

-- The cron's "what's due" query, and pruning finished jobs.
CREATE INDEX idx_outbox_due
  ON outbox (status, next_attempt_at);

CREATE INDEX idx_outbox_finished
  ON outbox (finished_at) WHERE status <> 'pending';

CREATE TABLE outbox_deliveries (
  job_id TEXT NOT NULL,
  installation_id TEXT NOT NULL,
  recipient_account_id TEXT NOT NULL,
  token_version INTEGER NOT NULL,
  status TEXT NOT NULL DEFAULT 'pending'
    CHECK (status IN ('pending', 'sent', 'failed', 'dropped')),
  attempts INTEGER NOT NULL DEFAULT 0 CHECK (attempts >= 0),
  last_error TEXT,
  PRIMARY KEY (job_id, installation_id),
  FOREIGN KEY (job_id) REFERENCES outbox(job_id) ON DELETE CASCADE
);
