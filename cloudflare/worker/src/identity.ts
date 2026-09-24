import type { Env } from "./constants";
import { getSave, putSave } from "./r2";

export const AUTH_PROVIDER_FIREBASE = "firebase";

/** Everything before the first "@". Used only as an initial display_name default. */
export function deriveDisplayNameFromEmail(email: string): string {
  const at = email.indexOf("@");
  return at > 0 ? email.slice(0, at) : email;
}

/**
 * Mirrors the Firebase Auth email onto an existing players row and fills
 * display_name only if it's still unset (COALESCE) — display_name is meant
 * to be independently editable later, so a returning user's own edit is
 * never overwritten by this. No-ops if the token carried no email.
 */
async function syncPlayerEmailAndDisplayName(
  env: Env,
  playerId: string,
  email: string | undefined
): Promise<void> {
  if (!email) return;
  await env.DB.prepare(
    `UPDATE players SET email = ?, display_name = COALESCE(display_name, ?) WHERE player_id = ?`
  )
    .bind(email, deriveDisplayNameFromEmail(email), playerId)
    .run();
}

/** Caretaker equivalent of syncPlayerEmailAndDisplayName. */
async function syncCaretakerEmailAndDisplayName(
  env: Env,
  caretakerId: string,
  email: string | undefined
): Promise<void> {
  if (!email) return;
  await env.DB.prepare(
    `UPDATE caretakers SET email = ?, display_name = COALESCE(display_name, ?) WHERE caretaker_id = ?`
  )
    .bind(email, deriveDisplayNameFromEmail(email), caretakerId)
    .run();
}

/** Internal player ids must never equal the Firebase UID. */
export function newInternalPlayerId(firebaseUid: string): string {
  let id = crypto.randomUUID();
  while (id === firebaseUid) {
    id = crypto.randomUUID();
  }
  return id;
}

export async function lookupPlayerIdByFirebaseUid(
  env: Env,
  firebaseUid: string
): Promise<string | null> {
  const row = await env.DB.prepare(
    `SELECT player_id FROM auth_identities
     WHERE provider = ? AND provider_uid = ?`
  )
    .bind(AUTH_PROVIDER_FIREBASE, firebaseUid)
    .first<{ player_id: string }>();
  return row?.player_id ?? null;
}

/**
 * Resolve Firebase UID → internal player_id.
 *
 * Creates a stable mapping on first sight. If legacy data still keys by Firebase
 * UID, migrates that player's D1 rows and copies R2 save to the new key (keeps
 * the legacy R2 object — never deleted).
 *
 * The D1 writes for one migration are batched (atomic: all-or-nothing), so a
 * crash mid-migration can't split a player's rows across two ids. If a
 * concurrent request already resolved this Firebase UID (auth_identities'
 * primary key rejects the second insert), this converges on that request's
 * result instead of erroring.
 */
export async function resolvePlayerIdForFirebaseUid(
  env: Env,
  firebaseUid: string,
  email?: string,
  nowIso = new Date().toISOString()
): Promise<string> {
  if (!firebaseUid) {
    throw new Error("firebaseUid is required");
  }

  const existing = await lookupPlayerIdByFirebaseUid(env, firebaseUid);
  if (existing) {
    // Lazy backfill/sync on every subsequent login — same lazy, per-request
    // pattern as the UID->player_id migration itself, no bulk backfill job.
    await syncPlayerEmailAndDisplayName(env, existing, email);
    return existing;
  }

  const playerId = newInternalPlayerId(firebaseUid);
  const displayName = email ? deriveDisplayNameFromEmail(email) : null;

  const legacyPlayer = await env.DB.prepare(
    `SELECT player_id FROM players WHERE player_id = ?`
  )
    .bind(firebaseUid)
    .first<{ player_id: string }>();

  try {
    if (legacyPlayer) {
      await migrateLegacyUidKeyedPlayer(env, firebaseUid, playerId, nowIso, email ?? null, displayName);
    } else {
      await env.DB.batch([
        env.DB.prepare(
          `INSERT INTO players (player_id, created_at, last_seen_at, last_platform, last_game, email, display_name)
           VALUES (?, ?, ?, NULL, NULL, ?, ?)`
        ).bind(playerId, nowIso, nowIso, email ?? null, displayName),
        env.DB.prepare(
          `INSERT INTO auth_identities (provider, provider_uid, player_id, created_at)
           VALUES (?, ?, ?, ?)`
        ).bind(AUTH_PROVIDER_FIREBASE, firebaseUid, playerId, nowIso),
      ]);
      await copyLegacyR2SaveIfPresent(env, firebaseUid, playerId);
    }
  } catch (err) {
    // Most likely: a concurrent request already inserted this (provider,
    // provider_uid) row first. Converge on whatever id won instead of
    // failing the request or leaving two ids in play.
    const winner = await lookupPlayerIdByFirebaseUid(env, firebaseUid);
    if (winner) {
      return winner;
    }
    throw err;
  }

  return playerId;
}

async function migrateLegacyUidKeyedPlayer(
  env: Env,
  firebaseUid: string,
  playerId: string,
  nowIso: string,
  email: string | null,
  displayName: string | null
): Promise<void> {
  const legacy = await env.DB.prepare(
    `SELECT created_at, last_seen_at, last_platform, last_game FROM players WHERE player_id = ?`
  )
    .bind(firebaseUid)
    .first<{
      created_at: string;
      last_seen_at: string;
      last_platform: string | null;
      last_game: string | null;
    }>();

  // One atomic batch: either the whole migration lands, or none of it does.
  // Keeps sessions/events/player row/identity mapping from splitting across
  // two ids if the Worker is interrupted partway through.
  await env.DB.batch([
    env.DB.prepare(
      `INSERT INTO players (player_id, created_at, last_seen_at, last_platform, last_game, email, display_name)
       VALUES (?, ?, ?, ?, ?, ?, ?)
       ON CONFLICT(player_id) DO NOTHING`
    ).bind(
      playerId,
      legacy?.created_at ?? nowIso,
      legacy?.last_seen_at ?? nowIso,
      legacy?.last_platform ?? null,
      legacy?.last_game ?? null,
      email,
      displayName
    ),
    env.DB.prepare(`UPDATE sessions SET player_id = ? WHERE player_id = ?`).bind(
      playerId,
      firebaseUid
    ),
    env.DB.prepare(`UPDATE gameplay_events SET player_id = ? WHERE player_id = ?`).bind(
      playerId,
      firebaseUid
    ),
    env.DB.prepare(`DELETE FROM players WHERE player_id = ?`).bind(firebaseUid),
    env.DB.prepare(
      `INSERT INTO auth_identities (provider, provider_uid, player_id, created_at)
       VALUES (?, ?, ?, ?)`
    ).bind(AUTH_PROVIDER_FIREBASE, firebaseUid, playerId, nowIso),
  ]);

  await copyLegacyR2SaveIfPresent(env, firebaseUid, playerId);
}

/** Internal caretaker ids must never equal the Firebase UID (or collide with player ids). */
export function newInternalCaretakerId(firebaseUid: string): string {
  let id = crypto.randomUUID();
  while (id === firebaseUid) {
    id = crypto.randomUUID();
  }
  return id;
}

export async function lookupCaretakerIdByFirebaseUid(
  env: Env,
  firebaseUid: string
): Promise<string | null> {
  const row = await env.DB.prepare(
    `SELECT caretaker_id FROM caretaker_auth_identities
     WHERE provider = ? AND provider_uid = ?`
  )
    .bind(AUTH_PROVIDER_FIREBASE, firebaseUid)
    .first<{ caretaker_id: string }>();
  return row?.caretaker_id ?? null;
}

/**
 * Resolve Firebase UID → internal caretaker_id.
 *
 * Caretaker accounts have no legacy UID-keyed rows to migrate (this is a new
 * identity space), so this only ever mints a new id on first sight. Same
 * atomic-insert + converge-on-conflict pattern as resolvePlayerIdForFirebaseUid
 * for concurrent-request safety.
 */
export async function resolveCaretakerIdForFirebaseUid(
  env: Env,
  firebaseUid: string,
  email?: string,
  nowIso = new Date().toISOString()
): Promise<string> {
  if (!firebaseUid) {
    throw new Error("firebaseUid is required");
  }

  const existing = await lookupCaretakerIdByFirebaseUid(env, firebaseUid);
  if (existing) {
    await syncCaretakerEmailAndDisplayName(env, existing, email);
    return existing;
  }

  const caretakerId = newInternalCaretakerId(firebaseUid);
  const displayName = email ? deriveDisplayNameFromEmail(email) : null;

  try {
    await env.DB.batch([
      env.DB.prepare(
        `INSERT INTO caretakers (caretaker_id, created_at, last_seen_at, email, display_name)
         VALUES (?, ?, ?, ?, ?)`
      ).bind(caretakerId, nowIso, nowIso, email ?? null, displayName),
      env.DB.prepare(
        `INSERT INTO caretaker_auth_identities (provider, provider_uid, caretaker_id, created_at)
         VALUES (?, ?, ?, ?)`
      ).bind(AUTH_PROVIDER_FIREBASE, firebaseUid, caretakerId, nowIso),
    ]);
  } catch (err) {
    const winner = await lookupCaretakerIdByFirebaseUid(env, firebaseUid);
    if (winner) {
      return winner;
    }
    throw err;
  }

  return caretakerId;
}

async function copyLegacyR2SaveIfPresent(
  env: Env,
  firebaseUid: string,
  playerId: string
): Promise<void> {
  const legacy = await getSave(env, firebaseUid);
  if (!legacy) {
    return;
  }

  const already = await getSave(env, playerId);
  if (already) {
    return;
  }

  const incoming = {
    ...legacy.save,
    playerId,
    canonical: { ...legacy.save.canonical, playerId },
  };
  await putSave(env, playerId, incoming);
}
