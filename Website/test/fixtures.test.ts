/*
  The browser suite fakes every API response. A fake that the real page
  scripts would reject tests nothing useful - the page would show its
  "invalid response" error instead of the state the test means to audit.
  Each fixture is run through the same validator the scripts use.
*/
import { describe, expect, it } from "vitest";
import {
  isAccountProfile,
  isCaretakerPlayers,
  isCaretakerRequests,
  isCaretakerSession,
  isMeEvents,
  isMeSave,
  isMeSessions,
  isMeSummary,
  isPlayerRequestResult,
  isPlayerSession,
  isDeviceAnswer,
  isDeviceAuthorizationPreview,
  isOwnedDevices,
  isCaretakerTasks,
  isTaskResult,
} from "../src/scripts/api-validation";
import * as fx from "./fixtures/api";

describe("API fixtures match what the page scripts accept", () => {
  it.each([
    ["playerAccount", fx.playerAccount, isAccountProfile],
    ["caretakerAccount", fx.caretakerAccount, isAccountProfile],
    ["playerSession", fx.playerSession, isPlayerSession],
    ["caretakerSession", fx.caretakerSession, isCaretakerSession],
    ["saveWithProgress", fx.saveWithProgress, isMeSave],
    ["saveEmpty", fx.saveEmpty, isMeSave],
    ["summaryPopulated", fx.summaryPopulated, isMeSummary],
    ["summaryEmpty", fx.summaryEmpty, isMeSummary],
    ["sessionsPopulated", fx.sessionsPopulated, isMeSessions],
    ["sessionsEmpty", fx.sessionsEmpty, isMeSessions],
    ["eventsPopulated", fx.eventsPopulated, isMeEvents],
    ["eventsEmpty", fx.eventsEmpty, isMeEvents],
    ["playersPopulated", fx.playersPopulated, isCaretakerPlayers],
    ["playersEmpty", fx.playersEmpty, isCaretakerPlayers],
    ["requestCreated", fx.requestCreated, isPlayerRequestResult],
    ["requestApproved", fx.requestApproved, isPlayerRequestResult],
    ["requestRejected", fx.requestRejected, isPlayerRequestResult],
    [
      "caretakerRequestsPopulated",
      fx.caretakerRequestsPopulated,
      isCaretakerRequests,
    ],
    ["caretakerRequestsEmpty", fx.caretakerRequestsEmpty, isCaretakerRequests],
    ["devicePreview", fx.devicePreview, isDeviceAuthorizationPreview],
    ["deviceApproved", fx.deviceApproved, isDeviceAnswer],
    ["deviceDenied", fx.deviceDenied, isDeviceAnswer],
    ["devicesPopulated", fx.devicesPopulated, isOwnedDevices],
    ["devicesEmpty", fx.devicesEmpty, isOwnedDevices],
    ["caretakerTasksPopulated", fx.caretakerTasksPopulated, isCaretakerTasks],
    ["caretakerTasksEmpty", fx.caretakerTasksEmpty, isCaretakerTasks],
    ["taskDone", fx.taskDone, isTaskResult],
  ] as const)("%s", (_name, fixture, validate) => {
    expect(validate(fixture)).toBe(true);
  });

  it("uses only example.com addresses, never a real person's email", () => {
    const text = JSON.stringify(fx);
    for (const email of text.match(/[\w.+-]+@[\w.-]+/g) ?? []) {
      expect(email).toMatch(/@example\.com$/);
    }
  });
});
