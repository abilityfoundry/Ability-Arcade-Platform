/*
  Security headers and security.txt (src/config/security.ts). The headers on
  real responses are checked after each deploy by scripts/smoke-test.ts.
*/
import { describe, expect, it } from "vitest";
import {
  headersRule,
  SECURITY_HEADERS,
  SECURITY_TXT_DAYS,
  securityTxt,
} from "../src/config/security";
import { siteHeaders } from "../src/config/site-env";

describe("security headers", () => {
  it("let only this site embed its pages, so /play can embed /game/", () => {
    expect(SECURITY_HEADERS["Content-Security-Policy"]).toBe(
      "frame-ancestors 'self'",
    );
  });

  it("never block gamepads, which some adaptive switches present as", () => {
    expect(SECURITY_HEADERS["Permissions-Policy"]).not.toMatch(/gamepad/);
  });

  it("go into _headers as exactly one /* rule", () => {
    // Cloudflare doesn't merge two rules for the same path: the later one
    // replaces the earlier, which once dropped staging's noindex header.
    const rule = headersRule("/*", siteHeaders("staging"));
    expect(rule.match(/^\/\*$/gm)).toHaveLength(1);
    expect(rule).toContain("  X-Robots-Tag: noindex, nofollow");
    expect(rule).toContain("  Strict-Transport-Security: max-age=31536000");
  });
});

describe("securityTxt", () => {
  const now = new Date("2026-09-28T12:00:00.123Z");

  it("gives a contact and an expiry under a year away (RFC 9116)", () => {
    const txt = securityTxt(now);
    expect(txt).toContain("Contact: mailto:info@abilityfoundry.org\n");
    const expires = /^Expires: (.+)$/m.exec(txt)?.[1];
    expect(expires).toMatch(/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z$/);
    const days = (Date.parse(expires!) - now.getTime()) / 86_400_000;
    expect(days).toBeGreaterThan(SECURITY_TXT_DAYS - 1);
    expect(days).toBeLessThan(365);
  });

  it("names its official address only when given one", () => {
    expect(securityTxt(now)).not.toContain("Canonical:");
    expect(
      securityTxt(now, {
        canonical: "https://abilityarcade.com/.well-known/security.txt",
      }),
    ).toContain(
      "Canonical: https://abilityarcade.com/.well-known/security.txt\n",
    );
  });
});
