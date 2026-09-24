-- Business-identity display fields.
--
-- email mirrors the Firebase Auth email claim from the ID token (synced on
-- every resolve — see identity.ts's syncPlayerEmailAndDisplayName /
-- syncCaretakerEmailAndDisplayName), never invented or user-edited through
-- this app.
--
-- display_name starts as the email local-part (everything before the first
-- "@") but is meant to be independently editable later: the sync functions
-- only ever set it via COALESCE(display_name, ...), so once populated it is
-- never overwritten by a later login.
--
-- Existing rows: neither column can be backfilled by this migration. No
-- email has ever been stored anywhere in D1 before this — not on
-- players/caretakers, not on auth_identities/caretaker_auth_identities — and
-- a SQL-only migration has no way to call Firebase to look one up. Both
-- columns are added NULL for all pre-existing rows and self-heal the next
-- time that account authenticates again, the same lazy, per-request pattern
-- already used for the Firebase-UID -> internal-id migration itself, rather
-- than a bulk backfill job.

ALTER TABLE players ADD COLUMN email TEXT;
ALTER TABLE players ADD COLUMN display_name TEXT;

ALTER TABLE caretakers ADD COLUMN email TEXT;
ALTER TABLE caretakers ADD COLUMN display_name TEXT;
