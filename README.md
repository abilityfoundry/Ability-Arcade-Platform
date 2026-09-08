# Xogo VR

**Empowering Accessible Play. Building Inclusive Realities.**

Xogo VR is an open-source VR/AR platform for players with limited mobility,
developed by **Ability Foundry**. Every experience in it is playable with **one or
two buttons** — no reaching, no precise pointing, no simultaneous inputs.

This README is for developers working on the project. For the rules a change has
to meet before it ships, see
[`docs/README-Accessibility.md`](docs/README-Accessibility.md).

---

## The constraint that shapes the codebase

The player supplies their own switch and their own timing, and the game adapts to
both. That is not a feature module, it is the architecture:

1. **`DynamicInputManager` is the only thing that reads input devices.** At
   calibration it binds whatever control the player actually pressed via
   `ApplyBindingOverride`, so an unanticipated assistive switch works without a
   code change. Reading a device directly anywhere else breaks this.
2. **It measures the player, then everything else consumes the measurement.**
   `HoldTime` (capped to 0.25s–0.8s), `tapDuration`, and `CanPerformHoldAction`
   come out of calibration. Gameplay compares against those values instead of
   hardcoding its own thresholds.
3. **It resolves to one of four modes**, and the most constrained one is the bar:

   | | Can hold | Cannot hold |
   | ---------------- | --------------------- | ------------------ |
   | **One control** | `SingleButtonHolding` | `SingleButtonLite` |
   | **Two controls** | `DualButtonHolding` | `DualButtonLite` |

   `SingleButtonLite` — one control, no sustained press, double-tap to confirm —
   is reached automatically by any player who cannot hold a button for 0.25s.
   **If a feature cannot be driven in that mode, it is not done.**

Each game additionally declares a `GameInputMode` describing how its own loop
consumes input: `Regular` (navigate a list, then confirm), `OneTap` (press is the
action), or `MultiReact` (two distinct in-game actions).

### Showing the player their own button

Because the binding is whatever the player pressed, every prompt has to name that
control back to them. `InputGlyphResolver`
(`Assets/Scripts/General/InputGlyphResolver.cs`) turns a bound control into the
inline TMP sprite tag that tutorials and hints embed, and it is the only place
that decides which controller the player is holding.

It identifies the device from the Input System layout the device was created
from, via `InputSystem.IsFirstLayoutBasedOnSecond`, not by matching text in the
control path. The path spells the same pad differently per platform — an Xbox
controller is `XInputControllerWindows` on Windows and `XInputControllerOSX` on
macOS — and a pad Unity does not recognise puts nothing useful in its path at
all. XR controllers are checked first, since a Quest controller is not a
`Gamepad`; every XR controller maps to the `QUEST` sheet, the only headset art in
the project. When the layout is generic, `InputDeviceDescription` is parsed for a
product name or USB vendor id, which is what Android reports for a pad it treats
as a plain HID.

The sprite sheets under
`Assets/All Assets/TextMesh Pro/Resources/Sprite Assets/` were authored by hand
and their glyph names do not line up with Input System control names, so the
resolver also translates:

- number keys are `DIGIT1`, not `1`;
- a Quest `thumbstickClicked` is drawn as `RIGHTSTICKPRESS`, and the left
  controller's `menu` as the unhanded `START`;
- sheets disagree on spacing and hyphens (`LEFTSTICK PRESS` on PS4,
  `LEFT STICK/UP` on Switch, `D-PAD/DOWN` on Quest), so a name that misses is
  retried with spaces, hyphens, underscores, and slashes removed;
- a pad Unity treats as a generic HID reports its d-pad as a hat switch, so
  `HAT/*` reads the `DPAD/*` art.

`Tools/glyph_check.py` runs that same resolution over the real sheets and prints
what each control resolves to, so the alias table can be checked without opening
the editor. Controls no sheet can draw — keyboard `oem1`–`oem5`, the Quest
thumbrest touch sensor — render as the control name in a highlighted text chip
rather than a broken sprite.

## Included games

Five experiences, all under `Assets/Scripts/`:

| Game | Folder | `GameInputMode` | Loop |
| ------------------ | ---------------- | ------------ | ------------------------------------------------- |
| **Cloudy Garden** | `Cloudy Garden/` | `Regular` | Move clouds and rain on flowers to make them bloom |
| **Music Café** | `MusicCafe/` | `OneTap` | Rhythm: press as notes reach the target zone |
| **Monster Mash** | `Monster Mash/` | `Regular` | Mix colored jellies to match a target potion |
| **Endless Runner** | `EndlessRunner/` | `MultiReact` | Rail-based; jump, change lane, or shoot |
| **World Tour** | `WorldTour/` | `None` | Google Street View 360° panoramas + a guessing game |

Note that `None` does not mean "no input". It is the default value of
`currentGameInputMode` and what the main menu sets, and in `SelectButton()` the
`None` branch is the one that routes a press to `BaseButton` activation — so
`None` is the menu-style navigate-and-confirm mode. World Tour never changes it,
which is why its answer, option, next, and quit buttons behave like any menu
button. Only the panorama's ground navigation arrows use a different mechanism:
`StreetViewArrowInteract` implements `IPointerClickHandler` and additionally
supports gaze-hold (`gazeStartDelay` 0.2s + `gazeHoldDuration` 0.8s). Those
arrows are not `BaseButton`s, so they are the one interaction in the project that
is not reachable through highlight navigation.

Music Café is the only game with a difficulty control (Easy Mode scales note
speed by `requiredTimeScale` 1.0 ↔ 1.5). The rest use Inspector constants.

## How a session starts

`Assets/Scenes/LoadingScene.unity` → `Calibration` → `Main Menu` → a game scene.

Calibration runs **every launch**: entering that scene calls
`ResetToDefaultBindings()`, and nothing persists the result. See the accessibility
doc for why this is the highest-value open bug.

## Requirements

- **Unity 2022.3.62f2**
- **Built-in Render Pipeline.** The URP package is installed
  (`com.unity.render-pipelines.universal@14.0.12`) but **no pipeline asset is
  assigned** — `m_CustomRenderPipeline` is null in `GraphicsSettings.asset` and on
  all three quality tiers. Shaders and post-processing must target Built-in. The
  URP assets under `Assets/All Assets/` belong to vendored art packs and are not
  active.
- XR Interaction Toolkit `3.0.0-pre.2`, OpenXR `1.15.1`, Meta OpenXR `1.0.4`,
  XR Management `4.4.1`
- ARCore `5.2.0` (there is a runtime AR/VR switch)
- Input System `1.7.0`
- Firebase SDK for Unity (auth + game-data sync), under `Assets/Firebase/`
- Unity WebRTC `3.0.0-pre.7` — used by `Assets/Scripts/MobileApp/WebRTCStreamer.cs`
  and `TCPServer.cs` for remote viewing and input mirroring

Built and tested for standalone headsets (Meta Quest 3), with USB/BT adaptive
input devices.

## Getting started

```bash
gh repo clone abilityfoundry/VR-Rehabilitation
```

Open the project in Unity and load `Assets/Scenes/LoadingScene.unity` — it is the
first entry in Build Settings and the real entry point.

Two things need credentials you have to supply yourself:

- **World Tour** calls the Google Street View API.
  `Assets/Scripts/WorldTour/Panorama/GoogleAPIConfig.cs` ships with
  `apiKey = ""`; no key is committed. World Tour will not load panoramas until you
  set one.
- **Login** uses Firebase. Guest mode works without it, but guest sessions are
  not saved (`GameManager.SaveGameData` returns early when `isGuestMode`).

### Android keystore

No keystore is committed. Generate your own to build for Android:

```bash
keytool -genkey -v -keystore your-key.keystore -alias your-alias \
-keyalg RSA -keysize 2048 -validity 10000
```

## Accessibility feature status

Being accurate about this matters more here than elsewhere: a player who tries a
setting that silently does nothing concludes the software cannot help them.

**Working today**

- One/two-button interaction with per-player timing (the calibration flow above)
- First-class bindings for adaptive hardware, including the Xbox Adaptive
  Controller (`<HID::Xbox Adaptive Controller>/hat/*`, `/button16`, `/button17`)
- Narrator / TTS, on by default (`GameManager.isTTSOn`), reading a per-button
  string authored in the Inspector — currently filled on about 64% of buttons
- Gaze-hold interactions in specific places: opening the settings panel, and
  World Tour's navigation arrows (~1s dwell)
- View adjustment at runtime: raise/lower height, zoom, recenter, AR/VR switch
- Focus Mode, which desaturates 3D scenery to `0.7`
- **Localization.** Catalog copy in five languages (en, zh-Hans, zh-Hant, ja,
  es). Settings grows a Language row the player cycles with confirm. See
  [`docs/README-Localization.md`](docs/README-Localization.md).
- Firebase profile and game-data sync for logged-in users
- WebRTC streaming and TCP control for remote assistance

**Not implemented yet** — the toggle or the schema exists, the behavior does not:

- **High Contrast Mode.** The setting is present and wired end to end — the
  toggle fires `OnContrastChanged`, `UIButton` subscribes — but
  `UIButton.UpdateUIColor()` (`Assets/Scripts/General/UIButton.cs:65`) is two
  empty branches holding a `// Apply high contrast colors` comment. Turning it
  on changes nothing visually.
- **Focus Mode on UI.** It only reaches materials with a `_Desaturation`
  property, which excludes every UI element.
- **Calibration persistence.** `GameData` has the fields; nothing reads or writes
  them.
- **Text size and UI scale.** No setting exists.
- **Captions / subtitles.** None; several gameplay cues are audio-only.
- **Haptics.** No haptic calls anywhere in `Assets/Scripts/`.
- **Adaptive difficulty.** `reactionTime` and `accuracy` are logged per session
  but nothing consumes them.

## Documentation

- [`docs/README-Accessibility.md`](docs/README-Accessibility.md) — the rules, how
  to verify a change, the failures we have actually shipped, and what is still
  missing. **Read before adding UI or touching input.**
- [`docs/README-Localization.md`](docs/README-Localization.md) — catalog,
  language cycling, CJK fallbacks. New player-facing strings go here, not in
  scene YAML.
- `Tools/a11y_contrast.py` — contrast checker. Run bare to audit the fill/ink
  pairs declared in C#, or pass two hex colors to check a pair you are about to
  author.
- Per-system notes live beside their code, e.g.
  `Assets/Scripts/EndlessRunner/*.md`.

## Contributing

We believe inclusive technology should be open and collaborative. If you have
ideas, improvements, or accessibility expertise to share, we would love to hear
from you.

Accessibility is the product here, not a checklist item, so the accessibility doc
is the contribution bar rather than a suggestion. The shortest version: **drive
your feature with a single button and no sustained press, navigate onto every
control instead of clicking it, and leave the narrator on while you do.**

## Acknowledgments

- Designed in collaboration with occupational therapists, educators, and
  assistive tech users.
- Special thanks to the open-source community and accessibility pioneers whose
  work inspires this project.

---

**Ability Foundry**
> Building technology for a more inclusive future.
