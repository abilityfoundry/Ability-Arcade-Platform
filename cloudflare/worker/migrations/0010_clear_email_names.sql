-- display_name is never guessed from the email. Clears names that were set
-- to the email's local part (everything before the first "@"), so emails,
-- notifications and screens don't show an address as a name. A name that
-- differs from that local part is kept.

UPDATE players
SET display_name = NULL
WHERE email IS NOT NULL
  AND instr(email, '@') > 1
  AND display_name = substr(email, 1, instr(email, '@') - 1);

UPDATE caretakers
SET display_name = NULL
WHERE email IS NOT NULL
  AND instr(email, '@') > 1
  AND display_name = substr(email, 1, instr(email, '@') - 1);
