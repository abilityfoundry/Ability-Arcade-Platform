# Platform — VR and 2D Web in one project

One Unity project. Two shells. Shared rules.

| Folder            | Owner            | What belongs here                                                   |
| ----------------- | ---------------- | ------------------------------------------------------------------- |
| `Assets/_VR/`     | VR / Quest       | Headset scenes, world-space UI, XR scripts                          |
| `Assets/_Flat/`   | 2D Web / desktop | Overlay canvas, menu, WebGL template                                |
| `Assets/_Shared/` | both             | Copy catalog, `BindingCalibrator`, `InputProfile`, Monster Mash art |

Do not copy a shared string or a shared hold constant into a shell. Edit
`_Shared` once. Shell-specific UI stays in its own folder — VR `MainMenuButton`
and Flat `MenuPanel` are not the same prefab.

Runtime detection is the **scene**, not a compile flag. `XogoShell` treats a
scene under `Assets/_Flat/` (or named `* Flat`) as a Flat session and keeps it
that way, so an unmapped game name cannot drop the player into a VR scene.

---

## How a session starts

**VR:** `Assets/_VR/Scenes/LoadingScene.unity` → Calibration → Main Menu → a
game. Calibration currently runs every launch; persistence is still open (see
the accessibility doc).

**2D:** `Assets/_Flat/Scenes/Calibration Flat.unity` → `MainMenu Flat` → a
ported game. Same four input modes, same hold/tap numbers, different canvas.

`XogoShell.ResolveSceneName` maps `"Monster Mash"` → `"Monster Mash Flat"`
while a Flat session is active. Names without a port become `"{name} Flat"` so
they fail loudly instead of loading the VR scene.

---

## Build Settings

Tick **only the scenes for the package you are shipping**.

### VR / Quest

- `Assets/_VR/Scenes/LoadingScene.unity`
- Calibration, Setting, the five game scenes, home environments as already listed

### 2D / WebGL

- `Assets/_Flat/Scenes/Calibration Flat.unity`
- `Assets/_Flat/Scenes/MainMenu Flat.unity`
- Monster Mash, Music Cafe and Cloudy Garden are staged Addressables content,
  not startup Player scenes. The WebGL builder configures and builds them.

A WebGL build that still has VR scenes ticked will drag XR content into the
download. Untick them. Where the output goes: [`README-Hosting.md`](./README-Hosting.md).

---

## What is shared vs what is not

Shared (change once):

- `BindingCalibrator`, `InputProfile`, `UniversalInput`, `MenuInputRouter`
- `XogoCopy` / `XogoCopyCatalog` / `XogoLocale`
- Monster Mash colours, potions, audio

Per shell (on purpose):

- Scenes and UI prefabs
- VR `DynamicInputManager` still drives headset extras (gaze, TTS wiring,
  AR/VR switch). Flat menus go through `MenuInputRouter`.
- Flat `GameplayBootstrap` flattens the camera and hides headset HUD when a
  VR gameplay scene is reused in 2D.

Gameplay C# for Monster Mash currently lives under `Assets/_VR/Scripts` and is
referenced by both shells. Do not move it into `Xogo.Shared` until that
assembly can avoid a `GameManager` dependency. See
[`Assets/_Shared/README.md`](../Assets/_Shared/README.md).

---

## Packages

|                          | VR                                 | 2D Web                                        |
| ------------------------ | ---------------------------------- | --------------------------------------------- |
| Input System             | yes                                | yes                                           |
| XR / OpenXR / ARCore     | yes                                | not used at runtime                           |
| `com.unity.localization` | catalog is C#; package optional    | used on desktop; WebGL copy is the C# catalog |
| Firebase Unity SDK       | auth + save for logged-in VR users | not used by the Flat shell yet                |

The public website is in [`site/`](../../Website/README.md). It signs players in
with Firebase Auth and reads their data from the API Worker (D1 and R2).
