# Input

Ported from the VR project's `DynamicInputManager`, minus XR, voice and scene
management. The rest of the NonVR project only *consumes* what calibration
measured. If you are adding a control, start here; then read
[`README-Accessibility.md`](./README-Accessibility.md) for the ship bar.

---

## 1. The four modes

`BindingCalibrator` walks four states and ends in one of four modes:

| | Can hold ≥0.25s | Cannot hold |
| ---------------- | --------------------- | ------------------ |
| **One control** | `SingleButtonHolding` | `SingleButtonLite` |
| **Two controls** | `DualButtonHolding` | `DualButtonLite` |

The flow: press anything (binds it via `ApplyBindingOverride`) → hold it, so
the hold length is measured → double-tap it, so the tap gap is measured → press
a second control, or hold/double-tap the first one to say you only have one.

The hold step asks for as long as the player **comfortably** can. That measured
`HoldTime` is the confirm duration later, so a maximum-effort hold would make
every later confirm exhausting. The English source is `"as long as you
comfortably can"`; other locales should keep that sense.

Constants worth knowing, all in `BindingCalibrator`:

| Constant | Value | Meaning |
| -------------------------- | ------ | ------------------------------------------- |
| `MaxHoldTime` | `0.8s` | Hold measurement is clamped to this |
| `MinHoldTime` | `0.25s` | Below this twice, `CanPerformHoldAction` goes false and the player drops to a Lite mode |
| `HoldCalibrationReference` | `0.5s` | What the progress ring fills against |
| `ReleaseHintDelay` | `1.5s` | When "you can let go" appears |

Two design rules carried over from the VR project, both worth preserving:

- **Only `BindingCalibrator` reads input devices.** It binds whatever control
  the player actually pressed, which is why an unanticipated assistive switch
  works without a code change. It also instantiates a *copy* of the actions
  asset (`Instantiate(actionsAsset)`) so binding overrides never dirty the
  source.
- **`SingleButtonLite` is the bar.** One control, no sustained press,
  double-tap to confirm. Anything that cannot be driven in that mode is not
  finished.

How each later screen maps those modes onto next / previous / confirm is in
[`README-MainMenu.md`](./README-MainMenu.md).

| Path | What it is |
| --- | --- |
| `Assets/Scripts/Input/BindingCalibrator.cs` | State machine: learns the button, the hold, the second button. |
| `Assets/Scripts/Input/InputProfile.cs` | The calibration result, in static fields that outlive the scene. |
| `Assets/Scripts/UI/CalibrationFlowUI.cs` | Panel switching and copy. All references wired in the Inspector. |
| `Assets/Scripts/UI/CalibrationButton.cs` | Button visuals: radial hold indicator, scale feel. Used by the menu rows too. |
| `Assets/Scripts/UI/CalibrationPalette.cs` | Colours and layout metrics for both scenes. |
| `Assets/Scripts/UI/DynamicButtonLabel.cs` | Composes "Hold `[A]` to confirm" with a real device glyph. |
| `Assets/Art/InputIcons/` | TMP sprite sheets for keyboard/mouse, Xbox, PS4, PS5, Switch. |

---

## 2. The actions asset

**Bindings live in `Assets/Input/PlayerControls.inputactions`**, and that asset
is what runs: the `BindingCalibrator` in `Calibration.unity` references it by
GUID (`c4d8b2f90ed754befa1c6aadb46abd84`) through its `actionsAsset` field, then
resolves `DynamicControls` / `PrimaryAction` / `SecondaryAction` by name. Edit
the asset, not the C# file.

The generated wrapper `Assets/Input/PlayerControls.cs` is not used.
`generateWrapperCode` is `0` in `PlayerControls.inputactions.meta`, yet the
`.cs` is still on disk from before that change, and generated wrappers embed a
full copy of the binding JSON. **That copy is now out of date**: the asset has
306 bindings, the `.cs` still describes 78 and has no `<Mouse>/leftButton`. It
compiles and nothing references the type, so it breaks nothing — but anyone
grepping for a binding will find two answers and the stale one looks
authoritative. Delete the file.

---

## 3. The binding set, and why it is exhaustive

The opening step asks the player to press *whatever control they can reach*, so
`PrimaryAction` and `SecondaryAction` each enumerate every button on every
supported device — 143 and 147 bindings respectively:

| Device | Bindings | Notes |
| ------------------------ | -------- | ---------------------------------------- |
| `<Keyboard>` | 110 | Every real key, letters through `OEM5` |
| `<Gamepad>` | 16 | Face, shoulders, both triggers, both stick presses, `start`, `select`, d-pad |
| `<Mouse>` | 5 | Left, right, middle, forward, back |
| Xbox Adaptive Controller | 6 | `hat/*`, `button16`, `button17` |
| Switch Pro | 4 | d-pad |
| DualShock | 1 | `touchpadButton` |
| `<Touchscreen>` | 1 | `primaryTouch/press` |

This only decides whether the player's *first* press is noticed. After that,
`BindingCalibrator` rebinds to the specific control they used via
`ApplyBindingOverride`, so the list is a net, not a mapping.

**Never bind a synthetic control here.** Unity marks some controls
`synthetic = true`: they actuate when any of their real siblings do, and
because they sit earlier in the resolution order, `context.control.path` comes
back as the synthetic one. The specific key is then lost, `FormatButtonName()`
yields the wrong label, and the icon lookup misses. Five controls are excluded
for this reason:

| Excluded | Why |
| ------------------ | ----------------------------------------------------- |
| `<Keyboard>/anyKey` | Fires for every key; binds as `anyKey` instead of the key |
| `<Keyboard>/shift` | Aggregate that shadows `leftShift` / `rightShift` |
| `<Keyboard>/ctrl` | Aggregate that shadows `leftCtrl` / `rightCtrl` |
| `<Keyboard>/alt` | Aggregate that shadows `leftAlt` / `rightAlt` |
| `<Mouse>/press` | Aggregate that shadows the five real mouse buttons |

`IMESelected` is also skipped — it is not a key. The rule to apply when adding
a device: bind controls whose layout is `Key` or `Button` and whose `synthetic`
flag is false. The authoritative list is in the attributes at the top of
`Keyboard.cs` / `Mouse.cs` / `Gamepad.cs` in the Input System package.

---

## 4. Identifying the controller to pick an icon sheet

`BindingCalibrator.DetectDeviceType()` decides which sprite sheet
`DynamicButtonLabel` loads. Two things make this harder than a name comparison,
and both are why the method looks the way it does.

**The same pad has different layout names per platform.** An Xbox controller is
`XInputControllerWindows` on Windows and `XboxGamepadMacOS` on macOS, so
matching the string "xbox" against the device or control path silently misses
the most common PC gamepad. The fix is to ask about inheritance instead, via
`InputSystem.IsFirstLayoutBasedOnSecond`:

| Layout is based on | Sheet |
| ------------------------ | ---------------- |
| `DualSenseGamepadHID` | PS5 |
| `DualShock4GamepadHID` | PS4 |
| `SwitchProControllerHID` | Nintendo Switch |
| `XInputController` | XBOX |
| `DualShockGamepad` | PS4 (catch-all: also catches `DualShock4GamepadAndroid`) |

Order matters — the specific layouts are tested before the `DualShockGamepad`
catch-all. Unregistered layouts just return false, so this is safe to run on a
platform that has never heard of a DualSense.

**Do not use the vendor device types for this.** `DualSenseGamepadHID`,
`DualShock4GamepadHID` and `SwitchProControllerHID` are wrapped in
`#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_WSA`.
They do not exist in a WebGL, Android or iOS build, so
`device is DualSenseGamepadHID` fails to compile for three of this project's
target platforms. Layout *names* are plain strings and have no such problem.
`Keyboard`, `Mouse`, `Touchscreen` and `Gamepad` are core and safe to
type-check.

**WebGL erases the distinction.** The browser Gamepad API reports every
standard-mapping pad as `WebGLGamepad : Gamepad`, so no vendor layout exists to
inherit from. All that is left is the browser's gamepad id, which Unity passes
through as `device.description`, and which embeds the USB vendor id — `054c`
Sony, `045e` Microsoft, `057e` Nintendo. Sony reuses the product name "Wireless
Controller" for both pads, so the DualSense product ids (`0ce6`, `0df2`) are
checked before falling back to PS4 glyphs. An unplaceable pad returns `Gamepad`
and gets Xbox glyphs, which is a better guess than a text chip.

---

## 5. Glyph names

`FormatButtonName()` uppercases the control path (`/Keyboard/enter` → `ENTER`),
and the InputIcons sheets happen to name their glyphs the same way, including
compound paths like `DPAD/UP`. `ResolveGlyph()` tries the bare name, then an
alias table, then the digit convention, and returns null if none hit — at which
point the label falls back to a bold text chip, so an unmatched control
degrades to a readable name rather than a missing sprite.

Two conventions currently need bridging:

- **Number keys.** The sheets call them `DIGIT1`; the Input System calls the
  control `1`. Handled programmatically for `0`–`9`.
- **HID hat switches.** The Xbox Adaptive Controller is bound as a generic HID,
  so its d-pad arrives as `hat/up` rather than `dpad/up`. `GlyphAliases` maps
  the four directions onto the existing `DPAD/*` art, which all four gamepad
  sheets name identically. Same physical control, different vocabulary.

When you add a device that reports raw HID names, extend `GlyphAliases` rather
than renaming glyphs in the sheets — the sheets are vendor art we do not own.

**7 of the 147 controls the live actions bind still have no glyph** and render
as a bold text chip. Two groups, neither aliasable onto existing art:

| Control | Why there is no glyph |
| -------------------------------- | ---------------------------------------- |
| `button16`, `button17` (Xbox Adaptive Controller) | Raw HID button indices. Which physical input each one is depends on what the player has plugged into the XAC's jacks, so there is no correct icon; a text label is arguably more honest than a guessed one. |
| `OEM1`–`OEM5` (keyboard) | Region-specific keys with no fixed identity. The sheet has no art and the printed legend varies by layout. |

The XAC d-pad **is** mapped now (`hat/*` → `DPAD/*`), which was the bigger gap
given the XAC is our most important accessibility device. If `button16` and
`button17` turn out to map to specific inputs on real hardware, add them to
`GlyphAliases`. `AdditionalAction` contributes four more unmatched controls
(`hat/thumbstickDpad*`, `hat/trackpadDpad*`), but it is dead config.

`DynamicButtonLabel.Update()` calls `Refresh()` every frame for every label. It
early-outs on an unchanged string, so it is cheap, but it is polling where the
calibrator already raises events.

---

## 6. Crossing scenes, and what does not persist

The calibration result crosses the scene boundary through `InputProfile`, a
static class. The VR project gets away without one because its
`DynamicInputManager` exists in every scene; here the calibrator is destroyed
with its scene, so the numbers are parked in static fields and
`MenuInputRouter` rebuilds its own actions asset from the stored binding paths.
`DynamicButtonLabel` reads `InputProfile` too, which is why the same label
component works in both scenes.

**Nothing survives a relaunch.** The values are static fields, not
`PlayerPrefs`, so a returning player recalibrates from scratch. Same gap as the
VR project. The write points are already funnelled through `InputProfile`, so
adding persistence is now a change in one file.
