#!/usr/bin/env node
/*
  Downloads the AAC board pictures that aren't in git.

  The boards in Unity/Assets/StreamingAssets/OpenBoardPackages are OpenBoard
  (.obf) exports from CoughDrop. Every picture a board uses is listed in its
  "images" with the address it was published at ("url") and where the export
  put it ("path"). The repository ignores *.png, so most pictures are not in
  git; this script puts each missing one in place from that address.

  The headset build (OBFileListBuilder's pre-build step) and the website build
  (Website/src/integrations/aac-boards.ts) both run this script, so every
  build gets the pictures the same way. Pictures already on disk are left
  alone, so it does nothing once they are all there.

  Exits with 1 if any picture could not be downloaded.

  Usage: node Unity/Tools/fetch-aac-board-images.mjs [packages folder]
*/
import { existsSync } from "node:fs";
import { mkdir, readdir, readFile, rename, writeFile } from "node:fs/promises";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

// Another folder can be given, for trying the script on a copy.
const PACKAGES_DIR = process.argv[2]
	? join(process.argv[2], "/")
	: fileURLToPath(
			new URL("../Assets/StreamingAssets/OpenBoardPackages/", import.meta.url),
		);
const PARALLEL = 8;
const ATTEMPTS = 3;

/** Every picture the boards use that isn't on disk: [{ file, url }]. */
async function missingImages() {
	const missing = new Map();
	const entries = await readdir(PACKAGES_DIR, { withFileTypes: true });
	for (const entry of entries) {
		if (!entry.isDirectory()) continue;
		const folder = join(PACKAGES_DIR, entry.name);
		for (const name of await readdir(folder)) {
			if (!name.endsWith(".obf")) continue;
			const board = JSON.parse(await readFile(join(folder, name), "utf8"));
			for (const image of board.images ?? []) {
				if (!image.path || !image.url) continue;
				const file = join(folder, image.path);
				if (!file.startsWith(folder) || existsSync(file)) continue;
				missing.set(file, image.url);
			}
		}
	}
	return [...missing].map(([file, url]) => ({ file, url }));
}

async function download({ file, url }) {
	// Some addresses have spaces in them ("apple juice.png").
	const address = encodeURI(decodeURI(url));
	let lastError;
	for (let attempt = 1; attempt <= ATTEMPTS; attempt++) {
		try {
			const response = await fetch(address);
			if (!response.ok) throw new Error(`HTTP ${response.status}`);
			const bytes = Buffer.from(await response.arrayBuffer());
			if (bytes.length === 0) throw new Error("empty response");
			await mkdir(dirname(file), { recursive: true });
			// Written whole, then moved into place, so an interrupted run
			// never leaves half a picture behind.
			const partial = `${file}.part`;
			await writeFile(partial, bytes);
			await rename(partial, file);
			return;
		} catch (error) {
			lastError = error;
		}
	}
	throw new Error(`${url}: ${lastError?.message ?? lastError}`);
}

const queue = await missingImages();
if (queue.length === 0) {
	console.log("AAC board pictures: all present.");
	process.exit(0);
}

console.log(`AAC board pictures: downloading ${queue.length}...`);
const failures = [];
let done = 0;
await Promise.all(
	Array.from({ length: PARALLEL }, async () => {
		for (let item = queue.shift(); item; item = queue.shift()) {
			try {
				await download(item);
			} catch (error) {
				failures.push(error.message);
			}
			done++;
		}
	}),
);

if (failures.length > 0) {
	console.error(
		`AAC board pictures: ${failures.length} of ${done} could not be downloaded:\n  ${failures.join("\n  ")}`,
	);
	process.exit(1);
}
console.log(`AAC board pictures: downloaded ${done}.`);
