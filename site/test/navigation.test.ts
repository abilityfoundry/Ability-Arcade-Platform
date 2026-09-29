/*
  The header's links and the before-paint script that picks the account links.
  The browser behavior (what shows when, and live updates) is checked in
  test/a11y/header.spec.ts.
*/
import { describe, expect, it } from "vitest";
import {
  ACCOUNT_LINKS,
  accountLinkCurrent,
  APP_ROUTE_ROLES,
  PRIMARY_LINKS,
  roleForRoute,
  signedInRoleForRoute,
  type Role,
} from "../src/config/navigation";
import {
  APP_ROUTES,
  PUBLIC_ROUTES,
  SEPARATELY_AUDITED_ROUTES,
} from "../src/config/routes";
import {
  SIGNED_IN_ROLE_ATTRIBUTE,
  SIGNED_IN_ROLE_INIT_SCRIPT,
  SIGNED_IN_ROLE_KEY,
} from "../src/config/signed-in-role";

const pages = new Set<string>([
  ...PUBLIC_ROUTES,
  ...APP_ROUTES,
  ...SEPARATELY_AUDITED_ROUTES,
]);

describe("header links", () => {
  it("point only at pages that exist", () => {
    const hrefs = [
      ...PRIMARY_LINKS,
      ...Object.values(ACCOUNT_LINKS).flat(),
    ].map((link) => link.href);
    expect(hrefs.filter((href) => !pages.has(href))).toEqual([]);
  });

  it("give each role only its own pages", () => {
    for (const role of ["player", "caretaker"] as Role[]) {
      for (const link of ACCOUNT_LINKS[role]) {
        expect(roleForRoute(link.href), link.href).toBe(role);
      }
    }
  });

  it("assign every signed-in page to a role", () => {
    expect(Object.keys(APP_ROUTE_ROLES).sort()).toEqual([...APP_ROUTES].sort());
  });
});

describe("signedInRoleForRoute", () => {
  it("is known only on signed-in pages", () => {
    expect(signedInRoleForRoute("/dashboard")).toBe("player");
    expect(signedInRoleForRoute("/caretaker-players")).toBe("caretaker");
    expect(signedInRoleForRoute("/account")).toBeUndefined();
    expect(signedInRoleForRoute("/games")).toBeUndefined();
  });
});

describe("accountLinkCurrent", () => {
  const signIn = { href: "/sign-in", label: "Sign in" };

  it("marks the page itself", () => {
    expect(accountLinkCurrent(signIn, "/sign-in")).toBe("page");
    expect(
      accountLinkCurrent({ href: "/account", label: "Account" }, "/account"),
    ).toBe("page");
  });

  it("marks Sign in as the current section on either sign-in page", () => {
    expect(accountLinkCurrent(signIn, "/account")).toBe("true");
    expect(accountLinkCurrent(signIn, "/caretaker-account")).toBe("true");
  });

  it("marks nothing elsewhere", () => {
    expect(accountLinkCurrent(signIn, "/games")).toBeUndefined();
  });
});

describe("SIGNED_IN_ROLE_INIT_SCRIPT", () => {
  function run(stored: string | null, { throws = false } = {}) {
    const attributes = new Map<string, string>();
    const localStorage = {
      getItem(key: string) {
        if (throws) throw new Error("blocked");
        return key === SIGNED_IN_ROLE_KEY ? stored : null;
      },
    };
    const document = {
      documentElement: {
        setAttribute: (name: string, value: string) =>
          attributes.set(name, value),
      },
    };
    new Function("localStorage", "document", SIGNED_IN_ROLE_INIT_SCRIPT)(
      localStorage,
      document,
    );
    return attributes.get(SIGNED_IN_ROLE_ATTRIBUTE);
  }

  it("applies a stored role", () => {
    expect(run("player")).toBe("player");
    expect(run("caretaker")).toBe("caretaker");
  });

  it("ignores anything else", () => {
    expect(run(null)).toBeUndefined();
    expect(run("admin")).toBeUndefined();
  });

  it("survives blocked storage", () => {
    expect(run("player", { throws: true })).toBeUndefined();
  });
});
