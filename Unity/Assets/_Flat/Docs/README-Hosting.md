# Hosting and WebGL

Where a NonVR build runs in a browser, how to produce the folder you upload,
and what static hosts get wrong. Player-facing copy on WebGL is documented in
[`README-Localization.md`](./README-Localization.md) §5.

---

## 1. The short version

Player Settings `productName` is `Xogo`. WebGL builds use
`Assets/WebGLTemplates/Xogo` so the loading screen shows that wordmark instead
of Unity's cube.

```
File → Build Settings → WebGL → Build
```

Do not switch the template back to `Default`. Upload the **entire** output
folder, not just `Build/`.

---

## 2. What to upload

A Unity WebGL output looks like:

```
index.html
Build/          wasm, data, framework, loader
TemplateData/   logo, progress bar, CSS
StreamingAssets/   Addressables catalog, if present
```

Static hosts serve whatever you put at the site root. If `index.html` is at `/` and `StreamingAssets/` is missing, the player
still starts — WebGL copy comes from `XogoCopyCatalog` — but you will see a
404 for `/StreamingAssets/aa/settings.json` in the console. That 404 is noisy,
not fatal, on the catalog-only path.

`Application.Quit()` is a no-op in a browser. The Quit row says to close the
tab instead.

---

## 3. Compression

Unity gzip-compresses the framework (`*.framework.js.gz`) and expects the host
to send `Content-Encoding: gzip`. Most static hosts, including GitHub Pages,
serve the `.gz` file as a raw download. The loader then tries to parse gzip
bytes as JavaScript and stops at 0%.

This project has **Decompression Fallback** on (`webGLDecompressionFallback: 1`
in `ProjectSettings`). Unity inflates in the page when the header is missing.
Keep that on for any host that doesn't send the header. On a host that
does, it can be turned off for a smaller download.

Do not open `index.html` via `file://`.

---

## 4. TextMeshPro on WebGL

The stock TMP Distance Field shaders use XR stereo macros. On WebGL those
compile to an invalid GLES subshader, and Unity reports "shader is not
supported on this GPU". Every label then draws nothing on a dark canvas, which
looks like a black screen.

`Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader` is the WebGL-safe shader
(no stereo / instancing macros). Font assets in `Assets/Fonts/` point at it.
Do not reassign them to `TextMeshPro/Distance Field` without checking a WebGL
build.

The `INVALID_ENUM: getInternalformatParameter` lines in the Chrome console are
Unity probing compressed texture formats the context does not expose. They are
not the black-screen bug.

---

## 5. Inventory

| Path                          | What it is                                                   |
| ----------------------------- | ------------------------------------------------------------ |
| `Assets/WebGLTemplates/Xogo/` | Loader: Xogo mark, progress bar. Selected as `PROJECT:Xogo`. |
| `Assets/Art/UI/XogoLogo.png`  | Wordmark on the main menu and the loader.                    |
