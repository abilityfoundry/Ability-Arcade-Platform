# Accessibility Guidelines

**Unity 6 narration experiment:** the active default now uses OS accessibility
focus and announcements, with Overtone preserved for explicit rollback. See
[implementation, limitations and Quest checklist](Unity6-Accessibility-Experiment.md).
Quest speech is not yet verified; historical TTS descriptions below describe
the previous Overtone behavior where they differ from that experiment.

Ability Foundry builds technology for people with disabilities. In the org
website repo, the site is the portfolio. Here it is more direct than that:
**the application is the intervention.** A control a player cannot operate does
not degrade the experience, it ends the session. There is no mouse to fall back
to and often no carer able to drive it for them.

This repo is VR **and** 2D Web. Folder layout and Build Settings:
[`README-Platform.md`](./README-Platform.md). Shared calibration:
[`README-Input.md`](./README-Input.md). Script paths below that still say
`Assets/Scripts/` mean `Assets/_VR/Scripts/` after the merge.

The product's central accessibility claim is that **the player brings their own
switch and their own timing, and the game adapts to both.** On VR that claim
also lives in `Assets/_VR/Scripts/General/DynamicInputManager.cs`. On both
shells the hold/tap numbers come from `Assets/_Shared/Input/BindingCalibrator.cs`.
Everything in §1.1 exists to keep the rest of the codebase from quietly
breaking it.

**Targets.** WCAG 2.2 does not map cleanly onto world-space VR UI - there are no
CSS pixels, and "24px large text" is meaningless on a quad floating two metres
away. So we split it:

- **Contrast: WCAG 2.2 AA, no exceptions.** Contrast is a property of two colors
  and is fully portable to VR. We hold every text/background pair to 4.5:1.
- **Input, timing, and motion: the calibration contract in §1.1**, which is
  stricter than WCAG because our users are further out on the motor curve than
  WCAG's model assumes.

---

## 1. The rules

### 1.1 Input is the product, not a layer

Calibration measures the player once and hands the rest of the game four
numbers. Every interactive system must consume those numbers rather than inventing
its own.

**The four input modes** (`DynamicInputManager.InputMode`) are the product of two
independent binary decisions:

| | Can hold | Cannot hold |
| ---------------- | ------------------- | ---------------- |
| **One control** | `SingleButtonHolding` | `SingleButtonLite` |
| **Two controls** | `DualButtonHolding` | `DualButtonLite` |

`SingleButtonLite` is the floor: **one physical control, no sustained press,
double-tap to confirm.** It is not an edge case, it is the mode a player who
failed the hold measurement twice lands in automatically.

> **The rule: if a feature cannot be driven in `SingleButtonLite`, it is not
> shippable.** Not "needs a fallback later" - not shippable. A menu that needs a
> second button, a minigame that needs a held press, a dialog that needs two
> inputs at once: each of those is a player locked out of a therapy session.

**The measured constants.** These are what calibration produces, and they are
the only timing values gameplay is allowed to reason about:

| Value | Source | Range | Meaning |
| --------------------- | -------------------------------- | ------------- | -------------------------------------------- |
| `HoldTime` | measured, capped | 0.25s - 0.8s | how long *this* player can hold a press |
| `tapDuration` | measured, uncapped | any | *this* player's double-tap interval |
| `CanPerformHoldAction` | `false` after two failed holds | bool | whether hold-to-confirm is available at all |
| `HeightOffset` | gaze angle at calibration | ±1.8 | seated eye-height correction |

The cap and the floor, in `DynamicInputManager.cs:315`:

```csharp
HoldTime = ((Time.time - buttonDownTimestamp) < 0.8f) ? (Time.time - buttonDownTimestamp) : 0.8f;
if (HoldTime < 0.25f)
{
    if (!isSecondHoldAttemp) { isSecondHoldAttemp = true; /* ... */ return; }
    else { CanPerformHoldAction = false; }
}
```

Two consequences worth internalising. A player who holds for 3 seconds is
recorded as 0.8s, so long-hold ability is deliberately not rewarded with longer
requirements. A player who cannot reach 0.25s twice is moved to a Lite mode
permanently for that session - **note that the fallback for "cannot hold" is
"must double-tap"**, which is not obviously easier for a player with tremor or
spasticity. That tradeoff is unexamined and is listed in §4.

**Never write a timing literal.** `0.3f` in a new coroutine is a player-facing
threshold pretending to be a tuning constant. Derive from `HoldTime` or
`tapDuration`. Existing violations are in §3.

**Adaptive hardware is a first-class binding target, not an afterthought.** The
Xbox Adaptive Controller has explicit paths in `PlayerControls.inputactions`
(`<HID::Xbox Adaptive Controller>/hat/*`, `/button16`, `/button17`) alongside XR
controllers, gamepads, DualSense, Switch Pro, mouse, and `<Keyboard>/enter`.
Calibration works by `ApplyBindingOverride` on whatever the player actually
pressed, so **any** control the Input System can see becomes bindable. That is
the mechanism that makes an unanticipated switch work, and it only holds as long
as nothing bypasses `DynamicInputManager` to read a device directly.

### 1.2 Contrast

Unity serialises UI colors as sRGB floats. Multiply by 255 for the authored
8-bit value (`0.34117648 → 87 → 0x57`); the values in this repo are clean
integers, which confirms they are authored sRGB and can be fed straight into the
WCAG formula.

**Confirmed failures.** Each of these is a pair where one component sets both
the fill and the ink, so the pairing is certain rather than inferred:

| Foreground | Background | Ratio | Where |
| ---------- | --------------- | ---------- | ------------------------------------------------------ |
| `#FFFFFF` | `#50E6FF` cyan | **1.49:1** | `OptionButton` / `GridSettingButton`, **highlighted** state |
| `#FFFFFF` | `#9189EC` lilac | **3.00:1** | `Key.prefab`, virtual-keyboard key (login) |
| `#FF0000` | `#171717` | **4.48:1** | calibration failure text on the calibration panel |

The keyboard is worth dwelling on: at 3.00:1 it clears the threshold for
graphics but not for text, and it is the surface a player uses to type an email
address during login. The same prefab's highlighted state is `#726BBC` with
white ink at **4.62:1** - passing by 0.12.

Confirmed passing pairs, for reference:

| Foreground | Background | Ratio | Note |
| --------- | ------------------------- | ------- | ---------------------------- |
| `#FFFFFF` | `#141414` panel | 18.42:1 | body copy |
| `#FFFFFF` | `#171717` calibration bg | 17.93:1 | calibration prompts |
| `#000000` | `#82F0D5` mint highlight | 15.37:1 | |
| `#000000` | `#FFCF40` amber highlight | 14.25:1 | `CategoryButton`, highlighted |
| `#000000` | `#D1CDFF` lavender field | 13.89:1 | |
| `#FFBC39` | `#171717` | 10.68:1 | calibration hint text |
| `#47D468` | `#171717` | 9.29:1 | success indicator |
| `#FFFFFF` | `#574BD5` purple | 6.23:1 | primary button |
| `#FFFFFF` | `#6450C8` purple | 5.96:1 | `OptionButton`, normal state |

**The pattern: our bright accents cannot carry white text.** Cyan `#50E6FF`,
mint `#48D466`, amber `#FFCF40`, mint-teal `#82F0D5`, and lavender `#D1CDFF` are
all light colors. Measured against both inks:

| Accent | white ink | black ink |
| --------- | --------- | --------- |
| `#82F0D5` | 1.37:1 | 15.37:1 |
| `#FFCF40` | 1.47:1 | 14.25:1 |
| `#50E6FF` | 1.49:1 | 14.10:1 |
| `#D1CDFF` | 1.51:1 | 13.89:1 |
| `#48D466` | 1.93:1 | 10.88:1 |

Not one of them can hold white text, and every one of them is excellent with
black. **Switching the ink is a one-line change worth roughly a factor of nine.**
There is no tuning to do and no tradeoff to weigh.

Purple `#574BD5` and `#6450C8` are the only saturated brand colors dark enough
for white text.

> So: **every filled control pairs a light fill with black ink, or a dark fill
> with white ink.** Deciding fill and ink independently, in separate lines of the
> same class, is exactly how the 1.49:1 shipped.

**A light accent used as a shape, not a fill behind text, is a different
question** and usually fine. Mint `#48D466` is mostly the `HoldIndicator`
progress ring, and as a graphic it only owes 3:1 against its backdrop - it gets
9.55:1 against the `#141414` panel. Check which of the two things you are doing
before reaching for a number.

This is not a local quirk. The sibling web repo shipped white icons on `#00cc99`
at 2.08:1 - the same bright-green family, the same fill-and-ink-decided-apart
mistake, an independent codebase and a different language. See
`README-Accessibility.md` §3 in `abilityfoundry-astro-web`.

### 1.3 Highlight is the focus indicator

There is no OS focus ring in VR and no cursor. The player navigates a chain of
controls with one or two buttons, so **the highlight is the only thing telling
them where they are.** Get it wrong and the game is unusable even though every
control still works.

`BaseButton.Highlighted()` is an empty virtual - a `Debug.Log` and nothing else -
so each subclass owns its own indicator, and they disagree:

| Class | Where | Indicator |
| ------------------- | ------------------- | -------------------------------- |
| `UIButton` | menus, settings, most gameplay | `ScaleUp()` **plus** optional color |
| `CategoryButton` | AAC board | color only (readable, 14.25:1) |
| `OptionButton` | AAC board | color only (**1.49:1**) |
| `GridSettingButton` | AAC board | color only (**1.49:1**) |

`UIButton` is the pattern to copy:

```csharp
// Assets/Scripts/General/UIButton.cs:45
public override void Highlighted()
{
    ScaleUp();
    if (hasHighlightedColor) { img.color = OptionalHighlightColor; }
}
```

Geometry first, color as reinforcement. `scaleMultiplier = 1.08f` over
`transitionDuration = 0.1f` survives any contrast problem, any colorblindness,
and any display.

> **A new `BaseButton` subclass must change something other than color when
> highlighted.** Overriding `Highlighted()` with only a color swap - the AAC
> classes' mistake - produces a focus indicator that a colorblind player cannot
> see and that vanishes entirely when the color happens to fail contrast, which
> is exactly what happened (§3).

**The same rule applies to every state, not just focus.** The palette uses
green/yellow/red as a three-tier scale (`MusicButton.cs:88-110`), which is the
one scale red-green colorblind players - roughly 8% of males - cannot separate.
Every color change needs a shape, scale, icon, or text change beside it.

Note also that the base `Highlighted()` and `DeHighlighted()` each construct a
`System.Diagnostics.StackTrace(1, true)` for their log line. That fires on every
navigation step, on device, in any build where those calls survive.

### 1.4 Motion and comfort

The project's own scripts contain **no locomotion**: no teleport, no smooth
move, no snap turn, no vignette. Endless Runner is rail-based
(`CartMovement.targetSpeed = 10f`), everything else is stationary. This is a
good default and worth protecting - **adding player-driven locomotion to this
codebase means adding comfort options in the same change**, because there is no
existing vignette or teleport system to inherit.

Two systems preempt the player and both deserve care:

- **Recenter** (`RecenterCheck.cs:13,65`): gaze more than **40°** off-axis for
  **5 continuous seconds** takes over input and shows the recenter prompt. A
  player with limited neck rotation or an involuntary head posture can sit
  outside 40° at rest, and then this fires on a loop.
- **Head-stability calibration** (`HeadStabilityChecker.cs:11-16`): requires
  **3.0s** of holding still within a **5°** threshold, after a **0.5s**
  pre-settle, retrying up to **5** times before falling back to the average of
  the failed samples. There is no skip.

Both thresholds are `public` serialized fields, so they are tunable per scene in
the Inspector - but **not by the player at runtime**, which is where they would
need to be adjustable to actually help.

### 1.5 Text

Every gameplay canvas is **world space** (`m_RenderMode: 2`) with
`m_UiScaleMode: 0`. `m_fontSize` is therefore in **metres, not pixels**, and
observed values run `0.15` (`BackButton.prefab:95`) to `10` (Calibration).

Pixel minimums do not transfer. **The metric that matters is angular size**, and
`m_fontSize` alone cannot tell you it - a `0.15` label 0.5m from the eye and a
`0.5` label 3m away are different sizes to the player. So:

- Judge text **in the headset at the distance it is actually placed**, never in
  the Scene view.
- Changing a canvas's distance from the camera is a text-size change. Re-check
  the labels on it.
- There is no player-facing text-size setting (§4).

### 1.6 Narration

`GameManager.isTTSOn` defaults to **`true`**, so the narrator is on for a
first-time player and is the primary accommodation for low-vision users.

What it speaks is **not** the visible label. `BaseButton` declares:

```csharp
// Assets/Scripts/General/BaseButton.cs:14
public new string tag;
```

That `new` deliberately shadows Unity's `Component.tag`, so this is an
author-supplied narration string per button, set in the Inspector, and
`OvertoneManager.cs:23` speaks it:

```csharp
await ttsPlayer.Speak(GameManager.currentButton.GetComponent<BaseButton>().tag);
```

The design is sound - it lets narration read "Press the button at the correct
time to squeeze out the juice" where the label just says "Play". But it is a
**second source of truth with nothing enforcing it**, and it is only 63.5%
populated (§3).

> **Every `BaseButton` you add needs its `tag` filled in.** Empty is not a
> default, it is silence. And when you edit a visible label, edit the narration
> string in the same commit - nothing will tell you they diverged.

Beware the shadowing when writing code: `myBaseButton.tag` is the narration
string, `myBaseButton.gameObject.tag` and `CompareTag(...)` are the Unity tag.
Two different values, one identifier.

### 1.7 Language

Player-facing copy goes through `XogoCopy` / `XogoCopyCatalog` (en, zh-Hans,
zh-Hant, ja, es). There is no Unity Localization package and no Addressables
string table — Quest builds look up a dictionary in the player. Details:
[`README-Localization.md`](./README-Localization.md).

The Settings **Language** row is injected at runtime into `SettingPanel`
as its own button (before **AR/VR**). The five settings controls share the
original panel width so they stay inside the background. Confirm cycles the
five locales. That is required: a one-button player cannot operate a dropdown.

**The rule: new player-facing strings are catalog keys, not string literals.**
When you edit a visible label, edit `BaseButton.tag` in the same change so the
narrator stays in the same language. Native locale names (`简体中文`,
`日本語`, `Español`) stay written in their own script so a player who is in
the wrong language can still find theirs. English word-art images (Music Cafe
Good/Great/Perfect, Click to Start, Monster Mash Start) have locale variants
under `Assets/_Shared/Localization/WordArt/` and swap with the language.


---

## 2. Verifying your work

**Be aware of what does not exist.** There is no accessibility linter, no
automated audit, and nothing gating the build. The web repo fails its build on a
contrast regression; this repo cannot. Every check below is manual or a script
you run deliberately, so the discipline has to come from the reviewer.

### Contrast audit

`Tools/a11y_contrast.py` has two modes and needs nothing but Python 3.

**Audit the pairs the code declares.** Several button classes declare a fill and
its label color as sibling fields (`normalBgColor` / `normalTextColor`,
`highlightedBgColor` / `highlightedTextColor`). Those are unambiguous pairs, so
they can be checked with zero guesswork:

```
$ python3 Tools/a11y_contrast.py
declared fg/bg pairs checked: 8
below 4.5:1: 2

   1.49:1  #FFFFFF on #50E6FF   highlighted  Assets/Scripts/OpenBoardAAC/GridSettingButton.cs
   1.49:1  #FFFFFF on #50E6FF   highlighted  Assets/Scripts/OpenBoardAAC/OptionButton.cs
```

It exits non-zero on any failure, so it is ready to gate CI whenever this repo
gets any. Two of eight pairs currently fail; both are the bug in §3.

**Check a pair before you author it.** Pass two hex colors:

```
$ python3 Tools/a11y_contrast.py ffffff 48d466
#FFFFFF on #48D466  1.93:1   body(4.5) FAIL   large/icon(3.0) FAIL

$ python3 Tools/a11y_contrast.py 000000 ffcf40
#000000 on #FFCF40  14.25:1   body(4.5) PASS   large/icon(3.0) PASS
```

**What it cannot do.** It only sees pairs declared together **in C#**. The vast
majority of this project's colors live in scene and prefab YAML, where a text
element's color and its background sit in different objects and pairing them
means resolving the hierarchy. It deliberately does not guess: a tool that
enumerated all 265 opaque colors authored in this repo would report tens of
thousands of combinations that never touch, and a report that is mostly noise
teaches people to close it.

So the YAML side stays manual. Use query mode on the two colors you are about to
put together - that is the check, and it takes five seconds. The failing pairs in
§1.2 were found this way and then confirmed by opening the component that sets
both the fill and the ink.

### Manual checks, do these every time

Automated tooling catches almost nothing here. These do, and the first one is
worth more than the rest combined:

1. **Play your change in `SingleButtonLite`.** One control, no holding,
   double-tap to confirm. This is the mode the most disabled player is in and
   the one nobody tests. If you cannot complete your feature, it is not done.
2. **Navigate onto every new control with a button, never by clicking it.**
   Clicking directly is the one interaction no player has, and it is the only
   one that never shows you the highlight. Squint at the screen: can you tell
   which control is selected? Now imagine the color change is not there.
3. **Play it with the narrator on** - it is on by default. Focus every new
   control. Silence means an empty `tag`.
4. **Put the headset on and sit down.** Read every label from the seated eye
   height the game assumes (`GameManager.cs:147` bakes in ~1.6m). Text judged in
   the Scene view is judged at the wrong size.
5. **Hold still for the head calibration, then deliberately fail it.** Move
   during the 3s window. Confirm you can still reach the main menu, five
   attempts later.
6. **Sit outside 40° of forward for 6 seconds.** Confirm the recenter takeover
   is escapable and does not immediately re-fire.
7. **Check every color you changed against §1.2**, and confirm the state it
   indicates is also indicated by something that is not color.
8. **If you touched copy or Settings, cycle Language with one button.** Confirm
   the five locales, that CJK is not tofu, and that `BaseButton.tag` matches
   the visible label.

---

## 3. Bugs we have actually shipped

Real, verified failures in this codebase. They rhyme; read them before adding UI.

### High Contrast Mode does nothing at all, silently

The toggle exists, is labelled in `Setting.unity`, has a narration string, flips
a property, and raises an event that reaches a handler. The handler calls the
method that changes nothing:

```csharp
// Assets/Scripts/General/UIButton.cs:65
private void UpdateUIColor(bool isColorEnhenced)
{
    if (isColorEnhenced)
    {
        // Apply high contrast colors
    }
    else
    {
        // Restore default colors
    }
}
```

Every layer works except the last one. And the player gets no feedback that the
toggle did anything, because the label does not update either -
`UpdateContrastText.cs` reads the value **only in `Awake()`** and never
subscribes to `OnContrastChanged`:

```csharp
// Assets/Scripts/Accessibility/UpdateContrastText.cs:11
private void Awake()
{
    txt = this.GetComponent<TextMeshProUGUI>();
    if (GameManager.instance.isColorEnhencedMode)
        txt.text = "High Contrast:" + "\n" + " ON";
    else
        txt.text = "High Contrast:" + "\n" + "OFF";
}
```

So a player who needs high contrast finds the setting, activates it, and
observes nothing whatsoever: same colors, same label. `UpdateFocusText.cs` has
the identical `Awake`-only shape, so Focus Mode's label is stale in the same way
(its effect is at least real - see the next entry for how real).

This is worse than not shipping the toggle. A missing feature is a known gap; a
setting that appears inert converts it into "I tried the accessibility options
and this software cannot help me."

> **Lesson:** two separate omissions - an unimplemented effect and a label that
> never refreshes - combined into total silence, and each looked minor alone.
> Wire the terminal effect first and the toggle last, and drive state labels off
> the change event, never off `Awake`.

### Focus Mode cannot affect the UI it appears to target

Focus Mode desaturates to `0.7`, and it does it like this:

```csharp
// Assets/Scripts/Accessibility/RecursiveMaterialUpdater.cs:30
if (mat != null && mat.HasProperty("_Desaturation"))
```

Unity's default UI shader has no `_Desaturation` property, so **every UI element
is silently skipped**. The feature desaturates 3D scenery only. For a player
using it to reduce visual competition while reading a menu, the menu is the one
thing that does not change.

> **Lesson:** `HasProperty` guards turn a missing-shader bug into a no-op that
> logs nothing. If a visual feature is meant to cover UI, assert that it reached
> at least one UI material.

### The AAC board's focus indicator is invisible

Two independent mistakes stacked, and either one alone would have been survivable.

**First**, `OptionButton` overrode `Highlighted()` with a color swap and dropped
the scale change that `UIButton` uses:

```csharp
// Assets/Scripts/OpenBoardAAC/OptionButton.cs:58
public override void Highlighted()
{
    if (bgImage) bgImage.color = highlightedBgColor;
    if (txt)     txt.color     = highlightedTextColor;
}
```

It does not call `base.Highlighted()` - which would not have helped, since the
base is an empty log - so the highlight became color-only.

**Second**, the color it swaps to fails against its own label:

```csharp
// Assets/Scripts/OpenBoardAAC/OptionButton.cs:23
public Color normalBgColor        = new Color32(100,  80, 200, 255);  // #6450C8, white ink: 5.96:1
public Color highlightedBgColor   = new Color32( 80, 230, 255, 255);  // #50E6FF, white ink: 1.49:1
public Color normalTextColor      = Color.white;
public Color highlightedTextColor = Color.white;
```

The normal state is fine at 5.96:1. The fill was brightened for emphasis while
the ink stayed white, two lines apart in the same block. `GridSettingButton` has
the identical pair.

So on the AAC board the only signal of which cell is selected is a color change
to a state whose label sits at 1.49:1. **This is the surface where a
mis-selection is a wrong utterance in someone's voice**, reached by a player
navigating with a single switch and no cursor.

Nothing caught it. There is no automated check, the buttons look correct in the
Editor where nothing is highlighted, and a sighted developer clicking directly on
a cell never observes the highlight state at all.

> **Lesson:** this is the same bug the web repo shipped as an invisible focus
> ring on its call-to-action panels - a focus indicator that was structurally
> unobservable to both the tooling and the developer. The fix there and here is
> the same: never let the indicator be color alone, so that a contrast mistake
> degrades it instead of deleting it.
>
> `CategoryButton`, one file over, gets the color half right - amber with
> **black** text, 14.25:1 - and is still color-only.

### The calibration progress ring teaches the wrong duration

During the hold-measurement step the ring fills against a hardcoded constant,
while gameplay fills it against the measured value:

```csharp
// Assets/Scripts/General/BaseButton.cs:123-127
if (... == SettingState.Finished)
    progressCircle.fillAmount = DynamicInputManager.timePressed / DynamicInputManager.HoldTime;
else if (... == SettingState.SettingHoldingTime)
    progressCircle.fillAmount = DynamicInputManager.timePressed / 0.5f;
```

A constant is unavoidable here - during measurement there is no `HoldTime` yet.
But `0.5f` sits mid-band in the 0.25s-0.8s range, so the ring completes at 0.5s
regardless of what the player actually does. A player who releases when the ring
looks full is recorded at ~0.5s whether or not they could have held longer, and
a player who can only manage 0.3s sees a ring that never fills and no
explanation. **The one screen whose entire job is to teach the player how long
to hold is showing them a number that is not theirs.**

> **Lesson:** placeholder constants in a measurement UI become the measurement.
> Show elapsed time or a target derived from the band, not a midpoint that
> looks authoritative.

### Calibration is measured carefully and then thrown away

`GameData` has the schema for it:

```csharp
// Assets/Scripts/MobileApp/GameData.cs:189
public string primaryDevice = "";
public string secondaryDevice = "";
public bool CanPerformHoldAction = false;
public float HoldTime = 0f;
public float tapDuration = 0f;
```

Nothing in `Assets/Scripts/` ever writes to or reads from those five fields -
grep for `gameData.HoldTime` and the result is empty. `DynamicInputManager` is
`DontDestroyOnLoad`, so the values survive scene changes within one run and are
gone on quit. Worse, `DynamicInputManager.cs:1069` calls
`ResetToDefaultBindings()` on entering the Calibration scene, so revisiting it
discards a working setup.

The player most dependent on calibration is the one for whom performing it is
most expensive, and they redo it every single launch.

> **Lesson:** a persistence schema with no read or write path reads, to everyone
> after you, as a solved problem. Either wire it or delete the fields.

### "Perfect Hit!" is red

```csharp
// Assets/Scripts/MusicCafe/MusicButton.cs
case 1: feedbackText = "Good Hit!";    feedbackColor = Color.green;  break;
case 2: feedbackText = "Great Hit!";   feedbackColor = Color.yellow; break;
case 3: feedbackText = "Perfect Hit!"; feedbackColor = Color.red;    break;
```

The best outcome is rendered in the color the rest of the codebase uses for
failure (`DynamicInputManager` paints calibration errors red, `CartGameManager`
flashes red on damage). The text is correct, so this is not a color-only signal
- it is worse in one respect, a color that actively contradicts the text.

Green/yellow/red as a three-tier scale is also the exact palette red-green
colorblind players cannot separate.

> **Lesson:** pick feedback colors from a scale that survives being
> desaturated, and never reuse the error color for a success state.

### An unbraced `if` swallows two statements

```csharp
// Assets/Scripts/General/DynamicInputManager.cs:697
case InputMode.DualButtonHolding:
    if (isSecondaryOneClick)
        MoveLast();
        isSecondaryOneClick = false;
        isOneClick = false;
```

Only `MoveLast()` is guarded. Both assignments run unconditionally, so a pending
primary single-click can be cleared by a secondary release that was never
supposed to touch it. The indentation states an intent the compiler does not
honor, in the exact state machine that defines what every button in the game
does.

> **Lesson:** brace every `if` in `DynamicInputManager`. This file decides
> whether a player can operate the product.

### A third of narration strings are empty

Across `Assets/Prefabs/` and `Assets/Scenes/`, `BaseButton.tag` appears **468**
times and **171 are empty - a 63.5% fill rate.** With the narrator on by
default, roughly one focusable control in three announces nothing.

The AAC hub scenes are the worst: `HomeStreet2`, `HomeStreet`, `HomeHouse`, and
`HomeApartment` each have **4 filled and 18 empty**. Where strings do exist they
are good (`"Press the button at the correct time to squeeze out the juice"`), so
this is a data gap, not a design one - which is why it has stayed open.

> **Lesson:** an optional-looking string field will be left blank at scale.
> Silence needs to be loud in the Editor - a validation pass over prefabs, or a
> warning on `Awake` in development builds.

---

## 4. Known gaps

An honest list. Most of these need a decision or a person, not a patch.

### Needs a person, not a patch

- **No disabled player has been observed using this build.** Every claim in this
  document is read out of source or computed from serialized values. The
  calibration flow's central premise - that measuring `HoldTime` and
  `tapDuration` once produces comfortable controls - has not been checked
  against a person with a motor impairment. An afternoon of that would be worth
  more than everything else on this list.
- **The Lite-mode tradeoff is unexamined.** A player who cannot hold for 0.25s
  is required to double-tap instead. For tremor or spasticity that may be
  harder, not easier. Nobody has tested which direction that goes, and the
  fallback is automatic and silent.
- **`0.25s` and `0.8s` are unsourced.** They bound what the product believes a
  human hand can do. No clinician signed off on them and no comment says where
  they came from.
- **Narration strings need a review pass by someone who has heard them.** They
  are prose read aloud, and 297 of them exist with no consistency in length,
  tense, or whether they describe the control or the action.

### Would be genuinely useful

- **Persist calibration.** The single highest-value fix in this document. The
  schema exists; §3 has the detail.
- **Put World Tour's ground arrows into highlight navigation.** World Tour's own
  UI is fine - answer, options, next, and quit are `BaseButton`s driven by the
  normal navigate-and-confirm path, like any menu. The exception is the panorama's
  ground arrows: `StreetViewArrowInteract` is not a `BaseButton`, so it never
  enters the highlight list. It takes `IPointerClickHandler` clicks, which needs
  a pointer to aim, or a gaze dwell of `gazeStartDelay 0.2s` +
  `gazeHoldDuration 0.8s`. A player navigating purely by highlight-and-confirm has
  no third option. It is the only file under `Assets/Scripts/` that implements
  `IPointerClickHandler` rather than going through `BaseButton`, so panorama
  locomotion is the one place where that pattern appears - worth fixing before the
  pattern spreads. The dwell is also independent of the head-stability values
  calibration already collects.
- **A player-facing recalibrate control that does not enter the Calibration
  scene**, since entering it wipes the bindings.
- **Let the player adjust what is currently Inspector-only:** head-stability
  thresholds, the 40°/5s recenter trigger, and a skip for the 3s stillness
  requirement.
- **Text size and UI scale have no setting at all**, and world-space canvases
  make this harder than a font-size slider - it needs canvas distance and scale
  together.
- **No captions.** No subtitle or caption code exists in `Assets/Scripts/`.
  Coin pickups, obstacle collisions, and note hits are audio-only.
- **No haptics anywhere** - grep for `SendHapticImpulse` or `haptic` in
  `Assets/Scripts/` returns nothing. On hardware that has rumble, this is an
  unused output channel that could carry the confirmations currently sent only
  as color.
- **No difficulty or speed control except Music Cafe's Easy Mode**
  (`requiredTimeScale` 1.0 ↔ 1.5), which does not persist. Endless Runner's
  `targetSpeed = 10f`, cloud `speed = 2.0f`, and raindrop `fallSpeed = 5f` are
  Inspector constants.
- **Session data records `reactionTime` and `accuracy` but nothing consumes
  them.** The measurements for adaptive difficulty are already being collected.
- **No accessibility check gates anything.** No linter, no test, no CI step. The
  contrast script in §2 is run by hand or not at all.
- **`Assets/Scripts/GeoGuessr/` is an empty directory**, and
  `Assets/Scripts/Calibration/HoldFinished.cs` is a class with empty `Start` and
  `Update`. Both read as unfinished work to anyone new.
- **The vendored UAP (Unity Accessibility Plugin) is not wired to any game UI.**
  It sits in `Assets/All Assets/UAP/` with no `AccessibleButton` or
  `AccessibleLabel` component in any gameplay prefab or scene. Either adopt it
  or remove it; right now it looks like screen-reader support exists.
