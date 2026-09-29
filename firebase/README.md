# Firebase

Ability Arcade uses Firebase for two things only:

- **Authentication:** email/password sign-in for Players and Caretakers, on
  the website, the headset and the companion app. The API verifies the
  Firebase ID token and issues its own session.
- **Cloud Messaging:** push notifications to the companion app. The API sends
  them with the FCM HTTP v1 API.

Everything else (players, caretakers, links, saves, sessions, tasks, notes,
profiles, avatars) lives in the API in [`cloudflare/worker/`](../cloudflare/worker/),
in D1 and R2. There are no Cloud Functions.

## Security rules

[`firestore.rules`](firestore.rules) and [`storage.rules`](storage.rules) deny
every client read and write. Firestore and Storage aren't turned on in the
project. If either is ever turned on, deploy its rules file straight away:
the console's "test mode" leaves it open to everyone.

These files are the record of the project's rules. Any change goes through a
pull request here first, then is deployed:

```sh
cd firebase
npx firebase-tools deploy --only firestore:rules --project <project-id>
npx firebase-tools deploy --only storage --project <project-id>
```

Each command fails if that product isn't turned on, which is expected.

Check what is live with the Firebase console (**Firestore → Rules**,
**Storage → Rules**); it should match these files exactly.

## Public config is not a secret

The Firebase web config (API key, project ID, sender ID) in
`site/astro.config.ts` and the app config files identifies the project. It is
public by design. What protects data is these rules, and the API's own
checks.

The service-account key is a secret. It lives only in the API Worker's
secrets (`FIREBASE_SERVICE_ACCOUNT_EMAIL`,
`FIREBASE_SERVICE_ACCOUNT_PRIVATE_KEY`), never in the repo or in chat.
