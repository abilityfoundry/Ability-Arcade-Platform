# Hosting — the WebGL build

The public website at abilityarcade.com is the Astro site in [`Website/`](../../Website/).
How it is built, tested and deployed is in
[`Website/documentation/README-Hosting.md`](../../Website/documentation/README-Hosting.md).

This document covers the Unity side: making the 2D WebGL build that the
website's `/play` page runs.

---

## 1. Building for `/play`

```
File → Build Settings → WebGL
```

Tick **only** the Flat scenes (see [`README-Platform.md`](./README-Platform.md)).
Player Settings `productName` is `Xogo`. Use template `PROJECT:Xogo`
(`Assets/WebGLTemplates/Xogo`; Unity only looks for templates in `Assets/WebGLTemplates/`). Do not switch it back to Default.

**Xogo → Build → WebGL to Website/public/game** does all of this and writes the
build straight into `Website/public/game/`. By hand, copy the **entire** output
folder there:

```
Website/public/game/index.html
Website/public/game/Build/             wasm, data, framework, loader
Website/public/game/TemplateData/      logo, progress bar, CSS
Website/public/game/StreamingAssets/   Addressables, if present
```

`Build/`, `TemplateData/` and `StreamingAssets/` are gitignored: they are
large binaries. The largest files (`.data`, `.framework.js`, `.wasm`) are
loaded from R2 through `remoteAssetsUrl` in the template's `index.html`, so the
website only serves the loader and template files. Those have to be present in
`Website/public/game/` when the site is deployed; without them, `/play` tells the
player the browser version isn't available.

The placeholder `Website/public/game/index.html` stays in git so `/play` never
shows a blank page.

### Staged game content

The WebGL player contains only `Calibration Flat` and `MainMenu Flat`.
Monster Mash, Music Cafe and Cloudy Garden are separate remote Addressables
groups. The first time a Player opens a game, its bundle downloads from:

```
https://assets.abilityarcade.com/Addressables/WebGL/
```

The browser cache is reused on later visits. `Xogo → Build → WebGL to
Website/public/game` configures the groups, builds their bundles into
`Unity/ServerData/WebGL/`, and then builds the smaller startup player.

Upload every file under `Unity/ServerData/WebGL/` to the matching R2 key under
`Addressables/WebGL/` **before** publishing the new player build. Bundle file
names are content-hashed; keep old bundles until the new player has been
published so an open older tab can still finish loading its game.

The WebGL builder enables Unity's **Name Files As Hashes** option. Upload the
`.unityweb` files using their generated filenames, and publish the matching
`index.html` and loader. Do not rename them to `game.data.unityweb` or other
fixed names: Unity's browser cache can otherwise mix old data with new code
and crash before startup. `Website/public/.assetsignore` keeps these R2 files
out of the site's static asset upload.

### The large files on R2

The R2 bucket `ability-foundry-webgl-assets` serves the three large files
publicly, read-only, at `https://assets.abilityarcade.com/Build/`. Anyone can
download them. Its CORS rules, in
[`Server/cloudflare/r2/webgl-assets-cors.json`](../../Server/cloudflare/r2/webgl-assets-cors.json),
only decide which web pages a browser lets use them.
After a new build, upload them from `Server/cloudflare/worker/` with
`--content-type application/gzip --remote` (without `--remote`, wrangler only
writes a local copy):

```sh
npx wrangler r2 object put ability-foundry-webgl-assets/Build/<generated-file>.unityweb --file <build>/Build/<generated-file>.unityweb --content-type application/gzip --remote
```

Repeat for each generated data, framework and wasm `.unityweb` file.

**Staging has its own copy.** The page picks the folder by host name:
`staging.abilityarcade.com` reads `staging/Build/`, every other host reads
`Build/`. The three files must come from the same build as the loader each
site serves, so a staging test uploads only to `staging/Build/`:

```sh
npx wrangler r2 object put ability-foundry-webgl-assets/staging/Build/<generated-file>.unityweb --file <build>/Build/<generated-file>.unityweb --content-type application/gzip --remote
```

Upload to `Build/` only together with a live deploy of the same build. Live may
run a version behind staging; it must never pair its loader with another
build's files. Addressables bundles are content-hashed, so both sites share
`Addressables/WebGL/`. To change
which origins may load the files, edit the JSON and apply it with
`npx wrangler r2 bucket cors set ability-foundry-webgl-assets --file ../r2/webgl-assets-cors.json`.

Do not open `index.html` via `file://`.

---

## 2. Compression

Unity gzip-compresses `*.framework.js.gz` and expects the host to send
`Content-Encoding: gzip`. Not every host does, and without it the loader tries
to parse gzip bytes as JavaScript and stops at 0%. This project has
**Decompression Fallback** on (`webGLDecompressionFallback: 1`). Keep it on:
the loader inflates the file in the page when the header is missing.

---

## 3. TextMeshPro on WebGL

Stock TMP Distance Field shaders use XR stereo macros and fail on WebGL
("shader is not supported on this GPU") — every label draws nothing. Font
assets must use `TMP_SDF-Mobile`. Do not reassign them to
`TextMeshPro/Distance Field` without checking a WebGL build.
