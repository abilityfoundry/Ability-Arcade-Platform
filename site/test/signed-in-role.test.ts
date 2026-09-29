/*
  The signed-in hint (src/config/signed-in-role.ts): per-role flags, the
  header's role, and the check signed-in pages run before first paint. The
  same behavior in a real browser is in test/a11y/header.spec.ts.
*/
import { beforeEach, describe, expect, it } from "vitest";
import { signInGateFor } from "../src/config/navigation";
import {
  forgetSignedInRole,
  readSignedInRole,
  rememberSignedInRole,
  SIGNED_IN_ROLE_ATTRIBUTE,
  signedInFlagKey,
  signInGateScript,
} from "../src/config/signed-in-role";

/** A Map-backed localStorage and a <html> with attributes, on globalThis. */
function fakeBrowser() {
  const store = new Map<string, string>();
  const attributes = new Map<string, string>();
  Object.assign(globalThis, {
    localStorage: {
      getItem: (key: string) => store.get(key) ?? null,
      setItem: (key: string, value: string) => store.set(key, value),
      removeItem: (key: string) => store.delete(key),
    },
    document: {
      documentElement: {
        setAttribute: (name: string, value: string) =>
          attributes.set(name, value),
        removeAttribute: (name: string) => attributes.delete(name),
      },
    },
  });
  return { store, attributes };
}

describe("remember and forget", () => {
  let browser: ReturnType<typeof fakeBrowser>;
  beforeEach(() => {
    browser = fakeBrowser();
  });

  it("flags the role and shows it in the header", () => {
    rememberSignedInRole("player");
    expect(browser.store.get(signedInFlagKey("player"))).toBe("1");
    expect(readSignedInRole()).toBe("player");
    expect(browser.attributes.get(SIGNED_IN_ROLE_ATTRIBUTE)).toBe("player");
  });

  it("keeps a second role signed in when one signs out", () => {
    rememberSignedInRole("player");
    rememberSignedInRole("caretaker");
    forgetSignedInRole("caretaker");
    expect(browser.store.get(signedInFlagKey("player"))).toBe("1");
    expect(browser.store.has(signedInFlagKey("caretaker"))).toBe(false);
    expect(readSignedInRole()).toBe("player");
    expect(browser.attributes.get(SIGNED_IN_ROLE_ATTRIBUTE)).toBe("player");
  });

  it("shows signed out once the last role signs out", () => {
    rememberSignedInRole("player");
    forgetSignedInRole("player");
    expect(readSignedInRole()).toBeNull();
    expect(browser.attributes.has(SIGNED_IN_ROLE_ATTRIBUTE)).toBe(false);
  });

  it("leaves the header's role alone when a different role signs out", () => {
    rememberSignedInRole("caretaker");
    forgetSignedInRole("player");
    expect(readSignedInRole()).toBe("caretaker");
  });
});

describe("signInGateFor", () => {
  it("sends each signed-in page to its role's sign-in page and back", () => {
    expect(signInGateFor("/play")).toEqual({
      role: "player",
      signInHref: "/account?next=play",
    });
    expect(signInGateFor("/caretaker-players")).toEqual({
      role: "caretaker",
      signInHref: "/caretaker-account?next=caretaker-players",
    });
  });

  it("leaves public pages alone", () => {
    for (const route of ["/", "/games", "/account", "/sign-in"]) {
      expect(signInGateFor(route)).toBeUndefined();
    }
  });
});

describe("signInGateScript", () => {
  function run(stored: Record<string, string>, { throws = false } = {}) {
    let replacedWith: string | undefined;
    const style: Record<string, string> = {};
    new Function(
      "localStorage",
      "document",
      "location",
      signInGateScript("player", "/account?next=play"),
    )(
      {
        getItem: (key: string) => {
          if (throws) throw new Error("blocked");
          return stored[key] ?? null;
        },
      },
      { documentElement: { style } },
      { replace: (href: string) => (replacedWith = href) },
    );
    return { replacedWith, hidden: style.visibility === "hidden" };
  }

  it("hides the page and goes to sign in when the role isn't signed in", () => {
    expect(run({})).toEqual({
      replacedWith: "/account?next=play",
      hidden: true,
    });
  });

  it("goes to sign in when only another role is signed in", () => {
    expect(run({ [signedInFlagKey("caretaker")]: "1" }).replacedWith).toBe(
      "/account?next=play",
    );
  });

  it("lets the page draw when the role is signed in", () => {
    expect(run({ [signedInFlagKey("player")]: "1" })).toEqual({
      replacedWith: undefined,
      hidden: false,
    });
  });

  it("leaves the decision to the page when storage is blocked", () => {
    expect(run({}, { throws: true })).toEqual({
      replacedWith: undefined,
      hidden: false,
    });
  });
});
