# Hosting — WebGL and Netlify

The public site is the `web/` folder. Netlify publishes that folder, not the
Unity project. A Unity WebGL *build* is a separate upload that lands inside
`web/game/`.

---

## 1. The site

[`netlify.toml`](../netlify.toml) at the repo root:

```toml
[build]
  publish = "web"
```

No build command. Connect the GitHub repo (`abilityfoundry/Xogo-Game-Platform`)
to Netlify, production branch `main`. The site is then `/`, `/games`, `/play`,
`/dashboard`.

What each page is for: [`README-Web.md`](./README-Web.md).

---

## 2. Putting a Unity 2D build on `/play`

```
File → Build Settings → WebGL
```

Tick **only** the Flat scenes (see [`README-Platform.md`](./README-Platform.md)).
Player Settings `productName` is `Xogo`. Use template `PROJECT:Xogo`
(`Assets/_Flat/WebGLTemplates/Xogo`). Do not switch it back to Default.

Upload the **entire** output folder over `web/game/`:

```
web/game/index.html
web/game/Build/          wasm, data, framework, loader
web/game/TemplateData/   logo, progress bar, CSS
web/game/StreamingAssets/   Addressables, if present
```

`web/game/Build/`, `TemplateData/`, and `StreamingAssets/` are gitignored —
they are large binaries. Drop them onto the Netlify deploy, or use the Netlify
large-media / drag-and-drop deploy for that folder. The placeholder
`web/game/index.html` stays in git so `/play` is never a blank 404.

Do not open `index.html` via `file://`.

---

## 3. Compression

Unity gzip-compresses `*.framework.js.gz` and expects `Content-Encoding: gzip`.
Netlify often serves the `.gz` file as a raw download. This project has
**Decompression Fallback** on (`webGLDecompressionFallback: 1`). Keep that on.
The loader inflates in the page when the header is missing.

`netlify.toml` sets WASM / data MIME types. Do not remove them.

---

## 4. TextMeshPro on WebGL

Stock TMP Distance Field shaders use XR stereo macros and fail on WebGL
("shader is not supported on this GPU") — every label draws nothing. Font
assets must use `TMP_SDF-Mobile`. Do not reassign them to
`TextMeshPro/Distance Field` without checking a WebGL build.

---

## 5. What is not this slice

Firebase Auth, Cloudflare Workers, D1, and R2 are **not connected**. The
dashboard reads `web/data/sessions.json`. When those services exist, change
the fetch URL in `web/js/dashboard.js` and stop committing sample data.
