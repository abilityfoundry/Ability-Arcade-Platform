# Unity 6 accessibility narration experiment

Target: Unity **6000.3.24f1**, primarily Android / Meta Quest. Physical Quest
behavior is **NOT TESTED**. This is an explicit experimental provider switch,
not evidence that Horizon OS can read immersive Unity content.

## Before-change inventory

All paths below are relative to `Assets/_VR/Scripts/`.

- **A — UI focus:** `General/Narration.SpeakCurrentButton`, called by
  `General/GameplayInput`, `General/GameManager.BufferButton/ReleaseBuffer`,
  `General/UIButton` panel navigation, `Login/AddAccountButton`,
  `Login/ProfileButton`, and Monster Mash `Colors`, `Door`, `Jelly`, `Pot`,
  `Potion`, `PotGameManager`. These speak the current `BaseButton.tag`.
- **A — archived AAC focus:** `AAC/Archived AAC/` panel, item, sidebar,
  side-option and functional-button scripts use the same entry point.
  No archived code was rewritten.
- **B — tutorial announcement:** `Calibration/ReadTutorial.startReading`
  builds prose from `DynamicButtonIcon` / input button names, then calls
  `Narration.SpeakAndWait`.
- **B — archived prompt:** `archive/SaveGameManager` calls
  `Narration.Speak("Select your profile:")`.
- **C — arbitrary application-controlled TTS:** Overtone's `TTSPlayer` can
  synthesize an AudioClip, but no active business caller found here needs an
  exported/generated clip rather than accessibility speech.
- **D — legacy direct entry:** `Others/OvertoneManager.ReadText` directly calls
  `TTSPlayer.Speak`. No live C# or serialized scene/prefab call to this method
  was found. It is preserved, but the experiment does not create its host.
- **Initialization/settings:** `GameManager.Awake` instantiated the Overtone
  prefab. `SwitchNarrator` / `Narration.SetEnabled` and `PlayerSave.settings.ttsOn`
  control the existing player preference.

## Runtime paths

Default (no extra scripting define):

`Existing GameManager/EventSystem focus → Narration → real control AccessibilityNode
→ SendLayoutChanged(node) / SendScreenChanged(node) → OS screen reader`

`Tutorial / informational message → Narration.Speak or SpeakAndWait
→ SendAnnouncement(text) → OS screen reader`

No temporary announcement nodes, focus diversion, synthetic voice or fallback.
Repeated requests for the same control/label/state are suppressed. Actual OS
focus callbacks are logged separately from requests. OS activation invokes the
existing button action; slider increment/decrement and toggle actions update the
real controls. Existing calibrated navigation remains in place.

The adapter maps live BaseButtons and uGUI Selectables, hides inactive/transparent
controls, refreshes localized labels and values, and projects world-space bounds
to node frames. Custom narrator/contrast/desaturation buttons with corresponding
persistent callbacks are exposed as toggles. Generic input values (especially
passwords) are not read. Rich-text tags are stripped; existing spoken labels
remain preferable to icon markup. Controls without BaseButton/Selectable are
not automatically covered. This is not a full accessibility-tree redesign.

## Settings and limitations

- Both the in-game narration preference and OS screen reader must be enabled.
- This code never forces `screenReaderStatusOverride` or enables an OS reader.
- Turning narration off detaches this adapter's hierarchy and stops new
  announcements. It does not disable the OS reader or promise to cancel speech
  already queued by the OS. Use existing game input to turn narration back on;
  the detached toggle is not available through this hierarchy while off.
- An existing hierarchy owned by another feature is not replaced silently.
- `SendAnnouncement` exposes no completion callback. `SpeakAndWait` now means
  submission completed, not audible speech completed. The old TTSPlayer also
  returned after starting its AudioSource, not after playback. Tutorial's
  0.5-second duplicate-submission guard remains; OS speech scheduling is unproven.
- New proactive game messages can use `Narration.Speak`. No new game feedback
  messages were invented for this experiment.
- The small control scan runs every 0.25 seconds; headset performance and
  world-space cursor alignment should be checked during the smoke test.

## Overtone and rollback

`Assets/Overtone/**`, voice models, Android/desktop libraries,
`Assets/Prefabs/Overtone.prefab`, and `OvertoneManager.cs` remain unchanged.
The legacy implementation in Narration is retained. No assets/package settings
were removed, and the model may still be included by Unity's Resources packaging.

To roll back explicitly, add **ABILITY_ARCADE_OVERTONE_NARRATION** to the target's
Scripting Define Symbols and restart Play Mode/rebuild. GameManager then
instantiates the same existing Overtone prefab and Narration takes its legacy
path. Remove the define and restart to return to Unity Accessibility. Do not
change providers in a running session. A scene manually containing an Overtone
demo/player is outside the adapter; do not add one to the experimental test scene.

## Exact API verification / platform scope

Signatures were checked against the installed editor's
`Contents/Resources/Scripting/Managed/UnityEngine/UnityEngine.AccessibilityModule.xml`
and compiled against its DLLs: `AccessibilityHierarchy.AddNode`, node
`label/role/value/state/frameGetter/invoked/focusChanged`,
`AssistiveSupport.activeHierarchy/isScreenReaderEnabled/screenReaderStatusChanged`,
and the notification dispatcher's `SendScreenChanged`, `SendLayoutChanged`,
`SendAnnouncement`.

Unity 6.3's [AssistiveSupport documentation](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Accessibility.AssistiveSupport.html)
lists Android 8+, iOS, macOS Player and Windows Player. Windows therefore uses
the same documented OS-reader API, **not a new Windows TTS implementation**.
Windows speech is NOT TESTED. Android support does not establish Horizon OS
immersive compatibility. Editor, WebGL and unlisted runtime platforms are
explicitly unavailable, logged, and never fall back to Overtone.

## Small headset diagnostic

1. In a temporary test scene (or temporary copy of Calibration with its XR rig,
   EventSystem and TMP resources), add `UnityAccessibilityDiagnostics` to an
   empty root object. No shipped scene was modified to enable this component.
2. Use the default provider, narration setting on, and a Development Android
   build. Do not enable the Overtone rollback define.
3. On entry, a small world-space panel with Button A, Button B and a volume
   slider appears in front of Camera.main. It runs A → B → welcome announcement
   → slider 7 → A → B, with three seconds between steps. Relaunch to repeat.
4. Read `[Accessibility]` lines in logcat. Confirm OS screen-reader detection,
   `Hierarchy active`, focus requests, and **OS focus confirmed** events. A
   focus-request log alone is not proof of speech.
5. Listen for Button A then B, without duplicate voices. At the welcome
   announcement, OS focus must remain on B. The diagnostic also logs that
   application focus did not change; verify OS focus separately.
6. Verify the slider role/value, including OS increment/decrement. Try OS
   activation of A/B, then navigate a real game menu.
7. Disable the OS reader and rerun/restart: no narration; detection/unavailable
   logs. Re-enable it and repeat. If Horizon OS exposes no working reader,
   record that as a failed replacement experiment, not a reason to force status.
8. Disable the in-game preference: no new app speech/hierarchy. Restore with
   existing game input. Confirm no Overtone host or speech in either case.

## Validation / acceptance

Focused tests: `UnityAccessibilityNarrationTests` covers button metadata,
disabled state, changing slider values, toggle state, hidden controls,
rich-text stripping and password non-disclosure. Run this fixture in Unity's
EditMode Test Runner. No gameplay E2E is required.

Static C# checks use Unity's existing compiler response files and actual project
references, with outputs in /tmp. Android/Windows define checks are managed-code
checks, **not APK/IL2CPP or Windows player builds**. Device speech, OS focus,
Quest frame alignment and timing remain NOT TESTED until the checklist passes.

Implementation validation: Editor runtime assembly, Android-symbol runtime
assembly, Windows-symbol runtime assembly and Editor/test assembly all compiled
with zero errors. The seven new EditMode cases were compiled but **not executed**;
the already-open Editor's UI was slow, so no long Editor automation was pursued.
SHA-256 comparison of all 105 baseline Overtone/vendor/prefab/manager files found
no changes. Static checks confirmed the announcement method has no focus/node
creation calls and the Unity adapter has no Overtone calls.

Until then: UI focus, tutorial and proactive announcements are **PARTIAL**
replacements; Overtone is **POTENTIALLY REMOVABLE**, never REMOVABLE yet.
