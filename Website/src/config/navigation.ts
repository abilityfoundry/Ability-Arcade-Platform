/*
  The site header's links, and which part of the site each page belongs to.

  The header has two parts:
    - Primary links: the same on every page, in the same order (WCAG 3.2.3
      Consistent Navigation). Never vary them by page or by who is signed in.
    - Account links: depend on who is signed in, never on which page is open.
      Signed out, it's one "Sign in" link; signed in, it's that role's pages.

  Pure data and functions only, so test/navigation.test.ts can check them
  without a build.
*/
import { APP_ROUTES, type AppRoute } from "./routes";

export type Role = "player" | "caretaker";

/** Who the header's account links are for. */
export type AccountState = Role | "signed-out";

export interface NavLink {
  href: string;
  label: string;
}

export const PRIMARY_LINKS: readonly NavLink[] = [
  { href: "/games", label: "Games" },
  { href: "/play", label: "Play" },
];

export const ACCOUNT_LINKS: Record<AccountState, readonly NavLink[]> = {
  "signed-out": [{ href: "/sign-in", label: "Sign in" }],
  player: [
    { href: "/dashboard", label: "Your progress" },
    { href: "/send-request", label: "Send a request" },
    { href: "/account", label: "Account" },
  ],
  caretaker: [
    { href: "/caretaker-dashboard", label: "Dashboard" },
    { href: "/caretaker-players", label: "Your players" },
    { href: "/caretaker-account", label: "Account" },
  ],
};

/** Each role's sign-in page, which is also where that role signs out. */
export const SIGN_IN_ROUTES: Record<Role, string> = {
  player: "/account",
  caretaker: "/caretaker-account",
};

/** Every signed-in page belongs to exactly one role. */
export const APP_ROUTE_ROLES: Record<AppRoute, Role> = {
  "/play": "player",
  "/dashboard": "player",
  "/send-request": "player",
  "/caretaker-dashboard": "caretaker",
  "/caretaker-players": "caretaker",
};

/** The role whose part of the site a page is in, if any. */
export function roleForRoute(route: string): Role | undefined {
  if ((APP_ROUTES as readonly string[]).includes(route)) {
    return APP_ROUTE_ROLES[route as AppRoute];
  }
  return (Object.keys(SIGN_IN_ROUTES) as Role[]).find(
    (role) => SIGN_IN_ROUTES[role] === route,
  );
}

/**
 * How an account link marks the page being shown: "page" for the page itself,
 * "true" for "Sign in" on either role's sign-in page, which is part of the
 * sign-in section without being the /sign-in page.
 */
export function accountLinkCurrent(
  link: NavLink,
  route: string,
): "page" | "true" | undefined {
  if (link.href === route) return "page";
  const isSignInPage = Object.values(SIGN_IN_ROUTES).includes(route);
  return link.href === "/sign-in" && isSignInPage ? "true" : undefined;
}

/**
 * For a signed-in page: the role it needs, and where to send a visitor who
 * isn't signed in as that role (its sign-in page, with `next` to come back).
 * Undefined for every other page.
 */
export function signInGateFor(
  route: string,
): { role: Role; signInHref: string } | undefined {
  if (!(APP_ROUTES as readonly string[]).includes(route)) return undefined;
  const role = APP_ROUTE_ROLES[route as AppRoute];
  return {
    role,
    signInHref: `${SIGN_IN_ROUTES[role]}?next=${route.slice(1)}`,
  };
}
