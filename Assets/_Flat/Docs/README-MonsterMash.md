# Monster Mash

Copied from the VR project with the mixing logic, sprites, dungeon art and
levels unchanged. What changed is the platform layer. Input still has to pass
the `SingleButtonLite` bar in [`README-Accessibility.md`](./README-Accessibility.md).

---

## 1. What came across

| VR | Non-VR |
| --- | --- |
| `DynamicInputManager` Regular mode | `MenuInputRouter` + `GameplayInput` |
| XR Origin headset | The same prefab's `Camera`, stereo forced off |
| `"Main Menu"` via `LoadingScene` | `"Main Menu"` mapped to `MainMenu` |
| TTS / Firebase session logs | Off / local no-op |

`Tools/copy_monster_mash.py` is the GUID walker that brought the assets
across. Re-running it will not overwrite the NonVR shims.

| Path | What it is |
| --- | --- |
| `Assets/Scenes/Monster Mash.unity` | Build index 2. Scene name has a space. |
| `Assets/Scripts/Gameplay/GameplayInput.cs` | Routes next / previous / confirm into items and UI. |
| `Assets/Scripts/Gameplay/GameplayBootstrap.cs` | Disables AR, flattens the camera, hides the VR headset HUD. |

---

## 2. How input reaches the cauldron

The calibrated control does the same three things it does in the menu: next
ingredient, previous ingredient (Holding modes only), confirm to drop it in
the cauldron. The door is in the same ring, so Lite mode can still leave.
After a successful mix the finish panel takes over (`GameInputMode.None`) and
confirm advances the level.

Monster Mash still uses the VR `GameItems` / `BaseButton` ring, driven by
`GameplayInput`. The menu does not; see
[`README-MainMenu.md`](./README-MainMenu.md).

The door and the finish-panel Quit row return to `MainMenu`. The other four
titles still report "not part of this build yet".
