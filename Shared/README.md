# Shared

Files that both the Unity project (`Unity/`) and the website (`Website/`) use.
One copy lives here; neither side keeps its own.

| Folder   | What                                                     |
| -------- | -------------------------------------------------------- |
| `Brand/` | Ability Arcade logos and marks (PNG at 1x–4x, and SVG)   |

## How each side reads it

- **Unity** loads this folder as a local package, **Ability Foundry Shared**
  (`"com.abilityfoundry.shared": "file:../../Shared"` in
  `Unity/Packages/manifest.json`). It appears under Packages in the Project
  window. Unity creates a `.meta` file next to every file here.
- **The website** imports files through the `@shared` alias
  (`Website/tsconfig.json` and `Website/astro.config.ts`), for example
  `import logo from "@shared/Brand/…/Ability_Arcade_Full-Dark.svg"`. The dev
  server may read `../Shared` and nothing else outside `Website/`.

## Rules

- **Replace a file under the same name** to update it. Unity tracks files by
  their `.meta`, so the same name means nothing needs reconnecting.
- **Rename or delete inside Unity**, or move the `.meta` with the file.
  Renaming in Finder alone breaks every Unity reference to it.
- **Always commit the `.meta` files.** The website ignores them.
- `.gitignore` ignores `*.png` repo-wide; `!Shared/**/*.png` lets images here
  be committed.
- **Unity** picks up changes when its window gets focus (Auto Refresh). After
  editing `Shared/package.json` itself, restart Unity.
- **Players see a change only after new builds**: a site deploy for the
  website, a new VR build for the headset, and a WebGL build for `/play`.

Unity's own `Unity/Assets/_Shared/` is a different thing: it's shared between
the VR and Flat shells inside Unity.
