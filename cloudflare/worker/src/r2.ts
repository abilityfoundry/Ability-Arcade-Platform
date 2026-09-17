import { SAVE_MAX_BYTES, type Env } from "./constants";
import { ValidationError, validatePlayerSave, type ValidatedPlayerSave } from "./validate";

export interface StoredSave {
  save: ValidatedPlayerSave;
  json: string;
  etag: string;
  updatedAt: string;
}

export function saveObjectKey(playerId: string): string {
  return `players/${playerId}/save.json`;
}

export async function getSave(env: Env, playerId: string): Promise<StoredSave | null> {
  const object = await env.SAVES.get(saveObjectKey(playerId));
  if (!object) return null;
  const text = await object.text();
  const save = validatePlayerSave(JSON.parse(text));
  return {
    save,
    json: text,
    etag: object.etag,
    updatedAt: save.updatedAt,
  };
}

export interface SaveWriteResult {
  status: "created" | "updated" | "conflict";
  save?: Record<string, unknown>;
  etag?: string;
  serverSave?: Record<string, unknown>;
  serverUpdatedAt?: string;
}

export async function putSave(
  env: Env,
  playerId: string,
  incoming: ValidatedPlayerSave
): Promise<SaveWriteResult> {
  incoming.canonical.playerId = playerId;
  incoming.playerId = playerId;
  const storedJson = JSON.stringify(incoming.canonical);
  if (new TextEncoder().encode(storedJson).length > SAVE_MAX_BYTES) {
    throw new ValidationError(`PlayerSave exceeds ${SAVE_MAX_BYTES} bytes.`);
  }

  const existing = await getSave(env, playerId);
  if (existing) {
    const incomingMs = Date.parse(incoming.updatedAt);
    const serverMs = Date.parse(existing.save.updatedAt);
    if (Number.isNaN(incomingMs) || incomingMs < serverMs) {
      return {
        status: "conflict",
        serverSave: existing.save.canonical,
        serverUpdatedAt: existing.save.updatedAt,
        etag: existing.etag,
      };
    }
    if (incomingMs === serverMs) {
      const same = JSON.stringify(existing.save.canonical) === storedJson;
      if (!same) {
        return {
          status: "conflict",
          serverSave: existing.save.canonical,
          serverUpdatedAt: existing.save.updatedAt,
          etag: existing.etag,
        };
      }
      return {
        status: "updated",
        save: incoming.canonical,
        etag: existing.etag,
      };
    }
  }

  await env.SAVES.put(saveObjectKey(playerId), storedJson, {
    httpMetadata: { contentType: "application/json" },
  });
  const written = await env.SAVES.get(saveObjectKey(playerId));
  return {
    status: existing ? "updated" : "created",
    save: incoming.canonical,
    etag: written?.etag,
  };
}
