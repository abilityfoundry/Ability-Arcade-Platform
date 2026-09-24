-- Maps Firebase Auth UID (provider identity) to internal Ability Arcade player_id.
-- Existing rows in players/sessions/gameplay_events may still use Firebase UID as
-- player_id until migrateLegacyPlayerIfNeeded / backfill rewrites them.

CREATE TABLE auth_identities (
  provider TEXT NOT NULL,
  provider_uid TEXT NOT NULL,
  player_id TEXT NOT NULL,
  created_at TEXT NOT NULL,
  PRIMARY KEY (provider, provider_uid),
  UNIQUE (player_id),
  FOREIGN KEY (player_id) REFERENCES players(player_id)
);

CREATE INDEX idx_auth_identities_player
  ON auth_identities (player_id);
