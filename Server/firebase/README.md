# Firebase

Ability Arcade uses Firebase for two things only:

- **Authentication:** email/password sign-in for Players and Caretakers, on
  the website, the headset and the companion app. The API verifies the
  Firebase ID token and issues its own session.
- **Cloud Messaging:** push notifications to the companion app. The API sends
  them with the FCM HTTP v1 API.

Everything else (players, caretakers, links, saves, sessions, tasks, notes,
profiles, avatars) lives in the API in [`Server/cloudflare/worker/`](../cloudflare/worker/),
in D1 and R2. There are no Cloud Functions.

## Projects

| Project           | What it is                                                                                           | Firestore and Storage                                 |
| ----------------- | ---------------------------------------------------------------------------------------------------- | ----------------------------------------------------- |
| `ability-foundry` | The current project: sign-in and push for the website, API, headset and companion app                | Not turned on                                         |
| `xogo-test`       | The legacy project, still used by headset and companion app builds made before the switch. Retiring. | Turned on, with these deny-all rules deployed to both |

## Security rules

[`firestore.rules`](firestore.rules) and [`storage.rules`](storage.rules) deny
every client read and write, anonymous or signed in. If Firestore or Storage
is ever turned on in `ability-foundry`, deploy its rules file straight away:
the console's "test mode" leaves it open to everyone.

In `xogo-test`, these rules mean the legacy apps can no longer read or write
their old Firestore data (linked players, tasks, profiles) or Storage files.
That is intended: the data is test data, and those features are being rebuilt
in the API. The legacy Cloud Functions use Google's admin access, which
ignores rules.

These files are the record of both projects' rules. Any change goes through a
pull request here first, with its tests, then is deployed by a maintainer:

```sh
cd firebase
npx firebase-tools deploy --only firestore:rules,storage --project <project-id>
```

The deploy fails for a product that isn't turned on in that project; deploy
only the other one (`--only firestore:rules` or `--only storage`).

Check what is live in the Firebase console (**Firestore → Rules**,
**Storage → Rules**); it should match these files exactly.

## Tests

`test/rules.test.ts` runs the real rules files in the Firestore and Storage
emulators and checks that every request is refused: anonymous, signed in, and
signed in as the owner of the document. It covers every collection and
Storage path the legacy apps used, with data already in place, so it proves
existing data can't be read, not only that nothing is there.

```sh
cd firebase
npm ci
npm test          # starts the emulators, runs the tests, stops them
npm run typecheck
```

The emulators need Java 21 or later. `.github/workflows/firebase.yml` runs
the same tests on every pull request that touches `Server/firebase/`. If a rule ever
allows access on purpose, add a test that proves exactly who gets it.

## Public config is not a secret

The Firebase web config (API key, project ID, sender ID) in
`Website/astro.config.ts` and the app config files identifies the project. It is
public by design. What protects data is these rules, and the API's own
checks.

The service-account key is a secret. It lives only in the API Worker's
secrets (`FIREBASE_SERVICE_ACCOUNT_EMAIL`,
`FIREBASE_SERVICE_ACCOUNT_PRIVATE_KEY`), never in the repo or in chat.
