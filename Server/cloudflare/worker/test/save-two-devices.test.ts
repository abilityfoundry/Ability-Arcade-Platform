/*
  One Player's save, written from two places, with the requests each place
  really sends:
  - the headset: POST /v1/sync with a device access token, naming its Player
    (CloudSyncHost.FlushRoutine);
  - the website game: GET /v1/me/save, then PUT /v1/save with the session
    cookie (CloudSyncHost.BootstrapWebsiteSession / FlushRoutine).
  The game stamps updatedAt with the device clock every time it saves
  (GameManager.SyncRuntimeIntoPlayerSave), including when the headset is taken
  off (OnApplicationPause) or the tab is hidden, not only when progress changes.
  Beside each save it sends saveBase: the server copy it was built on, and
  whether it saved offline. A save not built on the current server copy is
  merged with it (src/saveMerge.ts).
*/
import { describe, expect, it } from 'vitest';
import { api, createEnv, linkHeadset, sessionCookie, signUp } from './helpers';

type TestEnv = ReturnType<typeof createEnv>;

/** A save shaped exactly like the game's PlayerSave (Assets/_Shared/Save/PlayerSave.cs). */
function gameSave(
	playerId: string,
	updatedAt: string,
	progress: {
		mashLevel: number;
		xogold: number;
		platform: 'vr' | 'webgl';
		gardenDone?: number[];
		unlocked?: string[];
		cafe?: { currentLevel: number; levelVariant: number };
		contrastEnhanced?: boolean;
		holdTime?: number;
	},
) {
	return {
		schemaVersion: 2,
		playerId,
		createdAt: '2026-12-01T09:00:00.000Z',
		updatedAt,
		lastPlayedAt: updatedAt,
		lastPlatform: progress.platform,
		lastGame: 'monster_mash',
		xogold: progress.xogold,
		unlockedItemIds: progress.unlocked ?? ['hat_red'],
		games: {
			monsterMash: { currentLevel: progress.mashLevel },
			musicCafe: progress.cafe ?? { currentLevel: 2, levelVariant: 1 },
			cloudyGarden: { currentLevel: 1, completedLevels: progress.gardenDone ?? [0] },
		},
		settings: {
			locale: 'en',
			ttsOn: true,
			arMode: false,
			desaturated: false,
			contrastEnhanced: progress.contrastEnhanced ?? true,
			raySelection: true,
		},
		inputCalibration: {
			scheme: 'Standard',
			mode: 'Hold',
			holdTime: progress.holdTime ?? 0.6,
			tapDuration: 0.25,
			canHold: true,
			primaryPath: '<XRController>{RightHand}/triggerPressed',
			secondaryPath: '',
			primaryButtonName: 'Trigger',
			secondaryButtonName: '',
			primaryDevice: 'Right controller',
			secondaryDevice: '',
		},
	};
}

/** A Player with a linked headset (access token) and a signed-in website tab (cookie). */
async function playerOnTwoDevices(env: TestEnv) {
	const playerId = await signUp(env, 'uid-sam', 'player', { email: 'sam@example.com' });
	const { deviceCredential } = await linkHeadset(env, 'uid-sam', 'player');
	const session = await api(env, 'POST', '/v1/device/session', { token: deviceCredential, json: { playerId } });
	expect(session.status).toBe(200);
	const cookie = await sessionCookie(env, 'uid-sam', 'player', { email: 'sam@example.com' });
	return { playerId, headsetToken: session.json.accessToken as string, cookie };
}

type Base = { updatedAt: string; xogold: number; offline?: boolean };

const headsetSync = (env: TestEnv, token: string, playerId: string, save: unknown, saveBase?: Base) =>
	api(env, 'POST', '/v1/sync', { token, json: { playerId, save, saveBase, sessions: [], events: [] } });
const headsetLoad = (env: TestEnv, token: string) => api(env, 'GET', '/v1/me/save', { token });
const websiteLoad = (env: TestEnv, cookie: string) => api(env, 'GET', '/v1/me/save', { cookie });
const websiteSave = (env: TestEnv, cookie: string, save: unknown, saveBase?: Base) =>
	api(env, 'PUT', '/v1/save', { cookie, json: { save, saveBase } });

const T = (minute: string) => `2026-12-16T10:${minute}:00.000Z`;

/** 10:00 the headset starts: the server copy it loads is level 3, 10 coins. */
async function startedOnHeadset(env: TestEnv) {
	const devices = await playerOnTwoDevices(env);
	const start = gameSave(devices.playerId, T('00'), { mashLevel: 3, xogold: 10, platform: 'vr' });
	const res = await headsetSync(env, devices.headsetToken, devices.playerId, start, { updatedAt: '', xogold: 0 });
	expect(res.json.save.status).toBe('created');
	return { ...devices, startBase: { updatedAt: T('00'), xogold: 10 } };
}

/** 10:10 the website loads the server copy, finishes two levels (to 5) and earns 20 coins (to 30). */
async function websitePlays(
	env: TestEnv,
	cookie: string,
	playerId: string,
	extra: Partial<Parameters<typeof gameSave>[2]> = {},
) {
	const loaded = (await websiteLoad(env, cookie)).json.save;
	const put = await websiteSave(
		env,
		cookie,
		gameSave(playerId, T('10'), { mashLevel: 5, xogold: 30, platform: 'webgl', ...extra }),
		{ updatedAt: loaded.updatedAt, xogold: loaded.xogold },
	);
	expect(put.status).toBe(200);
	expect(put.json.status).toBe('updated');
}

describe('one save, headset and website', () => {
	it('every field the game writes comes back unchanged on the other device', async () => {
		const env = createEnv();
		const { playerId, headsetToken, cookie } = await playerOnTwoDevices(env);

		const fromHeadset = gameSave(playerId, T('00'), { mashLevel: 3, xogold: 10, platform: 'vr', gardenDone: [0, 1] });
		const synced = await headsetSync(env, headsetToken, playerId, fromHeadset, { updatedAt: '', xogold: 0 });
		expect(synced.status).toBe(200);
		expect(synced.json.save.status).toBe('created');
		expect((await websiteLoad(env, cookie)).json.save).toEqual(fromHeadset);

		const fromWebsite = gameSave(playerId, T('10'), {
			mashLevel: 5,
			xogold: 30,
			platform: 'webgl',
			gardenDone: [0, 1],
		});
		const put = await websiteSave(env, cookie, fromWebsite, { updatedAt: T('00'), xogold: 10 });
		expect(put.json.status).toBe('updated');
		expect((await headsetLoad(env, headsetToken)).json.save).toEqual(fromWebsite);
	});

	it('a save built on the current server copy replaces it as sent', async () => {
		const env = createEnv();
		const { playerId, headsetToken, startBase } = await startedOnHeadset(env);
		const next = gameSave(playerId, T('05'), { mashLevel: 4, xogold: 14, platform: 'vr' });
		const res = await headsetSync(env, headsetToken, playerId, next, startBase);
		expect(res.json.save.status).toBe('updated');
		expect((await headsetLoad(env, headsetToken)).json.save).toEqual(next);
	});

	it("the headset taken off after the website played keeps the website's progress, and gets it back", async () => {
		const env = createEnv();
		const { playerId, headsetToken, cookie, startBase } = await startedOnHeadset(env);
		await websitePlays(env, cookie, playerId);

		// 10:20 the headset, still holding what it loaded at 10:00, is taken off and saves.
		const res = await headsetSync(
			env,
			headsetToken,
			playerId,
			gameSave(playerId, T('20'), { mashLevel: 3, xogold: 10, platform: 'vr' }),
			startBase,
		);
		expect(res.status).toBe(200);
		expect(res.json.save.status).toBe('merged');
		expect(res.json.save.serverSave.games.monsterMash.currentLevel).toBe(5);
		expect(res.json.save.serverSave.xogold).toBe(30);
		expect(res.json.save.serverUpdatedAt).toBe(res.json.save.serverSave.updatedAt);

		const after = (await websiteLoad(env, cookie)).json.save;
		expect(after).toEqual(res.json.save.serverSave);
	});

	it('online, coins are the server copy plus what this device earned or spent since its base', async () => {
		for (const [headsetCoins, expected] of [
			[15, 35], // earned 5 on the headset, 20 on the website
			[6, 26], // spent 4 on the headset
		]) {
			const env = createEnv();
			const { playerId, headsetToken, cookie, startBase } = await startedOnHeadset(env);
			await websitePlays(env, cookie, playerId);
			const res = await headsetSync(
				env,
				headsetToken,
				playerId,
				gameSave(playerId, T('20'), { mashLevel: 4, xogold: headsetCoins, platform: 'vr' }),
				startBase,
			);
			expect(res.json.save.serverSave.xogold).toBe(expected);
		}
	});

	it('offline, coins come from the newer save; levels still keep the higher', async () => {
		// Headset saved offline at 10:05, before the website's 10:10: the website's coins.
		let env = createEnv();
		let d = await startedOnHeadset(env);
		await websitePlays(env, d.cookie, d.playerId);
		let res = await headsetSync(
			env,
			d.headsetToken,
			d.playerId,
			gameSave(d.playerId, T('05'), { mashLevel: 4, xogold: 20, platform: 'vr' }),
			{ ...d.startBase, offline: true },
		);
		expect(res.json.save.status).toBe('merged');
		expect(res.json.save.serverSave.xogold).toBe(30);
		expect(res.json.save.serverSave.games.monsterMash.currentLevel).toBe(5);

		// Headset saved offline at 10:15, after the website's 10:10: the headset's coins.
		env = createEnv();
		d = await startedOnHeadset(env);
		await websitePlays(env, d.cookie, d.playerId);
		res = await headsetSync(
			env,
			d.headsetToken,
			d.playerId,
			gameSave(d.playerId, T('15'), { mashLevel: 4, xogold: 25, platform: 'vr' }),
			{ ...d.startBase, offline: true },
		);
		expect(res.json.save.serverSave.xogold).toBe(25);
		expect(res.json.save.serverSave.games.monsterMash.currentLevel).toBe(5);
	});

	it('unlocks and finished garden levels come from both; each game from the side further on; settings from the newer save', async () => {
		const env = createEnv();
		const { playerId, headsetToken, cookie, startBase } = await startedOnHeadset(env);
		await websitePlays(env, cookie, playerId, {
			unlocked: ['hat_red', 'hat_blue'],
			gardenDone: [0, 2],
			cafe: { currentLevel: 2, levelVariant: 1 },
			contrastEnhanced: false,
		});
		const res = await headsetSync(
			env,
			headsetToken,
			playerId,
			gameSave(playerId, T('20'), {
				mashLevel: 3,
				xogold: 10,
				platform: 'vr',
				unlocked: ['hat_red', 'scarf'],
				gardenDone: [0, 1],
				cafe: { currentLevel: 4, levelVariant: 2 },
				contrastEnhanced: true,
				holdTime: 0.9,
			}),
			startBase,
		);
		const merged = res.json.save.serverSave;
		expect(merged.unlockedItemIds).toEqual(['hat_red', 'hat_blue', 'scarf']);
		expect(merged.games.cloudyGarden.completedLevels).toEqual([0, 1, 2]);
		expect(merged.games.monsterMash.currentLevel).toBe(5);
		expect(merged.games.musicCafe).toEqual({ currentLevel: 4, levelVariant: 2 });
		// The headset's 10:20 save is the newer one.
		expect(merged.settings.contrastEnhanced).toBe(true);
		expect(merged.inputCalibration.holdTime).toBe(0.9);
		expect(merged.lastPlatform).toBe('vr');
		expect(merged.createdAt).toBe('2026-12-01T09:00:00.000Z');
	});

	it('a merge is also what the website gets when its save was built on an older copy', async () => {
		const env = createEnv();
		const { playerId, headsetToken, cookie, startBase } = await startedOnHeadset(env);
		// 10:05 the headset finishes a level (to 4, 14 coins) on its current copy.
		await headsetSync(
			env,
			headsetToken,
			playerId,
			gameSave(playerId, T('05'), { mashLevel: 4, xogold: 14, platform: 'vr' }),
			startBase,
		);
		// 10:10 the website, loaded at 10:00, saves level 3 and 12 coins.
		const put = await websiteSave(
			env,
			cookie,
			gameSave(playerId, T('10'), { mashLevel: 3, xogold: 12, platform: 'webgl' }),
			startBase,
		);
		expect(put.status).toBe(200);
		expect(put.json.status).toBe('merged');
		expect(put.json.save.games.monsterMash.currentLevel).toBe(4);
		expect(put.json.save.xogold).toBe(16);
	});

	it('older games, which send no saveBase, keep the timestamp rule: an older save is refused, every time', async () => {
		const env = createEnv();
		const { playerId, headsetToken, cookie } = await playerOnTwoDevices(env);
		await api(env, 'PUT', '/v1/save', {
			cookie,
			json: gameSave(playerId, T('10'), { mashLevel: 5, xogold: 30, platform: 'webgl' }),
		});

		const stale = gameSave(playerId, T('05'), { mashLevel: 4, xogold: 20, platform: 'vr' });
		for (let i = 0; i < 2; i++) {
			const res = await headsetSync(env, headsetToken, playerId, stale);
			expect(res.status).toBe(409);
			expect(res.json.save.status).toBe('conflict');
		}
		expect((await headsetLoad(env, headsetToken)).json.save.xogold).toBe(30);
	});

	it('refuses a malformed saveBase without storing the save', async () => {
		const env = createEnv();
		const { playerId, headsetToken } = await playerOnTwoDevices(env);
		const res = await api(env, 'POST', '/v1/sync', {
			token: headsetToken,
			json: {
				playerId,
				save: gameSave(playerId, T('00'), { mashLevel: 1, xogold: 1, platform: 'vr' }),
				saveBase: { xogold: 'ten' },
			},
		});
		expect(res.json.save.status).toBe('rejected');
		expect((await headsetLoad(env, headsetToken)).json.save).toBeNull();
	});
});
