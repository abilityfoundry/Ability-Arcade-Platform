import { beforeEach, describe, expect, it, vi } from "vitest";

const mocks = vi.hoisted(() => ({
  save: vi.fn(),
  summary: vi.fn(),
  sessions: vi.fn(),
  events: vi.fn(),
  logout: vi.fn(),
  watch: vi.fn(),
  exchange: vi.fn(),
  redirect: vi.fn(),
}));
const elements = vi.hoisted(
  () => new Map<string, ReturnType<typeof element>>(),
);
function element() {
  return {
    textContent: "",
    hidden: true,
    disabled: false,
    className: "",
    focus: vi.fn(),
    replaceChildren: vi.fn(),
    appendChild: vi.fn(),
    handlers: new Map<string, () => Promise<void>>(),
    addEventListener(name: string, handler: () => Promise<void>) {
      this.handlers.set(name, handler);
    },
  };
}
function el(id: string) {
  let value = elements.get(id);
  if (!value) {
    value = element();
    elements.set(id, value);
  }
  return value;
}
vi.mock("../src/scripts/dom", () => ({ byId: (id: string) => el(id) }));
vi.mock("../src/scripts/config", () => ({ API_DISPLAY_URL: "/v1" }));
vi.mock("../src/scripts/caretaker-requests", () => ({
  showCaretakerRequests: vi.fn(),
  hideCaretakerRequests: vi.fn(),
}));
vi.mock("../src/scripts/delete-account-section", () => ({
  showDeleteAccount: vi.fn(),
  hideDeleteAccount: vi.fn(),
}));
vi.mock("../src/scripts/avatar-picker", () => ({
  showAvatarPicker: vi.fn(),
  hideAvatarPicker: vi.fn(),
}));
vi.mock("../src/scripts/headsets", () => ({
  showHeadsets: vi.fn(),
  hideHeadsets: vi.fn(),
}));
vi.mock("../src/config/signed-in-role", () => ({
  forgetSignedInRole: vi.fn(),
  rememberSignedInRole: vi.fn(),
}));
vi.mock("../src/scripts/auth", () => ({
  fetchMeSave: mocks.save,
  fetchMeSummary: mocks.summary,
  fetchMeSessions: mocks.sessions,
  fetchMeEvents: mocks.events,
  logout: mocks.logout,
  watchAuth: mocks.watch,
  exchangeFirebaseIdToken: mocks.exchange,
  clearReturnFromSignIn: vi.fn(),
  redirectToSignIn: mocks.redirect,
  localStorageHasSensitiveKeys: () => [],
  signInWithEmail: vi.fn(),
}));

beforeEach(() => {
  vi.resetModules();
  vi.clearAllMocks();
  // The account page reads the address for ?next= (returning to a page such
  // as headset linking after sign-in).
  vi.stubGlobal("window", { location: { search: "", assign: vi.fn() } });
  elements.clear();
  mocks.save.mockReset();
  mocks.logout.mockReset();
  mocks.watch.mockReset();
  mocks.summary.mockResolvedValue({
    status: 200,
    body: { playerId: "p1", sessionCount: 5 },
  });
  mocks.sessions.mockResolvedValue({ status: 200, body: { sessions: [] } });
  mocks.events.mockResolvedValue({ status: 200, body: { events: [] } });
  mocks.exchange.mockResolvedValue({ playerId: "p1", expiresInSec: 3600 });
});

describe("dashboard failures", () => {
  it.each(["sessions", "events"] as const)(
    "does not claim empty progress when %s fails",
    async (endpoint) => {
      mocks[endpoint].mockResolvedValue({ status: 500, body: null });
      await import("../src/scripts/dashboard");
      await vi.waitFor(() =>
        expect(el("data-status").textContent).toContain("couldn't be loaded"),
      );
      expect(el("stat-minutes").textContent).not.toBe("0");
      expect(el("session-rows").appendChild).not.toHaveBeenCalled();
      expect(el("event-rows").appendChild).not.toHaveBeenCalled();
    },
  );
});

describe("account failures", () => {
  it("shows a load failure rather than claiming the save is empty", async () => {
    const completed: Promise<void>[] = [];
    mocks.watch.mockImplementation(
      (callback: (user: { email: string }) => Promise<void>) => {
        completed.push(callback({ email: "test@example.com" }));
      },
    );
    mocks.save.mockResolvedValue({ status: 500, body: null });
    await import("../src/scripts/account-page");
    await Promise.all(completed);
    expect(el("save-status").textContent).toContain("couldn’t be loaded");
    expect(el("auth-status").textContent).toContain("couldn’t be loaded");
  });

  it("describes the localStorage check accurately", async () => {
    await import("../src/scripts/account-page");
    expect(el("storage-status").textContent).toContain("localStorage");
    expect(el("storage-status").textContent).toContain("IndexedDB and cookies");
  });

  it.each([200, 500])(
    "offers a working retry when sign-out verification returns %s",
    async (status) => {
      const callbacks: Array<(user: null) => Promise<void>> = [];
      mocks.watch.mockImplementation(
        (callback: (user: null) => Promise<void>) => callbacks.push(callback),
      );
      mocks.logout.mockImplementation(async () => {
        for (const callback of callbacks) await callback(null);
      });
      mocks.save
        .mockResolvedValueOnce({ status, body: null })
        .mockResolvedValueOnce({ status: 401, body: null });
      await import("../src/scripts/account-page");
      await el("logout-button").handlers.get("click")?.();
      expect(el("signed-in").hidden).toBe(true);
      expect(el("retry-logout-button").hidden).toBe(false);
      expect(el("auth-status").textContent).toContain("Retry sign out");
      expect(el("retry-logout-button").disabled).toBe(false);
      await el("retry-logout-button").handlers.get("click")?.();
      expect(mocks.logout).toHaveBeenCalledTimes(2);
      expect(el("retry-logout-button").hidden).toBe(true);
      expect(el("auth-status").textContent).toBe("You're signed out.");
    },
  );

  it("offers a retry when logout throws", async () => {
    mocks.logout.mockRejectedValue(new Error("offline"));
    await import("../src/scripts/account-page");
    await el("logout-button").handlers.get("click")?.();
    expect(el("retry-logout-button").hidden).toBe(false);
    expect(el("retry-logout-button").disabled).toBe(false);
    expect(el("auth-status").textContent).not.toContain("Close the browser");
  });
});
