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
in [`cloudflare/worker/README.md`](cloudflare/worker/README.md).

This repository is **one Unity project, two shells**:

| Shell                | Folder            | Ships as                                          |
| -------------------- | ----------------- | ------------------------------------------------- |
| **VR / Quest**       | `Assets/_VR/`     | Headset build                                     |
| **2D Web / desktop** | `Assets/_Flat/`   | WebGL (the website's `/play` page) and standalone |
| **Shared**           | `Assets/_Shared/` | Both — copy, calibration, Monster Mash art        |

This README is the map. Per-system notes live under [`docs/`](docs/).

---

## The constraint

The player supplies their own switch and their own timing, and the game adapts
to both. That is the architecture, not a feature module.

**`SingleButtonLite` is the bar** — one control, no sustained press, double-tap
to confirm. If a feature cannot be driven in that mode, it is not done.

The four modes, the hold/tap measurement, and which script is allowed to read
devices: [`docs/README-Input.md`](docs/README-Input.md).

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
[`docs/README-Platform.md`](docs/README-Platform.md).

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

`site/` is the public website at abilityarcade.com: an Astro site on
Cloudflare Workers with the games list, the 2D WebGL player, and Player and
Caretaker pages. Auth goes through Firebase → Worker session cookies
(`xogo_session` / `xogo_caretaker_session`); saves and analytics live on
D1/R2 via the API Worker.

[`site/README.md`](site/README.md) · [`site/documentation/`](site/documentation/README.md) · [`docs/README-Hosting.md`](docs/README-Hosting.md) (the WebGL build)

---

## Player identity: Firebase UID → internal Player ID

`players`/`sessions`/`gameplay_events` in D1 and PlayerSave objects in R2 are
keyed by an **internal player id**, not the Firebase Auth UID. The Worker
resolves (and lazily migrates) this mapping on every authenticated request:

- `cloudflare/worker/migrations/0002_auth_identities.sql` adds
  `auth_identities (provider, provider_uid) → player_id`, one stable row per
  Firebase UID.
- `cloudflare/worker/src/identity.ts`'s `resolvePlayerIdForFirebaseUid` looks
  up that mapping; on first sight of a UID it mints a new internal id, and if
  a `players` row already exists keyed by the raw Firebase UID (pre-migration
  data), it moves that row plus its `sessions`/`gameplay_events` onto the new
  id in one atomic D1 batch. The legacy R2 save object is copied to the new
  key — the old one is **never deleted**.
- Both the WebGL cookie session (`handleAuthSession`) and VR's Bearer-token
  requests (`authenticateRequest`) resolve through the same function, so the
  Worker session cookie and `AuthContext.playerId` are always the internal id
  — clients cannot choose or override it (`assertSamePlayer` still accepts a
  legacy request that sends the raw Firebase UID as `playerId`, but only if
  it resolves to the caller's own authenticated identity).
- VR-specific: `CloudSyncHost.ResolveVrIdentity()` re-resolves after login
  completes (`PersistenceBootstrap`'s one-shot `Configure()` usually runs
  _before_ login), and hydrates the player's existing save from the Worker in
  the same request — this is what stops a returning player's local,
  Firebase-UID-keyed save from looking empty and getting overwritten with a
  blank one. `CloudSyncHost.ClearVrIdentity()` must run on sign-out before
  signing in as a different account, or the next account inherits the
  previous one's resolved id.

This is a lazy, per-request migration — there is no bulk backfill job. A
`players` row stays keyed by the raw Firebase UID until that specific player
authenticates again.

## Caretaker identity and player linking

Caretakers are a **separate internal identity space from Players**, resolved
the same way: Firebase UID authenticates, the Worker mints/looks up a stable
`caretaker_id` that is never equal to the Firebase UID and never equal to a
`player_id`.

- `cloudflare/worker/migrations/0003_caretakers.sql` adds `caretakers`,
  `caretaker_auth_identities`, and `caretaker_player_bindings`.
- `0004_caretaker_player_requests.sql` adds the request/approve/reject flow;
  an approved request writes a binding row.
- `0005_display_name.sql` adds `email` / `display_name` on players and
  caretakers (lazy-filled on next login).
- `resolveCaretakerIdForFirebaseUid` mirrors the player mint-on-first-sight
  pattern. There is no legacy migration — the caretaker space is new.
- `POST /v1/caretaker/auth/session` issues `xogo_caretaker_session` (separate
  from the Player `xogo_session`). Connection requests resolve the target
  Player by email via Firebase Admin (`firebaseAdmin.ts`) without enumerating
  accounts.
- Website UI: `site/src/pages/caretaker-account.astro`,
  `caretaker-dashboard.astro`, `caretaker-players.astro` (Player and Caretaker
  Firebase Auth stay in separate modules, `site/src/scripts/auth.ts` and
  `caretaker-auth.ts`, so they do not share one browser Auth user).

Production still needs the D1 migrations applied and
`FIREBASE_SERVICE_ACCOUNT_*` secrets provisioned before Caretaker email
lookup works live. Do not treat remote apply as part of this code merge.

The older Flutter reference app (`Xogo-VR-Companion`) is left unmodified;
Ability Arcade's path is Website → Worker → D1 only.

## Known security issue: the legacy `xogo-test` Firebase project

Headsets and companion apps already installed still use the legacy Firebase
project `xogo-test`. In that project:

- The Cloud Function `generateCustomToken` has its authentication check
  commented out, so it mints a sign-in token for **any** `userId` an
  unauthenticated caller supplies. Its caller is
  `Assets/_VR/Scripts/Login/AccountManager.cs`'s account switch.
  `AccountManager.cs` already requests the token before signing out of the
  current account, so restoring the check doesn't break switching.
- The Firestore and Storage rules allow anyone to read and write everything.

The replacement removes both: the new Firebase project has no Cloud
Functions, Firestore or Storage (see [`firebase/README.md`](firebase/README.md)),
and player switching becomes an API call the API authorizes. Until every
installed client has moved, `xogo-test` stays up and must be locked down:
restore the auth check, and scope the rules to what the old clients need.
[`unity-migration.md`](unity-migration.md) and
[`companion-app-migration.md`](companion-app-migration.md) cover the client
side.

`savedAccounts.json` on the headset is client-side state and is never a
security boundary.

---

## Documentation

| Doc                                                            | What it covers                                             |
| -------------------------------------------------------------- | ---------------------------------------------------------- |
| [`docs/README-Accessibility.md`](docs/README-Accessibility.md) | The ship bar. **Read before adding UI or touching input.** |
| [`docs/README-Input.md`](docs/README-Input.md)                 | Calibration, four modes, glyphs, who may read devices      |
| [`docs/README-Platform.md`](docs/README-Platform.md)           | `_VR` / `_Flat` / `_Shared`, Build Settings, how to run    |
| [`docs/README-Localization.md`](docs/README-Localization.md)   | Five-language catalog, language cycling, CJK               |
| [`docs/README-Games.md`](docs/README-Games.md)                 | What each title does, input mode, port status              |
| [`docs/README-Hosting.md`](docs/README-Hosting.md)             | The WebGL build for the website, compression               |
| [`site/documentation/`](site/documentation/README.md)          | The website: accessibility, style, testing, hosting        |
| [`cloudflare/worker/README.md`](cloudflare/worker/README.md)   | The API: Cloudflare resources, setup, endpoints            |
| [`firebase/README.md`](firebase/README.md)                     | What Firebase is used for, security rules                  |
| [`unity-migration.md`](unity-migration.md)                     | Unity changes for the new hosting and Firebase project     |
| [`companion-app-migration.md`](companion-app-migration.md)     | Companion app changes for the new Firebase project and API |

`Tools/a11y_contrast.py` audits fill/ink pairs. Run it rather than quoting a
ratio from memory.

---

## Contributing

Accessibility is the product, not a checklist. Drive your change with a single
button and no sustained press, navigate onto every control instead of clicking
it, and leave the narrator on while you do.

---

**Ability Foundry**

> Building technology for a more inclusive future.
