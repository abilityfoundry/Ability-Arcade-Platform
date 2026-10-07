/*
  The Firebase projects keep no data in Firestore or Storage; everything lives
  in the API. These tests run the real rules files in the local emulators and
  prove every client request is refused: anonymous or signed in, reading or
  writing, including a signed-in user touching documents keyed by their own
  UID (the pattern the legacy rules allowed).
*/
import { readFileSync } from "node:fs";
import {
  assertFails,
  initializeTestEnvironment,
  type RulesTestContext,
  type RulesTestEnvironment,
} from "@firebase/rules-unit-testing";
import {
  addDoc,
  collection,
  deleteDoc,
  doc,
  getDoc,
  getDocs,
  setDoc,
  updateDoc,
} from "firebase/firestore";
import { getBytes, listAll, ref, uploadString } from "firebase/storage";
import { afterAll, beforeAll, beforeEach, describe, it } from "vitest";

const UID = "player-a";

// Every collection the legacy apps used, plus one that never existed.
const COLLECTIONS = [
  "caretaker_accounts",
  "client_accounts",
  "loginSessions",
  "notes",
  "profiles",
  "subscribeSessions",
  "subscriptions",
  "tasks",
  "users",
  "anything_else",
];

// Every Storage path the legacy apps used, plus one that never existed.
const STORAGE_PATHS = [
  `game_data/${UID}.json`,
  `avatars/${UID}.png`,
  "anything/else.txt",
];

let testEnv: RulesTestEnvironment;

beforeAll(async () => {
  testEnv = await initializeTestEnvironment({
    projectId: "demo-ability-arcade",
    firestore: { rules: readFileSync("firestore.rules", "utf8") },
    storage: { rules: readFileSync("storage.rules", "utf8") },
  });
});

afterAll(async () => {
  await testEnv.cleanup();
});

// Seed a document and a file in every location, bypassing the rules, so the
// tests prove existing data can't be read, not only that nothing is there.
beforeEach(async () => {
  await testEnv.clearFirestore();
  await testEnv.clearStorage();
  await testEnv.withSecurityRulesDisabled(async (ctx) => {
    for (const name of COLLECTIONS) {
      await setDoc(doc(ctx.firestore(), name, UID), {
        uid: UID,
        email: "a@example.com",
      });
    }
    for (const path of STORAGE_PATHS) {
      await uploadString(ref(ctx.storage(), path), "{}");
    }
  });
});

const clients: [string, () => RulesTestContext][] = [
  ["an anonymous visitor", () => testEnv.unauthenticatedContext()],
  ["a signed-in user", () => testEnv.authenticatedContext("someone-else")],
  ["the document's own user", () => testEnv.authenticatedContext(UID)],
];

describe.each(clients)("Firestore refuses %s", (_label, context) => {
  it.each(COLLECTIONS)(
    "%s: read, list, create, update, delete",
    async (name) => {
      const db = context().firestore();
      const own = doc(db, name, UID);
      await assertFails(getDoc(own));
      await assertFails(getDocs(collection(db, name)));
      await assertFails(addDoc(collection(db, name), { uid: UID }));
      await assertFails(setDoc(doc(db, name, "new"), { uid: UID }));
      await assertFails(updateDoc(own, { email: "b@example.com" }));
      await assertFails(deleteDoc(own));
    },
  );
});

describe.each(clients)("Storage refuses %s", (_label, context) => {
  it.each(STORAGE_PATHS)("%s: read and write", async (path) => {
    const storage = context().storage();
    await assertFails(getBytes(ref(storage, path)));
    await assertFails(uploadString(ref(storage, path), "{}"));
  });

  it("listing", async () => {
    await assertFails(listAll(ref(context().storage(), "game_data")));
  });
});
