/** Single Worker API base. Override only here. */
export const WORKER_API_BASE_URL = "https://xogo-api.xogo-rehab.workers.dev";

/**
 * Firebase Web config for project xogo-test.
 * Client apiKey is the same key already present in Unity google-services.
 * There is no dedicated Firebase Web app id in-repo; Auth works with projectId + apiKey.
 */
export const FIREBASE_CONFIG = {
  apiKey: "AIzaSyCOWh-yf93qa3LcsfmUGbRVeaWQ2ThyTqg",
  authDomain: "xogo-test.firebaseapp.com",
  projectId: "xogo-test",
  storageBucket: "xogo-test.firebasestorage.app",
  messagingSenderId: "1035672669052",
};

export function workerUrl(path) {
  const base = WORKER_API_BASE_URL.replace(/\/+$/, "");
  const suffix = path.startsWith("/") ? path : `/${path}`;
  return `${base}${suffix}`;
}
