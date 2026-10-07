-- Headsets: sign-in by device code, and the headset's own credential.
--
-- device_authorizations  a headset's request to be linked (RFC 8628 device
--                        authorization grant). The headset holds the device
--                        code (stored here only as a SHA-256 hash); a person
--                        enters the short user code on the website to
--                        approve or deny it. Consumed at most once: the
--                        UNIQUE device_id records the one headset it made.
-- devices                a linked headset. It is never an account and never
--                        a sign-in identity: it acts for its owner account.
--                        A Player's headset acts only as that Player; a
--                        Caretaker's headset acts as any Player the Caretaker
--                        is linked to at the moment of each request. The
--                        credential is stored only as a SHA-256 hash.
--                        pending_credential_hash holds a rotated credential
--                        until the headset first uses it, so a lost rotation
--                        response never locks the headset out.
-- code_entry_attempts    wrong codes entered per account, for the exact
--                        limit on guessing codes (a wrong code matches no
--                        request, so the count is kept per person).
--
-- Every ID column is NOT NULL: SQLite allows NULL in a TEXT primary key, and a
-- NULL would skip the foreign keys.

CREATE TABLE device_authorizations (
  authorization_id TEXT NOT NULL PRIMARY KEY,
  device_code_hash TEXT NOT NULL UNIQUE,
  user_code TEXT NOT NULL CHECK (length(user_code) = 8),
  device_name TEXT NOT NULL CHECK (length(device_name) BETWEEN 1 AND 60),
  status TEXT NOT NULL DEFAULT 'pending'
    CHECK (status IN ('pending', 'approved', 'denied', 'consumed')),
  approved_account_id TEXT,
  approved_at TEXT,
  device_id TEXT UNIQUE,
  created_at TEXT NOT NULL,
  expires_at TEXT NOT NULL,
  interval_sec INTEGER NOT NULL DEFAULT 5 CHECK (interval_sec BETWEEN 5 AND 120),
  last_polled_at TEXT,
  FOREIGN KEY (approved_account_id) REFERENCES accounts(account_id),
  CHECK ((status IN ('approved', 'consumed')) = (approved_account_id IS NOT NULL)),
  CHECK ((status = 'consumed') = (device_id IS NOT NULL))
);

-- A user code identifies at most one request that can still be approved or
-- consumed. Rows past expires_at are treated as expired and cleared a day
-- later, so they never hold a code for long.
CREATE UNIQUE INDEX idx_device_authorizations_live_code
  ON device_authorizations (user_code)
  WHERE status IN ('pending', 'approved');

CREATE INDEX idx_device_authorizations_expires
  ON device_authorizations (expires_at);

CREATE TABLE devices (
  device_id TEXT NOT NULL PRIMARY KEY,
  owner_account_id TEXT NOT NULL,
  name TEXT NOT NULL CHECK (length(name) BETWEEN 1 AND 60),
  credential_hash TEXT NOT NULL UNIQUE,
  credential_issued_at TEXT NOT NULL,
  pending_credential_hash TEXT UNIQUE,
  pending_rotation_id TEXT,
  created_at TEXT NOT NULL,
  last_seen_at TEXT NOT NULL,
  revoked_at TEXT,
  FOREIGN KEY (owner_account_id) REFERENCES accounts(account_id),
  CHECK ((pending_credential_hash IS NULL) = (pending_rotation_id IS NULL))
);

-- An owner's Headsets list.
CREATE INDEX idx_devices_owner
  ON devices (owner_account_id, revoked_at);

CREATE TABLE code_entry_attempts (
  account_id TEXT NOT NULL PRIMARY KEY,
  window_started_at TEXT NOT NULL,
  wrong INTEGER NOT NULL DEFAULT 0 CHECK (wrong >= 0),
  FOREIGN KEY (account_id) REFERENCES accounts(account_id)
);
