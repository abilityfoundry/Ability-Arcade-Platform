# Ability Arcade

**Empowering Accessible Play. Building Inclusive Realities.**

Ability Arcade is Ability Foundry's open-source game platform for players
with limited mobility. Every experience is playable with **one or two
buttons** — no reaching, no precise pointing, no simultaneous inputs.

**"Xogo" is the legacy internal codename.** The product is Ability Arcade —
the site, the WebGL build, and all in-game copy say so. "Xogo" survives only
as codebase identifiers that aren't worth renaming wholesale: `XogoGameId`,
`XogoCopy`, `XogoShell`, `XogoPlatform`, the `Xogo` Localization string table
asset and the `Assets/_Flat/WebGLTemplates/Xogo/` template folder. Treat that
as an intentional, known split — don't rename these as a side effect of
unrelated work.

The Cloudflare resources are named `ability-foundry` (the
`ability-foundry-api` Worker, its D1 database and R2 buckets). They are listed
in [`Server/cloudflare/worker/README.md`](Server/cloudflare/worker/README.md).

## Repository layout

| Folder     | What it is                                                                |
| ---------- | ------------------------------------------------------------------------- |
| `Unity/`   | The Unity project (`Assets`, `Packages`, `ProjectSettings`), its `Tools/` and `docs/`. Open this folder in Unity Hub. |
| `Website/` | The Astro site at abilityarcade.com                                       |
| `Server/`  | The API Worker and R2 rules (`cloudflare/`) and the Firebase rules (`firebase/`) |
| `Brand/`   | Logo source files                                                         |

The Unity project is **one project, two shells**:

| Shell                | Folder            | Ships as                                          |
| -------------------- | ----------------- | ------------------------------------------------- |
| **VR / Quest**       | `Unity/Assets/_VR/`     | Headset build                                     |
| **2D Web / desktop** | `Unity/Assets/_Flat/`   | WebGL (the website's `/play` page) and standalone |
| **Shared**           | `Unity/Assets/_Shared/` | Both — copy, calibration, Monster Mash art        |

This README is the map. Per-system notes live under [`Unity/docs/`](Unity/docs/).

---

## The constraint

The player supplies their own switch and their own timing, and the game adapts
to both. That is the architecture, not a feature module.

**`SingleButtonLite` is the bar** — one control, no sustained press, double-tap
to confirm. If a feature cannot be driven in that mode, it is not done.

The four modes, the hold/tap measurement, and which script is allowed to read
devices: [`docs/README-Input.md`](Unity/docs/README-Input.md).

---

## Games

| Game               | VR  | 2D Web     |
| ------------------ | --- | ---------- |
| **Monster Mash**   | yes | yes        |
| **Music Café**     | yes | yes        |
| **Cloudy Garden**  | yes | not ported |
| **Endless Runner** | yes | not ported |
| **World Tour**     | yes | not ported |

How a session starts, and which scenes to tick in Build Settings:
[`docs/README-Platform.md`](Unity/docs/README-Platform.md).

---

## Requirements

- **Unity 2022.3.62f2**
- Built-in Render Pipeline (URP is installed as a vendor dependency, not active)
- Input System `1.7.0`

VR also needs XR Interaction Toolkit / OpenXR. 2D Web needs Localization +
Addressables (Unity Localization's dependency). Details in the platform doc.

```bash
gh repo clone abilityfoundry/Xogo-Game-Platform
```

- **VR:** open `Assets/_VR/Scenes/LoadingScene.unity`
- **2D:** open `Assets/_Flat/Scenes/Calibration Flat.unity`

---

## Website

`Website/` is the public website at abilityarcade.com: an Astro site on
Cloudflare Workers with the games list, the 2D WebGL player, and Player and
Caretaker pages. Auth goes through Firebase → Worker session cookies
(`xogo_session` / `xogo_caretaker_session`); saves and analytics live on
D1/R2 via the API Worker.

[`Website/README.md`](Website/README.md) · [`Website/documentation/`](Website/documentation/README.md) · [`docs/README-Hosting.md`](Unity/docs/README-Hosting.md) (the WebGL build)

---

## Accounts, roles and identity

Every person has one **account** in the API's D1 database, with a random
internal ID and exactly one **role**: **Player** (someone who plays) or
**Caretaker** (someone who supports Players). The role is chosen once at
sign-up and never changes; someone who is both uses two accounts.

- **Firebase knows who you are; the API knows what you are.** Firebase
  Authentication checks the password (or Google, or Apple) and issues a
  short-lived ID token, signed by Google, naming the Firebase UID. The API
  verifies that signature and looks the UID up in `account_identities` to
  find the account and its role. Firebase is never told the role.
- **Internal IDs everywhere.** Saves (R2), sessions, gameplay events and
  Caretaker links all use the account ID. The Firebase UID is stored only in
  `account_identities`, which allows several sign-in identities per account,
  so a future change of sign-in system adds identities and rewrites no data.
- **The database enforces one role.** An identity belongs to one account
  (primary key), and a `players` or `caretakers` row can only point at an
  account of its own role (composite foreign key). See
  `Server/cloudflare/worker/migrations/0006_accounts.sql`.
- **Only sign-up creates an account.** `POST /v1/accounts` takes the chosen
  role and a Firebase ID token with a verified email. Every other request
  looks the account up and never creates one: no account is
  `403 account_required`, the other role is `409 role_conflict`.
- **Sessions carry the role.** The website exchanges the ID token for a
  session cookie (`xogo_session` for Players, `xogo_caretaker_session` for
  Caretakers). The role is signed into the cookie, and every request checks
  the account still exists with that role.
- **Clients never choose an ID.** A `playerId` sent in a save, session or
  event must be the caller's own account ID (`assertSamePlayer`).

**Caretakers and Players link by request.** A Caretaker asks by the Player's
email; the API finds the Firebase user by email (Firebase Admin,
`firebaseAdmin.ts`), and only a Player account with a verified email can be
asked. Every "not found" case returns the same message, so the endpoint can't
reveal which emails have accounts. The Player approves or rejects on their
dashboard; approval creates the link, and either side can remove it.

Website pages: `sign-up.astro`, `player-sign-up.astro` and
`caretaker-sign-up.astro` (sign-up, with email verification);
`account.astro` and `caretaker-account.astro` (sign-in, and each account's
Headsets); `link.astro`, `player-link.astro` and `caretaker-link.astro`
(linking a headset by its code); `dashboard.astro`,
`caretaker-dashboard.astro`, `caretaker-players.astro`, all in
`Website/src/pages/`. Player and Caretaker sign-in stay in separate
modules (`Website/src/scripts/auth.ts`, `caretaker-auth.ts`) so they never share
one browser session.

**VR:** `CloudSyncHost.ResolveVrIdentity()` resolves the account after login
completes (`PersistenceBootstrap`'s one-shot `Configure()` usually runs
_before_ login) and loads the Player's save in the same request, so a
returning Player's local save isn't overwritten with a blank one.
`CloudSyncHost.ClearVrIdentity()` must run on sign-out before another account
signs in, or the next account inherits the previous one's ID.

Headsets and the companion app: [`docs/README-Devices.md`](Unity/docs/README-Devices.md).
API details: [`Server/cloudflare/worker/README.md`](Server/cloudflare/worker/README.md) and
[`Website/documentation/README-API.md`](Website/documentation/README-API.md).

## The legacy `xogo-test` Firebase project

Headset and companion app builds made before the switch to the
`ability-foundry` Firebase project still use `xogo-test`. It stays up, locked
down, until those builds are retired:

- **Cloud Function `generateCustomToken` is turned off.** Its authentication
  check was commented out, so it minted a sign-in token for any `userId`
  anyone supplied. Nobody may call it now (the public invoker permission is
  removed), so player switching on those builds no longer works.
- **Firestore and Storage deny every client request.** They used to allow
  anyone to read and write everything. They now run the deny-all rules in
  [`firebase/`](Server/firebase/README.md), which are tested there.
- **The legacy email keys (Mailgun, SendGrid) are revoked**, so the legacy
  functions no longer send email.

The current project has no Cloud Functions, Firestore or Storage; player
switching becomes an API call the API authorizes.

`savedAccounts.json` on the headset is client-side state and is never a
security boundary.

---

## Documentation

| Doc                                                            | What it covers                                                         |
| -------------------------------------------------------------- | ---------------------------------------------------------------------- |
| [`docs/README-Accessibility.md`](Unity/docs/README-Accessibility.md) | The ship bar. **Read before adding UI or touching input.**             |
| [`docs/README-Input.md`](Unity/docs/README-Input.md)                 | Calibration, four modes, glyphs, who may read devices                  |
| [`docs/README-Platform.md`](Unity/docs/README-Platform.md)           | `_VR` / `_Flat` / `_Shared`, Build Settings, how to run                |
| [`docs/README-Localization.md`](Unity/docs/README-Localization.md)   | Five-language catalog, language cycling, CJK                           |
| [`docs/README-Games.md`](Unity/docs/README-Games.md)                 | What each title does, input mode, port status                          |
| [`docs/README-Hosting.md`](Unity/docs/README-Hosting.md)             | The WebGL build for the website, compression                           |
| [`docs/README-Devices.md`](Unity/docs/README-Devices.md)             | Signing in on the website, headset and companion app; pairing headsets |
| [`Website/documentation/`](Website/documentation/README.md)          | The website: accessibility, style, testing, hosting                    |
| [`Server/cloudflare/worker/README.md`](Server/cloudflare/worker/README.md)   | The API: Cloudflare resources, setup, endpoints                        |
| [`firebase/README.md`](Server/firebase/README.md)                     | What Firebase is used for, security rules and their tests              |

`Unity/Tools/a11y_contrast.py` audits fill/ink pairs. Run it rather than quoting a
ratio from memory.

---

## Contributing

Accessibility is the product, not a checklist. Drive your change with a single
button and no sustained press, navigate onto every control instead of clicking
it, and leave the narrator on while you do.

---

## Acknowledgments

Made possible by generous support from
[Mitsubishi Electric America Foundation](https://www.meaf.org/).

---

**Ability Foundry**

> Building technology for a more inclusive future.
