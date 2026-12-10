import type * as jose from 'jose';
import type { Env } from './constants';
import { authenticateCaretakerRequest, authenticateRequest } from './auth';
import { errorResponse, json } from './http';

/**
 * A Player's play over time, for the progress charts on the website and in
 * the companion app. Rows, not totals: the page groups them by the viewer's
 * own calendar day, which the server can't know.
 *
 * - `sessions`: when each game was played and for how long.
 * - `levels`: every finished level with the numbers its game records when
 *   the level is finished (see EventPayloads.cs). Fields a game doesn't
 *   record are null.
 */
export const PROGRESS_DEFAULT_DAYS = 90;
export const PROGRESS_MAX_DAYS = 365;

export function parseDays(raw: string | null): number {
	if (raw === null || raw === '') return PROGRESS_DEFAULT_DAYS;
	const n = Number(raw);
	if (!Number.isInteger(n) || n < 1) return PROGRESS_DEFAULT_DAYS;
	return Math.min(n, PROGRESS_MAX_DAYS);
}

export async function playerProgress(env: Env, playerId: string, days: number, now = new Date()) {
	const since = new Date(now.getTime() - days * 86_400_000).toISOString();

	const sessions = await env.DB.prepare(
		`SELECT game, platform, started_at, duration_sec
     FROM sessions
     WHERE player_id = ? AND started_at >= ?
     ORDER BY started_at`,
	)
		.bind(playerId, since)
		.all();

	const levels = await env.DB.prepare(
		`SELECT game, timestamp, level,
            json_extract(payload_json, '$.durationSec')           AS duration_sec,
            json_extract(payload_json, '$.attempts')              AS attempts,
            json_extract(payload_json, '$.failedMixCount')        AS failed_mix_count,
            json_extract(payload_json, '$.noteCount')             AS note_count,
            json_extract(payload_json, '$.notesMissedWithoutTap') AS notes_missed,
            json_extract(payload_json, '$.rainHits')              AS rain_hits,
            json_extract(payload_json, '$.rainMisses')            AS rain_misses,
            json_extract(payload_json, '$.flowersInLevel')        AS flowers_in_level,
            json_extract(payload_json, '$.flowersWatered')        AS flowers_watered
     FROM gameplay_events
     WHERE player_id = ? AND event_type = 'level_completed' AND timestamp >= ?
     ORDER BY timestamp`,
	)
		.bind(playerId, since)
		.all();

	return {
		days,
		since,
		sessions: sessions.results ?? [],
		levels: levels.results ?? [],
	};
}

/** GET /v1/me/progress?days= : the Player's own (website or app; not a headset). */
export async function handleMeProgress(request: Request, env: Env, getKey?: jose.JWTVerifyGetKey) {
	const auth = await authenticateRequest(request, env, getKey);
	const days = parseDays(new URL(request.url).searchParams.get('days'));
	return json({
		playerId: auth.playerId,
		...(await playerProgress(env, auth.playerId, days)),
	});
}

/**
 * GET /v1/caretaker/players/{playerId}/progress?days= : a linked Player's.
 * Not linked looks the same as no such Player.
 */
export async function handleCaretakerPlayerProgress(
	request: Request,
	env: Env,
	playerId: string,
	getKey?: jose.JWTVerifyGetKey,
) {
	const auth = await authenticateCaretakerRequest(request, env, getKey);
	const link = await env.DB.prepare(`SELECT 1 FROM caretaker_player_bindings WHERE caretaker_id = ? AND player_id = ?`)
		.bind(auth.caretakerId, playerId)
		.first();
	if (!link) return errorResponse(404, 'not_found', 'No such Player.');
	const days = parseDays(new URL(request.url).searchParams.get('days'));
	return json({ playerId, ...(await playerProgress(env, playerId, days)) });
}
