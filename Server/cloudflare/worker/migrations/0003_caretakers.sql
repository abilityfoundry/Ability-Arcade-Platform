-- Caretaker identity, mirroring auth_identities' Firebase UID -> internal id
-- pattern (0002) but for Caretaker accounts. caretaker_id must never equal a
-- Firebase UID or a player_id — Firebase UID is authentication identity only.
--
-- Kept as a separate identity table (not a firebase_uid column on caretakers)
-- so caretakers follow the same provider-agnostic shape players already do.

CREATE TABLE caretakers (
  caretaker_id TEXT PRIMARY KEY,
  created_at TEXT NOT NULL,
  last_seen_at TEXT NOT NULL
);

CREATE TABLE caretaker_auth_identities (
  provider TEXT NOT NULL,
  provider_uid TEXT NOT NULL,
  caretaker_id TEXT NOT NULL,
  created_at TEXT NOT NULL,
  PRIMARY KEY (provider, provider_uid),
  UNIQUE (caretaker_id),
  FOREIGN KEY (caretaker_id) REFERENCES caretakers(caretaker_id)
);

CREATE INDEX idx_caretaker_auth_identities_caretaker
  ON caretaker_auth_identities (caretaker_id);

-- Caretaker <-> Player linkage. No approval/status workflow yet — the
-- Caretaker App reference (Xogo-VR-Companion) uses an email-approval step to
-- create these; that flow is business logic for a future binding endpoint,
-- not part of this table's shape.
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
