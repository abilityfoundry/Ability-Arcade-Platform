import { ValidationError } from './validate';

/**
 * What a device's save was built on: the server copy it last loaded or had
 * accepted. Sent beside the save (never inside it) by games that merge.
 */
export interface SaveBase {
	/** updatedAt of that server copy; '' when the device never had one. */
	updatedAt: string;
	/** Coins in that server copy. */
	xogold: number;
	/** True when the device saved while it couldn't reach the server. */
	offline: boolean;
}

/** Reads `saveBase`; undefined when absent (older games, which keep the timestamp rule). */
export function parseSaveBase(value: unknown): SaveBase | undefined {
	if (value === undefined || value === null) return undefined;
	if (!isRecord(value)) throw new ValidationError('saveBase must be an object.');
	const updatedAt = value.updatedAt === undefined || value.updatedAt === null ? '' : value.updatedAt;
	if (typeof updatedAt !== 'string') throw new ValidationError('saveBase.updatedAt must be a string.');
	const xogold = value.xogold === undefined || value.xogold === null ? 0 : value.xogold;
	if (typeof xogold !== 'number' || !Number.isInteger(xogold)) {
		throw new ValidationError('saveBase.xogold must be an integer.');
	}
	return { updatedAt, xogold, offline: value.offline === true };
}

/**
 * One save from the server copy and a device's save that wasn't built on it
 * (another device saved in between):
 * - each game keeps whichever side is further on (higher currentLevel, the
 *   newer save on a tie), and Cloudy Garden's completed levels from both;
 * - unlocked items from both;
 * - coins: online, the server's plus what this device earned or spent since
 *   its base; offline, the newer save's;
 * - settings, calibration and everything else from the newer save.
 * "Newer" is by updatedAt; on a tie the incoming save.
 */
export function mergeSaves(
	server: Record<string, unknown>,
	incoming: Record<string, unknown>,
	base: SaveBase,
	nowIso: string,
): Record<string, unknown> {
	const incomingNewer = time(incoming.updatedAt) >= time(server.updatedAt);
	const newer = incomingNewer ? incoming : server;
	const merged: Record<string, unknown> = structuredClone(newer);

	merged.games = mergeGames(asRecord(server.games), asRecord(incoming.games), incomingNewer);
	merged.unlockedItemIds = union(asArray(server.unlockedItemIds), asArray(incoming.unlockedItemIds));
	merged.xogold = base.offline
		? newer.xogold
		: Math.max(0, asInt(server.xogold) + (asInt(incoming.xogold) - base.xogold));
	merged.createdAt = time(server.createdAt) <= time(incoming.createdAt) ? server.createdAt : incoming.createdAt;
	merged.updatedAt = latestIso([nowIso, server.updatedAt, incoming.updatedAt]);
	return merged;
}

function mergeGames(
	server: Record<string, unknown>,
	incoming: Record<string, unknown>,
	incomingNewer: boolean,
): Record<string, unknown> {
	const games: Record<string, unknown> = {};
	for (const key of new Set([...Object.keys(server), ...Object.keys(incoming)])) {
		const s = server[key];
		const i = incoming[key];
		if (!isRecord(s) || !isRecord(i)) {
			games[key] = structuredClone(i !== undefined ? i : s);
			continue;
		}
		const sLevel = asInt(s.currentLevel);
		const iLevel = asInt(i.currentLevel);
		const takeIncoming = iLevel > sLevel || (iLevel === sLevel && incomingNewer);
		const game: Record<string, unknown> = structuredClone(takeIncoming ? i : s);
		if (Array.isArray(s.completedLevels) || Array.isArray(i.completedLevels)) {
			game.completedLevels = union(asArray(s.completedLevels), asArray(i.completedLevels)).sort(
				(a, b) => asInt(a) - asInt(b),
			);
		}
		games[key] = game;
	}
	return games;
}

function union(a: unknown[], b: unknown[]): unknown[] {
	const out = [...a];
	for (const item of b) if (!out.includes(item)) out.push(item);
	return out;
}

function latestIso(values: unknown[]): string {
	let best = '';
	for (const value of values) {
		if (typeof value === 'string' && (best === '' || time(value) > time(best))) best = value;
	}
	return best;
}

function time(value: unknown): number {
	const ms = typeof value === 'string' ? Date.parse(value) : NaN;
	return Number.isNaN(ms) ? 0 : ms;
}

function asInt(value: unknown): number {
	return typeof value === 'number' && Number.isFinite(value) ? Math.trunc(value) : 0;
}

function asArray(value: unknown): unknown[] {
	return Array.isArray(value) ? value : [];
}

function asRecord(value: unknown): Record<string, unknown> {
	return isRecord(value) ? value : {};
}

function isRecord(value: unknown): value is Record<string, unknown> {
	return typeof value === 'object' && value !== null && !Array.isArray(value);
}
