-- Unified accounts: one internal account per person, exactly one role.
--
-- accounts          one row per account: a random internal ID and its role,
--                   'player' or 'caretaker', set at sign-up and never changed.
-- account_identities maps a sign-in identity (provider + provider UID, e.g. a
--                   Firebase UID) to an account. The primary key makes each
--                   identity belong to one account, so one role. An account may
--                   have several identities, so a later change of sign-in
--                   system adds identities and rewrites no data.
-- players,          the role-specific rows, keyed by the account ID. Each pins
-- caretakers        its role with a CHECK and a composite foreign key to
--                   accounts (account_id, role), so a Player row can only
--                   belong to a 'player' account and a Caretaker row only to
--                   a 'caretaker' account.
--
-- Every ID column is NOT NULL: SQLite allows NULL in a TEXT primary key, and a
-- NULL would skip the foreign keys.
--
-- This replaces auth_identities and caretaker_auth_identities and recreates
-- every table that references players or caretakers. It is only safe on a
-- database with no real data, which the guard below enforces: it allows at
-- most one Player and nothing else, and aborts before any change otherwise.

-- Guard: aborts the whole migration unless the database is effectively empty.
CREATE TABLE migration_0006_guard (
  players INTEGER NOT NULL CHECK (players <= 1),
  others INTEGER NOT NULL CHECK (others = 0)
);
INSERT INTO migration_0006_guard (players, others)
SELECT
  (SELECT count(*) FROM players),
  (SELECT count(*) FROM caretakers)
    + (SELECT count(*) FROM sessions)
    + (SELECT count(*) FROM gameplay_events)
    + (SELECT count(*) FROM caretaker_player_bindings)
    + (SELECT count(*) FROM caretaker_player_requests);
DROP TABLE migration_0006_guard;

-- Children first.
DROP TABLE caretaker_player_requests;
DROP TABLE caretaker_player_bindings;
DROP TABLE gameplay_events;
DROP TABLE sessions;
DROP TABLE auth_identities;
DROP TABLE caretaker_auth_identities;
DROP TABLE players;
DROP TABLE caretakers;

-- Parents first.
CREATE TABLE accounts (
  account_id TEXT NOT NULL PRIMARY KEY,
  role TEXT NOT NULL CHECK (role IN ('player', 'caretaker')),
  created_at TEXT NOT NULL,
  UNIQUE (account_id, role)
);

CREATE TABLE account_identities (
  provider TEXT NOT NULL,
  provider_uid TEXT NOT NULL,
  account_id TEXT NOT NULL,
  created_at TEXT NOT NULL,
  PRIMARY KEY (provider, provider_uid),
  FOREIGN KEY (account_id) REFERENCES accounts(account_id)
);

CREATE INDEX idx_account_identities_account
  ON account_identities (account_id);

-- email mirrors the verified email claim of the account's sign-in token.
-- display_name starts as the email's local part and is never overwritten by
-- a later sign-in.
CREATE TABLE players (
  player_id TEXT NOT NULL PRIMARY KEY,
  role TEXT NOT NULL DEFAULT 'player' CHECK (role = 'player'),
  created_at TEXT NOT NULL,
  last_seen_at TEXT NOT NULL,
  last_platform TEXT,
  last_game TEXT,
  email TEXT,
  display_name TEXT,
  FOREIGN KEY (player_id, role) REFERENCES accounts(account_id, role)
);

CREATE TABLE caretakers (
  caretaker_id TEXT NOT NULL PRIMARY KEY,
  role TEXT NOT NULL DEFAULT 'caretaker' CHECK (role = 'caretaker'),
  created_at TEXT NOT NULL,
  last_seen_at TEXT NOT NULL,
  email TEXT,
  display_name TEXT,
  FOREIGN KEY (caretaker_id, role) REFERENCES accounts(account_id, role)
);

-- payload_json is the raw GameplayEvent source of truth. duration_sec,
-- attempts, score and distance are Worker-populated query helpers.
CREATE TABLE sessions (
  session_id TEXT PRIMARY KEY,
  player_id TEXT NOT NULL,
  game TEXT NOT NULL,
  platform TEXT NOT NULL,
  started_at TEXT NOT NULL,
  ended_at TEXT,
  duration_sec REAL,
  start_level INTEGER,
  end_level INTEGER,
  result TEXT,
  app_version TEXT,
  schema_version INTEGER NOT NULL DEFAULT 1,
  received_at TEXT NOT NULL,
  updated_at TEXT NOT NULL,
  FOREIGN KEY (player_id) REFERENCES players(player_id)
);

CREATE INDEX idx_sessions_player_started
  ON sessions (player_id, started_at DESC);

CREATE INDEX idx_sessions_player_game_started
  ON sessions (player_id, game, started_at DESC);

CREATE INDEX idx_sessions_player_platform_started
  ON sessions (player_id, platform, started_at DESC);

CREATE TABLE gameplay_events (
  event_id TEXT PRIMARY KEY,
  player_id TEXT NOT NULL,
  session_id TEXT NOT NULL,
  timestamp TEXT NOT NULL,
  game TEXT NOT NULL,
  platform TEXT NOT NULL,
  event_type TEXT NOT NULL,
  level INTEGER,
  schema_version INTEGER NOT NULL DEFAULT 1,
  payload_json TEXT NOT NULL DEFAULT '{}',
  duration_sec REAL,
  attempts INTEGER,
  score INTEGER,
  distance INTEGER,
  received_at TEXT NOT NULL,
  FOREIGN KEY (player_id) REFERENCES players(player_id)
);

CREATE INDEX idx_events_player_ts
  ON gameplay_events (player_id, timestamp);

CREATE INDEX idx_events_session_ts
  ON gameplay_events (session_id, timestamp, event_id);

CREATE INDEX idx_events_player_type_ts
  ON gameplay_events (player_id, event_type, timestamp);

CREATE INDEX idx_events_player_game_type_level
  ON gameplay_events (player_id, game, event_type, level);

-- A Caretaker's access to a Player: exists only after the Player approved a
-- request, and ends when either side removes it.
CREATE TABLE caretaker_player_bindings (
  caretaker_id TEXT NOT NULL,
  player_id TEXT NOT NULL,
  created_at TEXT NOT NULL,
  PRIMARY KEY (caretaker_id, player_id),
  FOREIGN KEY (caretaker_id) REFERENCES caretakers(caretaker_id),
  FOREIGN KEY (player_id) REFERENCES players(player_id)
);

CREATE INDEX idx_caretaker_player_bindings_player
  ON caretaker_player_bindings (player_id);

-- A Caretaker's request to link with a Player, and its outcome. Approval
-- creates the binding above.
CREATE TABLE caretaker_player_requests (
  request_id TEXT PRIMARY KEY,
  caretaker_id TEXT NOT NULL,
  player_id TEXT NOT NULL,
  status TEXT NOT NULL DEFAULT 'pending'
    CHECK (status IN ('pending', 'approved', 'rejected', 'cancelled')),
  created_at TEXT NOT NULL,
  responded_at TEXT,
  FOREIGN KEY (caretaker_id) REFERENCES caretakers(caretaker_id),
  FOREIGN KEY (player_id) REFERENCES players(player_id)
);

-- A Player's pending-requests inbox.
CREATE INDEX idx_caretaker_player_requests_player_status
  ON caretaker_player_requests (player_id, status, created_at DESC);

-- A Caretaker's sent-requests list.
CREATE INDEX idx_caretaker_player_requests_caretaker_status
  ON caretaker_player_requests (caretaker_id, status, created_at DESC);

-- At most one pending request per (Caretaker, Player) pair. A new request is
-- allowed once the previous one is approved, rejected or cancelled.
CREATE UNIQUE INDEX idx_caretaker_player_requests_pending_pair
  ON caretaker_player_requests (caretaker_id, player_id)
  WHERE status = 'pending';
