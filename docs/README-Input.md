# Input

The rest of the project only *consumes* what calibration measured. If you are
adding a control, start here; then read
[`README-Accessibility.md`](./README-Accessibility.md) for the ship bar.

VR and 2D share the measurement. They do not share the headset extras.

| Piece | Path |
| ----- | ---- |
| Shared state machine | `Assets/_Shared/Input/BindingCalibrator.cs` |
| Shared result | `Assets/_Shared/Input/InputProfile.cs` |
| Shared device net | `Assets/_Shared/Input/UniversalInput.cs` |
| Menu next / back / confirm | `Assets/_Shared/Input/MenuInputRouter.cs` |
| VR extras (gaze, TTS, AR/VR) | `Assets/_VR/Scripts/General/DynamicInputManager.cs` |
| Glyphs | `Assets/_VR/Scripts/General/InputGlyphResolver.cs` |
| Flat calibration UI | `Assets/_Flat/Scripts/UI/CalibrationFlowUI.cs` |

---

## 1. The four modes

Two independent binary decisions:

| | Can hold ≥ 0.25s | Cannot hold |
| - | --------------------- | ----------- |
| **One control** | `SingleButtonHolding` | `SingleButtonLite` |
| **Two controls** | `DualButtonHolding` | `DualButtonLite` |

The flow: press anything (binds it) → hold it so the hold length is measured →
double-tap it so the tap gap is measured → press a second control, or
hold / double-tap the first one to say you only have one.

The hold step asks for as long as the player **comfortably** can. That measured
time is the confirm duration later, so a maximum-effort hold would make every
later confirm exhausting.

| Constant | Value | Meaning |
| -------- | ----- | ------- |
| `HoldCalibrationReference` | 0.5s | What the progress ring fills against |
| `MinHoldTime` | 0.25s | Below this twice → Lite mode |
| `MaxHoldTime` | 0.8s | Clamp. Long-hold ability is not rewarded |
| `ReleaseDebounce` | 0.12s | Ignore bounce on release |

**Only the calibrator (and VR `DynamicInputManager` during a VR session) reads
input devices.** Everything else consumes `InputProfile`. An unanticipated
assistive switch works because binding is whatever the player actually pressed.

**`SingleButtonLite` is the bar.** One control, no sustained press, double-tap
to confirm. Anything that cannot be driven in that mode is not finished.

---

## 2. How menus use it

`MenuInputRouter` maps the four modes onto three intents: move next, move
previous, confirm.

| Mode | Next | Previous | Confirm |
| ---- | ---- | -------- | ------- |
| SingleButtonHolding | tap | double tap | hold |
| SingleButtonLite | tap | *(none — lists must cycle with a way out)* | double tap |
| DualButtonHolding | primary tap | secondary | hold |
| DualButtonLite | primary tap | *(none)* | secondary |

Lite modes have no "previous". Every list is a cycle, and every open panel has
a row that closes it.

---

## 3. Glyphs

Prompts have to name the player's own button back to them.
`InputGlyphResolver` maps an Input System control onto the handmade TMP sprite
sheets. It identifies the device from layout inheritance, not from
`Contains("xbox")` in the path — the same pad is `XInputControllerWindows` on
Windows and `XInputControllerOSX` on macOS.

`Tools/glyph_check.py` prints what each control resolves to. Controls no sheet
can draw render as a text chip, not a broken sprite.

---

## 4. Persistence

`InputProfile` holds the result for the rest of the process. It does not yet
survive a full relaunch. That gap is listed in the accessibility doc.
