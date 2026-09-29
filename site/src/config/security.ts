/*
  Security headers for every response, and the site's security.txt.

  The headers reach responses two ways, both from SECURITY_HEADERS:
    - files served as they are (pages, images, scripts): a `/*` rule appended
      to _headers at build time by src/integrations/security-files.ts;
    - responses the Worker makes (the 404 page, the /v1 proxy):
      src/middleware.ts.

  A full Content-Security-Policy (which scripts, styles and connections are
  allowed) is deliberately not here yet. It has to allow for the inline theme
  and header scripts, Firebase sign-in and the Unity game, and a mistake
  breaks sign-in or play, so it needs a trial on staging first.

  No imports: scripts/smoke-test.ts runs this file in Node directly.
*/

export const SECURITY_HEADERS: Readonly<Record<string, string>> = {
  // HTTPS only, for a year, on this domain and its subdomains (staging).
  "Strict-Transport-Security": "max-age=31536000; includeSubDomains",
  // Files are only ever treated as the type the server says they are.
  "X-Content-Type-Options": "nosniff",
  // Other sites see only "abilityarcade.com", never the page or its query.
  "Referrer-Policy": "strict-origin-when-cross-origin",
  // Only this site may embed its pages: /play embeds /game/. Stops another
  // site framing a page to trick someone into clicking on it.
  "Content-Security-Policy": "frame-ancestors 'self'",
  /*
    Turns off browser features the site never uses. Gamepad is deliberately
    left alone: some adaptive switches reach the computer as a game
    controller, and the game has to be able to read them.
  */
  "Permissions-Policy":
    "camera=(), microphone=(), geolocation=(), payment=(), browsing-topics=()",
};

export const SECURITY_CONTACT = "mailto:info@abilityfoundry.org";

/** How long a published security.txt stays valid. RFC 9116 asks for under a year. */
export const SECURITY_TXT_DAYS = 360;

/**
 * /.well-known/security.txt (RFC 9116): where to report a security problem.
 * Written at build time, so every deploy renews its expiry date.
 */
export function securityTxt(
  now: Date,
  { canonical }: { canonical?: string } = {},
): string {
  const expires = new Date(now.getTime() + SECURITY_TXT_DAYS * 86_400_000);
  return [
    `Contact: ${SECURITY_CONTACT}`,
    `Expires: ${expires.toISOString().replace(/\.\d{3}Z$/, "Z")}`,
    "Preferred-Languages: en",
    ...(canonical ? [`Canonical: ${canonical}`] : []),
    "",
  ].join("\n");
}

/** A Cloudflare _headers rule applying `headers` to `path`. */
export function headersRule(
  path: string,
  headers: Readonly<Record<string, string>>,
): string {
  const lines = Object.entries(headers).map(
    ([name, value]) => `  ${name}: ${value}`,
  );
  return `${path}\n${lines.join("\n")}\n`;
}
