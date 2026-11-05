export interface Env {
	SAVES: R2Bucket;
	/** Uploaded avatar photos (avatars.ts). Private: served only through the API. */
	AVATARS: R2Bucket;
	DB: D1Database;
	FIREBASE_PROJECT_ID: string;
	SESSION_SECRET: string;
	ALLOWED_ORIGINS?: string;
	/**
	 * Google service account (role: Firebase Authentication Admin) used only to
	 * resolve a Player's email to a Firebase UID for Caretaker connection
	 * requests (Identity Toolkit `accounts:lookup`, via a JWT-bearer OAuth2
	 * exchange — see firebaseAdmin.ts). Not used for anything else; the Worker
	 * still verifies ID tokens via the public JWKS, not this credential.
	 * Provision as `wrangler secret put`, never a plaintext [vars] value.
	 */
	FIREBASE_SERVICE_ACCOUNT_EMAIL?: string;
	FIREBASE_SERVICE_ACCOUNT_PRIVATE_KEY?: string;
	/**
	 * Signs headset access tokens (devices.ts). Separate from SESSION_SECRET so
	 * a headset token can never pass as a session cookie, or the reverse.
	 * Provision as `wrangler secret put`.
	 */
	DEVICE_TOKEN_SECRET?: string;
	/**
	 * Coarse per-minute limits (Workers Rate Limiting, per Cloudflare location,
	 * approximate): headsets asking for a code, polls with an unknown device
	 * code, and code lookups and approvals. Skipped when not bound.
	 */
	DEVICE_CREATE_LIMITER?: RateLimit;
	DEVICE_POLL_LIMITER?: RateLimit;
	CODE_LOOKUP_LIMITER?: RateLimit;
	CODE_APPROVE_LIMITER?: RateLimit;
	/** Task creation per Player per minute, so a stuck switch can't flood Caretakers. */
	TASK_CREATE_LIMITER?: RateLimit;
	/** Avatar changes per account per minute, so a stuck client can't churn storage. */
	AVATAR_WRITE_LIMITER?: RateLimit;
	/** Cloudflare Email Service (send_email binding), for the welcome email. */
	EMAIL?: import('./delivery').EmailSender;
}

export const COOKIE_NAME = 'xogo_session';
export const CARETAKER_COOKIE_NAME = 'xogo_caretaker_session';
export const COOKIE_MAX_AGE_SEC = 60 * 60;
export const SAVE_MAX_BYTES = 64 * 1024;
export const SYNC_MAX_BYTES = 512 * 1024;
export const MAX_SESSIONS_PER_SYNC = 50;
export const MAX_EVENTS_PER_SYNC = 200;
export const EVENT_PAYLOAD_MAX_CHARS = 16 * 1024;

export const GAMES = ['monster_mash', 'music_cafe', 'cloudy_garden', 'endless_runner'] as const;

export const PLATFORMS = ['vr', 'flat', 'webgl'] as const;

export const EVENT_TYPES = [
	'session_started',
	'session_ended',
	'level_started',
	'level_completed',
	'run_started',
	'run_completed',
	'content_unlocked',
	'xogold_changed',
	'mash_attempt',
	'cafe_note_hit',
	'session_context',
	'level_abandoned',
	'level_paused',
	'level_resumed',
	'input_action',
	'garden_rain_attempt',
	'garden_cloud_toggle',
	'garden_flower_bloomed',
] as const;

export const SESSION_RESULTS = ['abandoned', 'ended'] as const;

export type GameId = (typeof GAMES)[number];
export type PlatformId = (typeof PLATFORMS)[number];
export type EventType = (typeof EVENT_TYPES)[number];
