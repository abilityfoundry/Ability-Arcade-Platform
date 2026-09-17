-- Phase 2 D1 schema. payload_json is the raw GameplayEvent source of truth.
-- duration_sec / attempts / score / distance are Worker-populated query helpers.

CREATE TABLE players (
  player_id TEXT PRIMARY KEY,
  created_at TEXT NOT NULL,
  last_seen_at TEXT NOT NULL,
  last_platform TEXT,
  last_game TEXT
);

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
