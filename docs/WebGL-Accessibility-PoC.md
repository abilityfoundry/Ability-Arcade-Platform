# WebGL screen-reader probe

> The diagnostic overlay described below is superseded by the production
> `WebGLAccessibilityBridge` integration. Do not attach
> `WebGLAccessibilityDiagnostics` to shipped scenes. The production bridge is
> initialized by `Narration.Initialize`, mirrors visible Flat controls into
> `#ability-arcade-accessibility`, and requires manual screen-reader validation
> on the deployed build. The historical probe steps below are retained only as
> an implementation reference.

This is an opt-in experiment for Unity **6000.3.24f1**. It has not been run in
a WebGL player with a real screen reader. The existing Quest experiment is
documented in [Unity6-Accessibility-Experiment.md](Unity6-Accessibility-Experiment.md).

## What it tests

`WebGLAccessibilityDiagnostics` creates two real Unity UI buttons and one
volume slider in a temporary Flat scene. `EventSystem` selection calls the
`AbilityArcadeAccessibility.jslib` bridge. The bridge mirrors them as native
HTML `<button>` and `<input type="range">` elements in a visually clipped,
focusable DOM group and moves DOM focus without scrolling. Unity slider changes
update the DOM range value; DOM range input updates the real Unity slider.
A Unity event writes "Tutorial step completed."
to an off-screen `role="status"`, `aria-live="polite"` region without moving
focus. Focusing a mirrored DOM control updates Unity's selected object;
activating a button calls the corresponding real Unity `Button.onClick` through the
same WebGL `SendMessage` mechanism already used by `XogoWorkerFetch.jslib`.

The probe uses **no Web Speech API and no Overtone call**. The default
`Narration` provider also does not instantiate Overtone. A manually placed
Overtone prefab or the `ABILITY_ARCADE_OVERTONE_NARRATION` rollback define would
invalidate this comparison. The DOM layer is created only when this component
is present and is removed when it is destroyed; shipped scenes are unchanged.

## Manual browser test

1. Make a temporary copy of the Flat main-menu scene. Add an empty GameObject
   named `AbilityArcadeWebGLAccessibilityPoC` and attach
   `WebGLAccessibilityDiagnostics`. Leave the scene's `EventSystem` in place.
2. Build that temporary scene for WebGL and serve it through HTTP using the
   project's WebGL template. Open it in **Safari on macOS with VoiceOver**
   enabled (Command-F5). Do not enable the Overtone rollback define.
3. The probe selects Button A, then B after three seconds. Check that VoiceOver
   speaks each button's native role and label. In browser DevTools, verify
   `#ability-arcade-accessibility-poc` contains buttons and a range input and is not
   `display:none` or `aria-hidden`.
4. Three seconds after B, listen for "Tutorial step completed." Check that B
   remains focused in the browser accessibility tree. Activating mirrored
   **Button B** repeats the event.
5. Navigate VoiceOver to a mirrored button and activate it. Confirm the browser
   console/Unity log shows `[Accessibility-WebGL] DOM activation -> Unity` and
   the matching `Unity Button A/B activated` log. Focus it without activating
   and confirm `DOM focus -> Unity`. The probe then changes Music Volume to 7;
   check the DOM range value and change it through VoiceOver to verify
   `DOM range value -> Unity`.
6. Turn VoiceOver off and repeat: the DOM controls still exist, but no OS speech
   should be heard. Confirm there is no Overtone voice or host.

Programmatic DOM focus can take keyboard focus away from the WebGL canvas;
test switching between screen-reader navigation and normal Unity controls.
Safari/VoiceOver announcement timing and repeated-message behavior are
device/browser observations, not proven by a JS simulation. The current probe
mirrors only its three test controls; real game menus, text inputs,
localization and other scenes are not integrated yet.

## Current feasibility verdict

Quest: the existing Unity hierarchy/notification adapter compiles and requests
focus and announcements, but **physical Quest validation required**. Unity's
Android support alone does not prove Horizon OS immersive reader behavior.

WebGL: the `.jslib`/DOM path compiles, passes JS syntax and simulated DOM
message-path checks. **Real WebGL build, accessibility-tree inspection and
screen-reader validation required** before claiming that Unity focus is spoken,
ARIA live announcements are heard, or assistive activation works end-to-end.

Overtone remains installed. UI control labels map conceptually to accessibility
focus; tutorial and proactive messages map to announcements. No active caller
identified in the project requires exporting a synthesized clip. Removal is
blocked by unverified Quest/VoiceOver speech and by lack of production WebGL
menu integration, not by a proven need for synthesized speech.
