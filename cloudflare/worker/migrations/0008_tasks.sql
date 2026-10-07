-- Tasks: requests from a Player to the people who support them (raised on
-- the headset: "Food and Drink: I'm thirsty"), and tasks a Caretaker sets for
-- a Player. See cloudflare/worker/src/tasks.ts for who may do what.
--
-- tasks             task_id is chosen by the client (a UUID), so a retried
--                   create never makes a second task. revision goes up on
--                   every change; done, reopen and delete must name the
--                   revision they saw, so a delayed retry can't undo a newer
--                   change. A Player's tasks go with the Player; a deleted
--                   creator or completer only loses the attribution.
--                   Done tasks expire 30 days after they were done; open
--                   tasks never expire.
-- deleted_task_ids  a deleted task's ID, kept 30 days, so a late retry of its
--                   create can't bring it back.

CREATE TABLE tasks (
  task_id TEXT NOT NULL PRIMARY KEY CHECK (length(task_id) = 36),
  player_id TEXT NOT NULL,
  created_by_account_id TEXT,
  created_by_role TEXT NOT NULL CHECK (created_by_role IN ('player', 'caretaker')),
  source TEXT NOT NULL CHECK (source IN ('headset', 'app', 'website')),
  category TEXT NOT NULL CHECK (category IN ('food_and_drink', 'personal_care', 'other')),
  text TEXT NOT NULL CHECK (length(text) BETWEEN 1 AND 200),
  details TEXT CHECK (details IS NULL OR length(details) BETWEEN 1 AND 500),
  status TEXT NOT NULL DEFAULT 'open' CHECK (status IN ('open', 'done')),
  done_at TEXT,
  done_by_account_id TEXT,
  revision INTEGER NOT NULL DEFAULT 1 CHECK (revision >= 1),
  created_at TEXT NOT NULL,
  updated_at TEXT NOT NULL,
  FOREIGN KEY (player_id) REFERENCES players(player_id) ON DELETE CASCADE,
  FOREIGN KEY (created_by_account_id) REFERENCES accounts(account_id) ON DELETE SET NULL,
  FOREIGN KEY (done_by_account_id) REFERENCES accounts(account_id) ON DELETE SET NULL,
  CHECK ((status = 'done') = (done_at IS NOT NULL)),
  CHECK (status = 'done' OR done_by_account_id IS NULL)
);

-- The list order: one Player's open or done tasks, newest first.
CREATE INDEX idx_tasks_player_status
  ON tasks (player_id, status, created_at DESC, task_id DESC);

-- Expiring done tasks.
CREATE INDEX idx_tasks_done_at
  ON tasks (done_at) WHERE status = 'done';

CREATE TABLE deleted_task_ids (
  task_id TEXT NOT NULL PRIMARY KEY,
  player_id TEXT NOT NULL,
  deleted_at TEXT NOT NULL
);

CREATE INDEX idx_deleted_task_ids_deleted_at
  ON deleted_task_ids (deleted_at);
