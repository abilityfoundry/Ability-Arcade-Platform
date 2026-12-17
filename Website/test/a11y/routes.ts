/*
  Every state of every signed-in page that the suite audits, and how to reach
  it. Each state says which page it is for, which API responses it needs,
  whether a Caretaker must sign in first, and what must be on screen before
  the audit runs - so the audit can never measure a redirect or a spinner
  instead of the page it means to.

  Every route in APP_ROUTES (src/config/routes.ts) must have at least one
  state here; test/a11y/app.spec.ts checks that.
*/
import type { Page } from "@playwright/test";
import type { AppRoute } from "../../src/config/routes";
import * as fx from "../fixtures/api";
import type { ApiFixtures } from "./harness";

export interface AppState {
  route: AppRoute;
  name: string;
  api: ApiFixtures;
  /** Sign in as a Caretaker through the real form before visiting. */
  caretaker?: boolean;
  /** Proves the intended state rendered. Runs before the audit. */
  ready: (page: Page) => Promise<void>;
  /** Extra setup, such as stubbing the game frame. */
  setup?: (page: Page) => Promise<void>;
}

const serverError = {
  status: 500,
  json: fx.apiError("internal", "Something went wrong."),
};

/*
  The game frame loads a Unity build that isn't part of this repo. It is
  replaced with a minimal document, so the audit covers the page around the
  game and never depends on, or downloads, a build. The game itself is
  checked by hand (documentation/README-Accessibility.md).
*/
async function stubGame(page: Page) {
  await page.route("**/game/Build/game.loader.js", (route) =>
    route.fulfill({ status: 200, contentType: "text/javascript", body: "" }),
  );
  await page.route("**/game/index.html", (route) =>
    route.fulfill({
      status: 200,
      contentType: "text/html",
      body: '<!doctype html><html lang="en"><title>Game</title><canvas id="unity-canvas" aria-label="Game"></canvas><script>var buildUrl = "Build"; var loaderUrl = buildUrl + "/game.loader.js"; /* createUnityInstance */</script></html>',
    }),
  );
  await page.route("**/game/", (route) =>
    route.fulfill({
      status: 200,
      contentType: "text/html",
      body: '<!doctype html><html lang="en"><title>Game</title><canvas aria-label="Game"></canvas></html>',
    }),
  );
}

const caretakerBase: ApiFixtures = {
  "POST /v1/caretaker/auth/session": { json: fx.caretakerSession },
  // Caretakers sign in through /caretaker-account, which lists their headsets.
  "GET /v1/caretaker/devices": { json: fx.devicesEmpty },
  "GET /v1/account": { json: fx.caretakerAccount },
};

export const APP_STATES: AppState[] = [
  /* --- Player: dashboard ------------------------------------------------ */
  {
    route: "/dashboard",
    name: "with sessions",
    api: {
      "GET /v1/me/summary": { json: fx.summaryPopulated },
      "GET /v1/me/sessions": { json: fx.sessionsPopulated },
      "GET /v1/me/events": { json: fx.eventsPopulated },
      "GET /v1/me/progress": { json: fx.progressPopulated },
    },
    ready: async (page) => {
      await page.locator("#progress-charts .chart").nth(6).waitFor();
      await page.locator("#session-rows tr").nth(2).waitFor();
      await page.getByText("Showing your 3 most recent sessions").waitFor();
      await page.getByText("5 attempts, 1 missed, 3 flowers").waitFor();
    },
  },
  {
    route: "/dashboard",
    name: "before the first game",
    api: {
      "GET /v1/me/summary": { json: fx.summaryEmpty },
      "GET /v1/me/sessions": { json: fx.sessionsEmpty },
      "GET /v1/me/events": { json: fx.eventsEmpty },
      "GET /v1/me/progress": { json: fx.progressEmpty },
    },
    ready: async (page) => {
      await page.getByText("No sessions yet.").waitFor();
    },
  },
  {
    route: "/dashboard",
    name: "when the API fails",
    api: { "GET /v1/me/summary": serverError },
    ready: async (page) => {
      await page.getByText("Your progress couldn't be loaded.").waitFor();
    },
  },

  /* --- Player: play ----------------------------------------------------- */
  {
    route: "/play",
    name: "with the game available",
    api: { "GET /v1/me/save": { json: fx.saveWithProgress } },
    setup: stubGame,
    ready: async (page) => {
      await page.locator("#play-frame").waitFor();
      await page.getByText("Loading the game…").waitFor();
    },
  },
  {
    route: "/play",
    name: "without a browser build",
    api: { "GET /v1/me/save": { json: fx.saveEmpty } },
    ready: async (page) => {
      await page.locator("#play-missing").waitFor();
    },
  },
  {
    route: "/play",
    name: "when the API fails",
    api: { "GET /v1/me/save": serverError },
    ready: async (page) => {
      await page.getByText("couldn't be loaded").waitFor();
    },
  },

  /* --- Player: send a request ------------------------------------------- */
  {
    route: "/send-request",
    name: "with a board open and a word picked",
    api: { "GET /v1/me/summary": { json: fx.summaryPopulated } },
    ready: async (page) => {
      await page.getByRole("button", { name: "Quick Core 24" }).click();
      await page.locator("#aac-grid .aac-cell").first().click();
      await page.locator("#aac-send").waitFor();
    },
  },
  {
    route: "/send-request",
    name: "when the API fails",
    api: { "GET /v1/me/summary": serverError },
    ready: async (page) => {
      await page.getByText("The boards couldn't be loaded.").waitFor();
    },
  },

  /* --- Caretaker: dashboard --------------------------------------------- */
  {
    route: "/caretaker-dashboard",
    name: "with players",
    caretaker: true,
    api: {
      ...caretakerBase,
      "GET /v1/caretaker/players": { json: fx.playersPopulated },
    },
    ready: async (page) => {
      await page.locator("#signed-in").waitFor();
      await page.locator("#stat-players", { hasText: "2" }).waitFor();
    },
  },
  {
    route: "/caretaker-dashboard",
    name: "with no players",
    caretaker: true,
    api: {
      ...caretakerBase,
      "GET /v1/caretaker/players": { json: fx.playersEmpty },
    },
    ready: async (page) => {
      await page.locator("#stat-players", { hasText: "0" }).waitFor();
    },
  },

  /* --- Caretaker: players ----------------------------------------------- */
  {
    route: "/caretaker-players",
    name: "with players",
    caretaker: true,
    api: {
      ...caretakerBase,
      "GET /v1/caretaker/players": { json: fx.playersPopulated },
      "GET /v1/caretaker/tasks": { json: fx.caretakerTasksEmpty },
    },
    ready: async (page) => {
      await page.locator("#players-list li").nth(1).waitFor();
      await page.locator("#tasks-empty").waitFor();
    },
  },
  {
    route: "/caretaker-players",
    name: "with a player's progress open",
    caretaker: true,
    api: {
      ...caretakerBase,
      "GET /v1/caretaker/players": { json: fx.playersPopulated },
      "GET /v1/caretaker/tasks": { json: fx.caretakerTasksEmpty },
      [`GET /v1/caretaker/players/${fx.playersPopulated.players[0].playerId}/progress`]:
        { json: fx.progressPopulated },
    },
    ready: async (page) => {
      await page.getByRole("button", { name: "Progress of Sam" }).click();
      await page.locator(".player-progress .chart").nth(6).waitFor();
    },
  },
  {
    route: "/caretaker-players",
    name: "with requests from players",
    caretaker: true,
    api: {
      ...caretakerBase,
      "GET /v1/caretaker/players": { json: fx.playersPopulated },
      "GET /v1/caretaker/tasks": { json: fx.caretakerTasksPopulated },
    },
    ready: async (page) => {
      await page.locator("#tasks-list li").nth(1).waitFor();
    },
  },
  {
    route: "/caretaker-players",
    name: "with no players",
    caretaker: true,
    api: {
      ...caretakerBase,
      "GET /v1/caretaker/players": { json: fx.playersEmpty },
      "GET /v1/caretaker/tasks": { json: fx.caretakerTasksEmpty },
    },
    ready: async (page) => {
      await page.locator("#players-empty").waitFor();
    },
  },
];
