import {
  PUBLIC_FIREBASE_API_KEY,
  PUBLIC_FIREBASE_MESSAGING_SENDER_ID,
  PUBLIC_FIREBASE_PROJECT_ID,
} from "astro:env/client";
import type { FirebaseOptions } from "firebase/app";

/**
 * The API is served from this same origin: the site Worker forwards /v1/* to
 * the API Worker (src/pages/v1/[...path].ts), so session cookies are first-party.
 */
export const API_DISPLAY_URL = `${window.location.origin}/v1`;

/**
 * Firebase Web config. Client apiKey is the same key already present in Unity
 * google-services. Auth works with projectId + apiKey; values come from
 * astro.config.ts (overridable per environment at build time).
 */
export const FIREBASE_CONFIG: FirebaseOptions = {
  apiKey: PUBLIC_FIREBASE_API_KEY,
  authDomain: `${PUBLIC_FIREBASE_PROJECT_ID}.firebaseapp.com`,
  projectId: PUBLIC_FIREBASE_PROJECT_ID,
  storageBucket: `${PUBLIC_FIREBASE_PROJECT_ID}.firebasestorage.app`,
  messagingSenderId: PUBLIC_FIREBASE_MESSAGING_SENDER_ID,
};

export function workerUrl(path: string): string {
  return path.startsWith("/") ? path : `/${path}`;
}
