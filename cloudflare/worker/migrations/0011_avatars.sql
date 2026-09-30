-- Avatars: each account shows one of the built-in pictures, its own photo,
-- or nothing (the apps then show a placeholder).
--
-- avatar_preset    1-5: one of the built-in pictures, which every app ships
--                  itself, so only the number is stored.
-- avatar_photo_id  a random ID for an uploaded photo. The photo is in the
--                  private R2 bucket (binding AVATARS) at avatars/{id}, and
--                  is served only through GET /v1/avatars/{id} to people
--                  allowed to see it. A new photo gets a new ID, so a cached
--                  copy of the old one is never shown as the new one.
--
-- At most one of the two is set. The API writes both in one statement.

ALTER TABLE accounts ADD COLUMN avatar_preset INTEGER
  CHECK (avatar_preset IS NULL OR avatar_preset BETWEEN 1 AND 5);
ALTER TABLE accounts ADD COLUMN avatar_photo_id TEXT
  CHECK (avatar_photo_id IS NULL OR (avatar_preset IS NULL AND length(avatar_photo_id) = 36));

CREATE UNIQUE INDEX idx_accounts_avatar_photo
  ON accounts (avatar_photo_id)
  WHERE avatar_photo_id IS NOT NULL;
