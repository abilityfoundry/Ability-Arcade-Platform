/*
  Deleting an account, from the website: the requests, the receipt that
  lets /delete-account show progress after signing out, and when a password
  has to be asked for again. No Firebase or DOM here, so it can be tested
  on its own (test/account-deletion.test.ts).
*/
import type { ApiResult } from "./api-types";
import { workerUrl } from "./config";
import { readApiResult } from "./session-exchange";

/** Sent by the Delete button; the API refuses a deletion without it. */
export const DELETE_CONFIRMATION = "delete my account";

/** The API needs a sign-in at most 5 minutes old; ask again after 4. */
const FRESH_SIGN_IN_SEC = 4 * 60;

/** Where the receipt waits while the person is signed out. */
const RECEIPT_KEY = "aa-account-deletion-receipt";

export type DeletionStatus = "deleting" | "deleted";

export interface DeletionStarted {
  status: DeletionStatus;
  receipt?: string;
}

function isDeletionStarted(value: unknown): value is DeletionStarted {
  if (typeof value !== "object" || value === null) return false;
  const v = value as Record<string, unknown>;
  return (
    (v.status === "deleting" && typeof v.receipt === "string") ||
    v.status === "deleted"
  );
}

function isDeletionState(value: unknown): value is { status: DeletionStatus } {
  if (typeof value !== "object" || value === null) return false;
  const status = (value as Record<string, unknown>).status;
  return status === "deleting" || status === "deleted";
}

/** Whether a sign-in at `authTimeSec` is too old for deletion. */
export function needsPasswordAgain(
  authTimeSec: number,
  nowMs = Date.now(),
): boolean {
  return (
    !Number.isFinite(authTimeSec) ||
    nowMs / 1000 - authTimeSec > FRESH_SIGN_IN_SEC
  );
}

/** DELETE /v1/account with a fresh Firebase ID token. */
export async function requestAccountDeletion(
  idToken: string,
): Promise<ApiResult<DeletionStarted>> {
  const response = await fetch(workerUrl("/v1/account"), {
    method: "DELETE",
    headers: {
      Authorization: `Bearer ${idToken}`,
      "Content-Type": "application/json",
    },
    body: JSON.stringify({ confirm: DELETE_CONFIRMATION }),
  });
  return readApiResult(response, isDeletionStarted);
}

/** How a deletion is going, by its receipt. Needs no sign-in. */
export async function fetchDeletionStatus(
  receipt: string,
): Promise<ApiResult<{ status: DeletionStatus }>> {
  const response = await fetch(
    workerUrl(`/v1/account-deletions/${encodeURIComponent(receipt)}`),
  );
  return readApiResult(response, isDeletionState);
}

export function rememberReceipt(receipt: string): void {
  try {
    localStorage.setItem(RECEIPT_KEY, receipt);
  } catch {
    // Progress just won't be shown after sign-out.
  }
}

export function storedReceipt(): string | null {
  try {
    return localStorage.getItem(RECEIPT_KEY);
  } catch {
    return null;
  }
}

export function forgetReceipt(): void {
  try {
    localStorage.removeItem(RECEIPT_KEY);
  } catch {
    // Nothing to forget.
  }
}

/** Removes what this browser kept about the deleted account. */
export function clearLocalAccountData(): void {
  try {
    for (const key of Object.keys(localStorage)) {
      if (key.startsWith("xogo-caretaker-pending-requests:"))
        localStorage.removeItem(key);
    }
  } catch {
    // Storage may be unavailable; nothing was kept there then.
  }
}
