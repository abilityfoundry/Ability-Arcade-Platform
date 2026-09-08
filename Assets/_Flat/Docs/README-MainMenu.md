# Main Menu

Three rounded panels in a row — **Games**, **Settings**, **Quit** — reproducing
the interaction of the VR project's `MainMenuButton`: the focused panel grows,
and confirming it grows further and reveals its rows while the other two
collapse to nothing. The VR third panel is a store; this one is quit.

How those confirms are produced from the calibrated control is in
[`README-Input.md`](./README-Input.md). The `SingleButtonLite` rule that forces
every list to cycle is in
[`README-Accessibility.md`](./README-Accessibility.md).

---

## 1. The shape of it

Layout is the same horizontal `HorizontalLayoutGroup` as the original. The
heading is the Xogo wordmark (`Assets/Art/UI/XogoLogo.png`), not a text title.
Panel titles and row labels are localization keys on `MenuPanel.copyKey` /
`MenuEntry.copyKey`.

| Path | What it is |
| --- | --- |
| `Assets/Scripts/UI/MainMenuUI.cs` | Two-level focus, action dispatch, the hint lines. |
| `Assets/Scripts/UI/MenuPanel.cs` | One big panel: compact → preview → expanded sizing. |
| `Assets/Scripts/UI/MenuEntry.cs` | One row inside an expanded panel, plus what confirming it does. |
| `Assets/Scripts/Input/MenuInputRouter.cs` | Turns the calibrated control into next / previous / confirm. |
| `Assets/Scripts/UI/IMenuFocusable.cs` | What panels and rows have in common. |
| `Assets/Scripts/SceneLookup.cs` | "Is this scene in the build?", so a missing game shows a message. |
| `Assets/Art/UI/Icons/` | Menu pictograms from the VR project's `Assets/Icons/Main Menu/` (includes `language.png`). |

---

## 2. Panel states

`MenuPanel` drives `LayoutElement.preferredWidth/Height` inside the parent
`VerticalLayoutGroup`, exactly as the VR version does, so the siblings get out
of the way for free.

| State | Size | When |
| ----------- | ------------ | ----------------------------------------- |
| `Compact` | `288 × 384` | Resting (VR 3×4) |
| `Preview` | `960 × 480` | Focused (VR 10×5) |
| `Expanded` | `1536 × 576` | Opened; rows fade in over `0.1s` |
| `Hidden` | `0 × 0` | A sibling is open |

Size tween `0.3s`, fade `0.1s` — the VR values. The VR project tweens with
DOTween, which is not installed here, so `MenuPanel.Transition` is a coroutine
with the same ease-out curve. Compact and preview match the VR world units
times 96; expanded is 16 units wide rather than 12 so the six game cards fit
in one row (the VR original paginated them). Three compact panels plus gaps
are 1056px; a focused panel plus two siblings is 1728px, both inside 1920.

---

## 3. Focus, and why every list is a cycle

Focus has two levels: the three panels, then the rows of whichever panel is
open. `MainMenuUI` owns both and knows nothing about devices — it listens to
`MenuInputRouter`.

The hard constraint is `SingleButtonLite`: one control, no sustained press, so
there is **no "previous" action at all**. Every list therefore wraps, and every
panel carries a row that closes it. Without that row a player in Lite mode
could open Games and never get out. `MainMenuUI.WarnAboutTrappedPanels()` logs
a warning at startup for any panel missing a `ClosePanel` row, so the mistake
surfaces on the first Play rather than in a playtest.

Quit is a panel rather than a direct action for the same reason the rest of
this project is careful: a single switch is easy to trigger by accident, so
quitting takes two confirmations (`Quit` → `Yes, quit`).

---

## 4. What confirming does

`MenuEntry.action` is an enum, not a `UnityEvent`, so the whole menu is
legible from code:

| Action | Effect |
| -------------- | ---------------------------------------------------------- |
| `PlayGame` | Loads `sceneName` if it is in the build (`SceneLookup.IsInBuild`). Monster Mash is; the other four titles still show "not part of this build yet". |
| `Recalibrate` | Clears `InputProfile` and reloads `Calibration` |
| `CycleLocale` | Advances the locale and writes `Xogo.Locale`. Inserted at runtime as the first Settings row. |
| `QuitGame` | `Application.Quit()`; on WebGL it says to close the tab instead, since `Quit` is a no-op in a browser |
| `ClosePanel` | Collapses the panel, focus returns to the panel row |

---

## 5. Navigation mapping

`MenuInputRouter` is the only thing that reads input. Per mode, matching the VR
project:

| Mode | Next | Previous | Confirm |
| --------------------- | ---------- | ----------------- | ----------------- |
| `SingleButtonHolding` | tap | tap twice | hold |
| `SingleButtonLite` | tap | *(none)* | tap twice |
| `DualButtonHolding` | primary tap | secondary press | hold primary |
| `DualButtonLite` | primary tap | *(none)* | secondary press |

The hold threshold is the player's own measured `HoldTime`; the double-tap
window is their own measured `TapDuration`, floored at `0.2s`.

**One deliberate difference from the VR original.** In the two single-button
modes, "next" is *deferred* by the double-tap window rather than fired on
release. The VR code moves immediately and lets a second tap undo it, which in
`SingleButtonLite` means the stray move happens first and you confirm whichever
item it landed on — the wrong one. Deferring costs the player their own tap gap
in latency and confirms the item they were looking at. Dual-button modes have
no ambiguity, so they still move on release.

---

## 6. Handing off from calibration

The summary screen ends with "Press `[X]` to continue" and waits.
`BindingCalibrator.ContinueRequested` fires on the next press once the state is
`Finished`, and `CalibrationFlowUI` loads `MainMenu`. **No timer** — a fixed
auto-advance would be exactly the WCAG 2.2.1 problem, and this project's whole
premise is that the player supplies the timing.

---

## 7. Editing the scene

`MainMenu.unity` was generated by `Tools/build_main_menu_scene.py`, which
exists because hand-writing 3,800 lines of scene YAML is a bad idea and because
it keeps the numbers traceable to `CalibrationPalette.cs` — it re-reads the
palette and refuses to run if the panel sizes have drifted apart.

**The output is an ordinary scene.** Everything is in the Inspector and can be
dragged around. But re-running the script overwrites those edits, so once you
start tuning the layout in the editor, stop running it and delete it.

Rounded corners come from `Assets/Art/UI/Button.png`, which is 9-sliced with a
134px border. `m_PixelsPerUnitMultiplier: 3.5` divides that down to a ~38px
radius; at the default `1` the 180px-tall compact panel would come out as a
pill.
