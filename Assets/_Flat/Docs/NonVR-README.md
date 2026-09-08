# RehabilitationGame-NonVR

Flat-screen port of Xogo VR (the `Xogo-VR` repository), targeting web, desktop
and mobile. Same premise as the VR original: **every interaction must be
drivable with one or two buttons**, with the player's own switch and their own
timing.

**Status: early. Three scenes exist.** The button-binding flow, a main menu, and
**Monster Mash**. The other four titles still report that they are not in this
build. Calibration is not persisted across launches.

This README is the map. Per-system notes live under `docs/`, the same split as
`abilityfoundry-astro-web`.

---

## The constraint

The player supplies their own switch and their own timing, and the game adapts
to both. `BindingCalibrator` is the only thing that reads input devices; the
rest of the project consumes the measurement. **`SingleButtonLite` is the bar**
— one control, no sustained press, double-tap to confirm. Anything that cannot
be driven in that mode is not finished.

The full contract, bindings, glyphs, and device detection are in
[`docs/README-Input.md`](docs/README-Input.md).

---

## What is in the build

| Scene | Build index | Role |
| --- | --- | --- |
| `Assets/Scenes/Calibration.unity` | 0 | Startup. Learns the button, the hold, the second button. |
| `Assets/Scenes/MainMenu.unity` | 1 | Games / Settings / Quit. |
| `Assets/Scenes/Monster Mash.unity` | 2 | First ported game. Scene name has a space. |

`Assets/Scenes/SampleScene.unity` is a Unity template leftover, not registered.

---

## Requirements and setup

- **Unity 2022.3.62f2**
- **Built-in Render Pipeline.** No URP or HDRP package is installed.
- Input System `1.7.0`, with `activeInputHandler: 2` (Input System only)
- TextMeshPro `3.0.7`, uGUI
- Localization `1.4.5` (`com.unity.localization`). Addressables comes in as a
  dependency; do not remove it.

Open `Assets/Scenes/Calibration.unity` and press Play. The UI is a Screen Space
Overlay canvas, Scale With Screen Size, reference `1920x1080`, match `0.5`.

**Bindings live in `Assets/Input/PlayerControls.inputactions`.** Edit that
asset, not `PlayerControls.cs`. See [`docs/README-Input.md`](docs/README-Input.md).

---

## Documentation

| Doc | What it covers |
| --- | --- |
| [`docs/README-Accessibility.md`](docs/README-Accessibility.md) | WCAG 2.2 AA rules, how to verify a change, contrast audit, known failures. **Read before adding UI or touching input.** |
| [`docs/README-Input.md`](docs/README-Input.md) | Calibration, the four modes, the binding net, controller identification, glyphs. |
| [`docs/README-Localization.md`](docs/README-Localization.md) | Catalog, Unity tables, language cycling, CJK fallbacks, WebGL. |
| [`docs/README-MainMenu.md`](docs/README-MainMenu.md) | Panels, two-level focus, navigation mapping, scene generation. |
| [`docs/README-MonsterMash.md`](docs/README-MonsterMash.md) | What was ported, what was replaced, how input reaches the cauldron. |
| [`docs/README-Hosting.md`](docs/README-Hosting.md) | WebGL template, compression, what to upload to a static host. |

`Tools/a11y_contrast.py` is documented in the accessibility doc. Run it rather
than quoting a ratio from memory.

---

## Porting notes

Dropped from the VR original deliberately: head-stability measurement, gaze
interaction, recenter, height offset, AR/VR switching, DOTween, and Firebase.
What was kept is the part that has nothing to do with a headset — measuring
what the player's hand can do and adapting to it.

Two structural simplifications:

- **No `LoadingScene` indirection.** `SceneManager.LoadScene` is called
  directly. Monster Mash's door still asks for `"Main Menu"`;
  `SceneTransationManager` maps that to `MainMenu`.
- **The menu does not use `BaseButton`.** It walks a list on the panel. Monster
  Mash still uses the VR `GameItems` / `BaseButton` ring, driven by
  `GameplayInput`.

The palette and layout are the VR scene's values, scaled by
`CalibrationPalette.PixelsPerUnit` (`96`).
