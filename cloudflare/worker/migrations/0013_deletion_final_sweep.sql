-- A deletion finishes in its first pass (Firebase user, stored files,
-- database rows) and is reported as deleted then. One more sweep of the
-- account's stored files runs about a minute later, in the background,
-- to catch an upload that was still in progress and failed to remove
-- itself; it never holds up the person's confirmation.
--
-- final_sweep_done_at  when that background sweep ran. A completed row is
--                      kept until it has.

ALTER TABLE account_deletions ADD COLUMN final_sweep_done_at TEXT;
