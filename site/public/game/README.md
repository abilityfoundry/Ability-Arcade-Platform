# Unity WebGL output

Replace this folder with a Unity WebGL build (the whole output, including
`index.html`, `Build/`, `TemplateData/`).

`Build/`, `TemplateData/`, and `StreamingAssets/` are gitignored. The large
`.data` / `.framework.js` / `.wasm` files are loaded from R2
(`remoteAssetsUrl` in `index.html`), so only the loader and template files are
served from this site. Keep this placeholder `index.html` until a real build is
copied over.

How to make the build: `docs/README-Hosting.md` at the repository root.
