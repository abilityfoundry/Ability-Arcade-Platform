# Accessibility Guidelines

Ability Foundry builds technology for people with disabilities. These are
deliberately the same requirements as `docs/README-Accessibility.md` in the
`abilityfoundry-astro-web` repo, because a player should not get a weaker
product depending on which of our codebases they happen to be using. The VR
project keeps its own longer version at `docs/README-Accessibility.md`.

The product's central claim is that **the player brings their own switch and
their own timing, and the game adapts to both.** That claim lives in
[`README-Input.md`](./README-Input.md). This document is the rest of the bar:
contrast, focus, motion, text, and how to check a change.

**Target: WCAG 2.2 Level AA.**

---

## 1. The rules

### Contrast

| What | Minimum |
| ------------------------------------------- | ------- |
| Text | 4.5:1 |
| Large text (≥24px, or ≥18.66px bold) | 3:1 |
| Icons, borders, focus indicators, UI bounds | 3:1 |

Every label in both scenes is 43.2px or larger against a 1920×1080 reference, so
WCAG only demands 3:1 of them. **We hold text to 4.5:1 anyway**, matching the
web repo, which lands at 7.11:1 worst case. Cheap to keep, and it survives
someone later reusing a colour at a smaller size.

As in the web repo, **these numbers are asserted, not asserted-to**:
`Tools/a11y_contrast.py` reads the colours out of `CalibrationPalette.cs`,
composites translucent layers, and checks every pair the app actually renders.
Run it rather than trusting a figure typed into a document.

The menu colours were chosen against that script rather than copied from the VR
project. The VR panels are `#1A164D`, which sits at **1.10:1** against this
project's near-black background — effectively invisible. The replacements are
the nearest indigos that clear both thresholds at once:

| Surface | Colour | Against | Ratio |
| ------------------ | --------- | ---------------- | ------ |
| Panel, resting | `#5B50E0` | page `#171717` | 3.13:1 |
| Panel, focused | `#6E64E8` | page `#171717` | 3.97:1 |
| Row | `#14122E` | open panel | 4.02:1 |
| White panel title | `#FFFFFF` | focused panel | 4.52:1 |
| White row label | `#FFFFFF` | row | 18.17:1 |

### Focus and highlight

Every interactive element needs a visible indicator, and **it must not be colour
alone**. The web repo gets this from one global `:focus-visible` outline rule;
Unity gives you nothing equivalent, so it has to be built.

In the menu it is built, and it is deliberately not colour: a focused panel
grows from `288×384` to `960×480`, and a focused row scales to `1.08` and
reveals its radial hold ring. The panel fill does brighten on focus, but only
by 1.27:1 against the resting fill — far too little to carry the signal, which
is why the size change is the primary cue and not a garnish.

**The calibration screen still has no focus indicator.** It does not strictly
need one — it prompts for a specific action rather than offering a choice — but
`CalibrationButton.SetHighlighted()` is never called there.

### Motion

The web repo honors `prefers-reduced-motion` globally. Unity has no equivalent,
and this project has no reduced-motion setting, so every animation is
unconditional: `CalibrationButton.ScaleRoutine` (0.1s), the radial `fillAmount`
sweep, and `MenuPanel.Transition` (0.3s size, 0.1s fade). The panel tween is
the largest movement in the project by a wide margin and is the first thing a
reduced-motion setting should switch off — `MenuPanel` already collapses to an
instant state change when `tweenDuration` is `0`, so the hook is there.

Never make motion the only carrier of meaning. The panel animation is safe on
that count: the end state differs from the start state in size and content, not
just in having moved.

### Text

- Body text ≥18px equivalent. Comfortably met: nothing is below 48px reference.
- **Left-align running copy.** Centering gives every line a different starting
  position, which is measurably harder to track for readers with dyslexia or low
  vision. Centering a 2–4 word label is fine. The scene is currently
  inconsistent about this; see §3.
- Uppercase for short labels only. Note that `FormatButtonName()` upper-cases
  every bound control name (`"/Keyboard/enter"` → `"ENTER"`), which is
  appropriate for a key cap and should not spread to sentences.

### Targets and pointers

- Touch targets ≥44×44px. Met with room to spare: `ButtonSize` is 480×240
  reference px.
- **Never make colour the only signal.** The retry state currently gets this
  right by accident of good design: `HandleHoldTooShort()` both recolors the
  label *and* reveals the `RetryHint` line, so the message survives if the
  colour is missed.

---

## 2. Verifying your work

```bash
python3 Tools/a11y_contrast.py            # audit every rendered pair
python3 Tools/a11y_contrast.py ffffff 574cd5      # check one pair
python3 Tools/a11y_contrast.py ffffff 171717 0.16 # composite at alpha, then check
```

Exit code is non-zero when a pair is below the minimum for its role, so it can
gate a build the way `npm test` does on the web side. If you add a colour
combination to the scene, add it to `PAIRS` in the script — the audit is only
as honest as that list.

By hand, every time:

- Play the whole flow using **only one key**, never holding it longer than a
  quarter second. That is `SingleButtonLite`, and it is the mode a real player
  with limited strength lands in. **Then keep going into the menu in that
  mode**: open Games, reach every row, and get back out. If you cannot leave a
  panel, the panel is missing its `ClosePanel` row. See
  [`README-MainMenu.md`](./README-MainMenu.md).
- Then play it with **one key and long holds**, and confirm the progress ring
  matches what the copy asks for, on the calibration buttons *and* on the menu
  panels and rows.
- Check that the menu still fits when a panel is open: logo, one 576px-tall
  panel, status line and hint bar all have to coexist in 1080 reference px.
- Resize the window to a phone-shaped aspect ratio and confirm nothing clips —
  the canvas matches width and height equally (`0.5`), so extreme ratios crop
  both ways.
- Read every string out loud. If it names a control that the player did not
  bind, the label logic is wrong. Switch language in Settings (confirm on
  **Language**) and confirm the first calibration screen, the hold prompt, and
  the menu titles all change — and that you do not see English flash before the
  translation. See [`README-Localization.md`](./README-Localization.md).
- Open `MainMenu.unity` directly, without going through calibration.
  `MenuInputRouter` falls back to `SingleButtonHolding` with the full binding
  list, so any key should drive it. If it does not, the fallback broke.

---

## 3. Bugs we have actually shipped

The three contrast figures below are the current output of the audit script;
run it for up-to-date numbers rather than quoting these.

- **The retry label is nearly invisible: 1.54:1.** `CalibrationButton.FlagRetry()`
  sets the label to `CalibrationPalette.TextError` (pure `#FF0000`) while it
  sits on `ButtonFill` `#574CD5`. White on that fill is 6.18:1, so the label
  gets *harder* to read at the exact moment it is reporting a problem. The
  accompanying `RetryHint` line is fine (`#FF3333` on the panel, 4.93:1), which
  is the only reason the step is still usable. Fix the button label, not the
  hint.
- **Button edges are marginally under the non-text minimum: 2.90:1.**
  `ButtonFill` `#574CD5` against `PanelBackground` `#171717` needs 3:1. It is
  close enough that a small lightening of the fill clears it.
- **The text-chip highlight is 1.63:1 against the panel.** `DynamicButtonLabel`
  falls back to a `<mark>` chip at white 16% alpha when a device has no glyph.
  It also bolds the text, so it is not colour-only and the text on it is 11.03:1
  — but as a highlight it is close to invisible.
- **The hold panel centers all three of its sentences.** Every other panel is
  fine — the opening line and both numbered lines on the second-button panel
  are left-aligned, and the short centered labels (`"Done"`, `"Skip"`,
  `"Step 1/4"`, `"All set!"`) are within the rule. But `"Hold [icon] as long as
  you comfortably can"`, `"You can now release the button"` and `"That was very
  short - try holding a little longer"` (49 chars) are all
  `m_HorizontalAlignment: 2`. At 76.8px they wrap, which makes them exactly the
  centered-paragraph case the rule above exists to prevent. Translated strings
  are often longer, so wrapping there is worse.
- **No focus indicator on the calibration screen**, per the section above. The
  menu has one; the calibration buttons still never call `SetHighlighted()`.

---

## 4. Known gaps

- **Nothing survives a relaunch.** `InputProfile` carries values across scene
  loads, but they are static fields, not `PlayerPrefs`. See
  [`README-Input.md`](./README-Input.md).
- **No reduced-motion setting.** Unity has no `prefers-reduced-motion`. The
  hook is `MenuPanel.tweenDuration = 0`.
- **No narration.** The VR project has TTS on by default; there is no
  equivalent here, and the web platform has `speechSynthesis` available for
  free.
- **7 of the 147 live bindings still have no glyph** and render as a bold text
  chip. Detail in [`README-Input.md`](./README-Input.md).
