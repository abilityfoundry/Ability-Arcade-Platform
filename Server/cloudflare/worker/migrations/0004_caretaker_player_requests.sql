-- Caretaker -> Player connection requests. This is the request/approval
-- lifecycle only; the approved end-state is still caretaker_player_bindings
-- (0003), unchanged. Equivalent to the old Caretaker App's subscribeSessions,
-- but keyed by internal caretaker_id/player_id (never Firebase UID or email)
-- and changed only by an authorized Worker call from the relevant session
-- cookie — never an unauthenticated emailed link.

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

-- Player's own pending-requests inbox.
CREATE INDEX idx_caretaker_player_requests_player_status
  ON caretaker_player_requests (player_id, status, created_at DESC);

-- Caretaker's own sent-requests list.
CREATE INDEX idx_caretaker_player_requests_caretaker_status
  ON caretaker_player_requests (caretaker_id, status, created_at DESC);

-- At most one PENDING request per (caretaker, player) pair — mirrors the old
-- app's "subscription already exists" dedupe, enforced at the DB level
-- instead of only client-side. A new request is allowed again once a prior
-- one is approved/rejected/cancelled (they fall outside this partial index).
CREATE UNIQUE INDEX idx_caretaker_player_requests_pending_pair
  ON caretaker_player_requests (caretaker_id, player_id)
  WHERE status = 'pending';
