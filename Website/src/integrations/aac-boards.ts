/*
  The AAC boards the headset uses, served at /aac-boards/ for the Send a
  request page. They are read from the Unity project's StreamingAssets at
  build time (and served from there by `astro dev`), so the headset and the
  website always share one copy, with no second set in this repo.

  Most board pictures aren't in git (the repository ignores *.png). Before
  serving or building, Unity/Tools/fetch-aac-board-images.mjs downloads any
  that are missing, the same script the headset build runs.

  /aac-boards/index.json lists the boards in the headset's order:
  [{ "folder": "quick-core-24", "name": "Quick Core 24", "root": "board_1_403.obf" }]
*/
import { execFile } from "node:child_process";
import { createReadStream } from "node:fs";
import { cp, readdir, readFile, stat, writeFile } from "node:fs/promises";
import { extname, join, normalize, sep } from "node:path";
import { fileURLToPath } from "node:url";
import { promisify } from "node:util";
import type { AstroIntegration, AstroIntegrationLogger } from "astro";

const AAC_BOARDS_PATH = "/aac-boards/";

const PACKAGES_DIR = fileURLToPath(
  new URL(
    "../../../Unity/Assets/StreamingAssets/OpenBoardPackages/",
    import.meta.url,
  ),
);

const FETCH_IMAGES_SCRIPT = fileURLToPath(
  new URL("../../../Unity/Tools/fetch-aac-board-images.mjs", import.meta.url),
);

/** Puts in place any board picture that isn't on disk yet. */
async function fetchBoardImages(logger: AstroIntegrationLogger) {
  const { stdout } = await promisify(execFile)(process.execPath, [
    FETCH_IMAGES_SCRIPT,
  ]);
  logger.info(stdout.trim());
}

interface AacBoardPackage {
  folder: string;
  name: string;
  root: string;
}

/** Each package folder with a manifest, by folder name like the headset's list. */
async function listPackages(
  dir = PACKAGES_DIR,
): Promise<AacBoardPackage[]> {
  const entries = await readdir(dir, { withFileTypes: true });
  const folders = entries
    .filter((e) => e.isDirectory())
    .map((e) => e.name)
    .sort();
  const packages: AacBoardPackage[] = [];
  for (const folder of folders) {
    const manifestPath = join(dir, folder, "manifest.json");
    const manifest = JSON.parse(await readFile(manifestPath, "utf8")) as {
      root: string;
    };
    const rootBoard = JSON.parse(
      await readFile(join(dir, folder, manifest.root), "utf8"),
    ) as { name: string };
    packages.push({ folder, name: rootBoard.name, root: manifest.root });
  }
  return packages;
}

const CONTENT_TYPES: Record<string, string> = {
  ".json": "application/json",
  ".obf": "application/json",
  ".png": "image/png",
  ".svg": "image/svg+xml",
  ".jpg": "image/jpeg",
  ".jpeg": "image/jpeg",
  ".gif": "image/gif",
};

export function aacBoards(): AstroIntegration {
  return {
    name: "ability-arcade:aac-boards",
    hooks: {
      "astro:server:setup": async ({ server, logger }) => {
        await fetchBoardImages(logger);
        server.middlewares.use(AAC_BOARDS_PATH, (req, res, next) => {
          void (async () => {
            const path = decodeURIComponent((req.url ?? "/").split("?")[0]);
            if (path === "/index.json") {
              res.setHeader("Content-Type", "application/json");
              res.end(JSON.stringify(await listPackages()));
              return;
            }
            const file = normalize(join(PACKAGES_DIR, path));
            if (!file.startsWith(PACKAGES_DIR) || file.endsWith(".meta")) {
              next();
              return;
            }
            const info = await stat(file).catch(() => null);
            if (!info?.isFile()) {
              next();
              return;
            }
            res.setHeader(
              "Content-Type",
              CONTENT_TYPES[extname(file)] ?? "application/octet-stream",
            );
            createReadStream(file).pipe(res);
          })().catch(next);
        });
      },
      "astro:build:start": async ({ logger }) => {
        await fetchBoardImages(logger);
      },
      "astro:build:done": async ({ dir, logger }) => {
        const out = fileURLToPath(new URL(AAC_BOARDS_PATH.slice(1), dir));
        const packages = await listPackages();
        for (const { folder } of packages) {
          await cp(join(PACKAGES_DIR, folder), join(out, folder), {
            recursive: true,
            // Unity's .meta files are editor bookkeeping, not board data.
            filter: (source) => !source.endsWith(".meta"),
          });
        }
        await writeFile(join(out, "index.json"), JSON.stringify(packages));
        logger.info(
          `Copied ${packages.length} AAC board packages to ${out.split(sep).slice(-2).join("/")}`,
        );
      },
    },
  };
}
