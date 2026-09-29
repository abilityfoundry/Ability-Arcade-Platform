# Hosting — the WebGL build

The public website at abilityarcade.com is the Astro site in [`site/`](../site/).
How it is built, tested and deployed is in
[`site/documentation/README-Hosting.md`](../site/documentation/README-Hosting.md).

This document covers the Unity side: making the 2D WebGL build that the
website's `/play` page runs.

---

## 1. Building for `/play`

```
File → Build Settings → WebGL
```

Tick **only** the Flat scenes (see [`README-Platform.md`](./README-Platform.md)).
Player Settings `productName` is `Xogo`. Use template `PROJECT:Xogo`
(`Assets/_Flat/WebGLTemplates/Xogo`). Do not switch it back to Default.

**Xogo → Build → WebGL to site/public/game** does all of this and writes the
build straight into `site/public/game/`. By hand, copy the **entire** output
folder there:

```
site/public/game/index.html
site/public/game/Build/             wasm, data, framework, loader
site/public/game/TemplateData/      logo, progress bar, CSS
site/public/game/StreamingAssets/   Addressables, if present
```

`Build/`, `TemplateData/` and `StreamingAssets/` are gitignored: they are
large binaries. The largest files (`.data`, `.framework.js`, `.wasm`) are
loaded from R2 through `remoteAssetsUrl` in the template's `index.html`, so the
website only serves the loader and template files. Those have to be present in
`site/public/game/` when the site is deployed; without them, `/play` tells the
player the browser version isn't available.

The placeholder `site/public/game/index.html` stays in git so `/play` never
shows a blank page.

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
