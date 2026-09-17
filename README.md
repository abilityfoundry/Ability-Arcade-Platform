# Xogo Game Platform

**Empowering Accessible Play. Building Inclusive Realities.**

Xogo is Ability Foundry's open-source game platform for players with limited
mobility. Every experience is playable with **one or two buttons** — no
reaching, no precise pointing, no simultaneous inputs.

This repository is **one Unity project, two shells**:

| Shell | Folder | Ships as |
| ----- | ------ | -------- |
| **VR / Quest** | `Assets/_VR/` | Headset build |
| **2D Web / desktop** | `Assets/_Flat/` | WebGL (Netlify) and standalone |
| **Shared** | `Assets/_Shared/` | Both — copy, calibration, Monster Mash art |

This README is the map. Per-system notes live under [`docs/`](docs/).

---

## The constraint

The player supplies their own switch and their own timing, and the game adapts
to both. That is the architecture, not a feature module.

**`SingleButtonLite` is the bar** — one control, no sustained press, double-tap
to confirm. If a feature cannot be driven in that mode, it is not done.

The four modes, the hold/tap measurement, and which script is allowed to read
devices: [`docs/README-Input.md`](docs/README-Input.md).

---

## Games

| Game | VR | 2D Web |
| ---- | -- | ------ |
| **Monster Mash** | yes | yes |
| **Music Café** | yes | yes |
| **Cloudy Garden** | yes | not ported |
| **Endless Runner** | yes | not ported |
| **World Tour** | yes | not ported |

How a session starts, and which scenes to tick in Build Settings:
[`docs/README-Platform.md`](docs/README-Platform.md).

---

## Requirements

- **Unity 2022.3.62f2**
- Built-in Render Pipeline (URP is installed as a vendor dependency, not active)
- Input System `1.7.0`

VR also needs XR Interaction Toolkit / OpenXR. 2D Web needs Localization +
Addressables (Unity Localization's dependency). Details in the platform doc.

```bash
gh repo clone abilityfoundry/Xogo-Game-Platform
```

- **VR:** open `Assets/_VR/Scenes/LoadingScene.unity`
- **2D:** open `Assets/_Flat/Scenes/Calibration Flat.unity`

---

## Website MVP

`web/` is a static site for Netlify: the games, a 2D WebGL player slot, and a
dashboard that shows session data. Firebase Auth / Workers / D1 / R2 are **not
wired yet** — the dashboard reads `web/data/sessions.json` so that swap is one
URL later.

[`docs/README-Web.md`](docs/README-Web.md) · [`docs/README-Hosting.md`](docs/README-Hosting.md)

---

## Documentation

| Doc | What it covers |
| --- | --- |
| [`docs/README-Accessibility.md`](docs/README-Accessibility.md) | The ship bar. **Read before adding UI or touching input.** |
| [`docs/README-Input.md`](docs/README-Input.md) | Calibration, four modes, glyphs, who may read devices |
| [`docs/README-Platform.md`](docs/README-Platform.md) | `_VR` / `_Flat` / `_Shared`, Build Settings, how to run |
| [`docs/README-Localization.md`](docs/README-Localization.md) | Five-language catalog, language cycling, CJK |
| [`docs/README-Games.md`](docs/README-Games.md) | What each title does, input mode, port status |
| [`docs/README-Hosting.md`](docs/README-Hosting.md) | WebGL build, Netlify, compression |
| [`docs/README-Web.md`](docs/README-Web.md) | The public site and dashboard MVP |

`Tools/a11y_contrast.py` audits fill/ink pairs. Run it rather than quoting a
ratio from memory.

---

## Contributing

Accessibility is the product, not a checklist. Drive your change with a single
button and no sustained press, navigate onto every control instead of clicking
it, and leave the narrator on while you do.

---

**Ability Foundry**
> Building technology for a more inclusive future.
