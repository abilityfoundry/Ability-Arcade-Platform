# Flat (Non-VR) shell — inside VR-Rehabilitation

This folder is the **PlayXogo Non-VR / Flat / Web** content imported into the VR Unity project.

## Layout

| Path | Purpose |
|------|---------|
| `Scenes/` | Flat scenes: `MainMenu Flat`, `Calibration Flat`, `Monster Mash Flat`, `Music Cafe Flat` |
| `Scripts/` | Flat platform scripts (menus, input router, gameplay bootstrap, …) |
| `Art/`, `Prefabs/`, `Materials/`, … | Flat-only presentation assets (anything both platforms use now lives in `Assets/_Shared/`) |
| `Input/` | Flat `PlayerControls` (Input System) |
| `WebGLTemplates/` | WebGL page template |
| `Localization/` | Unity Localization locales / string tables (Flat) |
| `Docs/` | Notes copied from the old NonVR repo |

VR content lives in `Assets/_VR/` (`Scenes`, `Scripts`), as a sibling of this folder.
Content used by **both** platforms lives in `Assets/_Shared/` — see
[`../_Shared/README.md`](../_Shared/README.md). Copy keys, translations, and Monster Mash
art are already there; do not re-copy them into this folder.

## Scripts

Flat UI and bootstrap scripts live in the default `Assembly-CSharp` assembly with
VR. There is no `XOGO_FLAT` compile switch. Which shell you are in is the active
scene: names ending in ` Flat`, under `Assets/_Flat/Scenes/`.

VR auto-spawners (`LocaleBootstrap`, `InputRuntime`) skip Flat scenes at runtime.

## Packages added for Flat

- `com.unity.localization`
- `com.unity.addressables` (pulled for Localization / Addressables data under `_Flat`)

Input System was already present via XR packages.

## Build notes

1. For a **Flat / WebGL** build, in Build Settings include only Flat scenes, e.g.:
   - `Assets/_Flat/Scenes/Calibration Flat.unity`
   - `Assets/_Flat/Scenes/MainMenu Flat.unity`
   - `Assets/_Flat/Scenes/Monster Mash Flat.unity`
   - `Assets/_Flat/Scenes/Music Cafe Flat.unity`
2. For a **VR** build, include only the existing VR scenes.
3. `_Flat` still contains `Resources/` folders (needed by Flat UI glyph / language icon loads). Expect Unity warnings if the same Resources path also exists under `Assets/Resources`. Prefer consolidating later.

## GUID remapping

All `.meta` GUIDs under `_Flat` were regenerated so they do not collide with VR assets. A map is in `Docs/guid-remap.txt`.

Duplicates have since been removed: where a Flat asset was byte-identical to its VR
source, the Flat copy was deleted and its references were rewritten back to the original
GUID (599 files; `_Flat` dropped from 64 MB to 12 MB). `Docs/guid-remap.txt` is still the
record of which Flat GUID came from which VR asset.

Scripts, scenes, and prefabs were deliberately **not** all deduplicated — Flat
keeps its own UI/menu scripts and scenes. Shared input and copy live in `_Shared`.

## What is still TODO

- Point Addressables at `_Flat/AddressableAssetsData` (or regenerate tables) after first open in Unity
- Optionally move current VR trees into `_VR` for symmetry (not required for Flat to exist)
- Unify the General layer (`GameManager`, `GameItems`, `DynamicInputManager`, …) if the
  Monster Mash gameplay scripts should also move to `_Shared`
- First Unity import: fix any missing TMP / Localization Settings references if the Console reports them
