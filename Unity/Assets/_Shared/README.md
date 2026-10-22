# _Shared — content used by both the VR project and the Flat shell

One Unity project, two platform shells:

| Folder | Owner | Ships in |
|--------|-------|----------|
| `Assets/_VR/` (`Scenes`, `Scripts`, …) | VR | VR builds |
| `Assets/_Flat/` | Flat / Web | Flat builds (Flat scenes in Build Settings) |
| `Assets/_Shared/` | both | both |

Anything in here is authored **once**. Edit it and both platforms pick the change up.

This folder is shared between VR and Flat **inside Unity**. Files shared with the
website live in the top-level `Shared/` folder of the repository instead.

## Layout

| Path | What |
|------|------|
| `Xogo.Shared.asmdef` | Assembly for shared C#. `autoReferenced: true`, no define constraint |
| `Localization/XogoCopyKeys.cs` | Every player-facing copy key (135) |
| `Localization/XogoCopyCatalog.cs` | Every string in five locales: en, zh-Hans, zh-Hant, ja, es |
| `MonsterMash/Materials` | Monster art, cauldrons, potions, book |
| `MonsterMash/Images` | `Colors/`, `Potion/` sprites |
| `MonsterMash/Audio` | Game audio |
| `MonsterMash/Animations` | `Pot`, `Monsters`, `PointerFloat`, `DoorOpen`, `Item Drop` |
| `MonsterMash/Prefabs` | Colour prefabs used by the VR scene |

## Localization keys

Keys are declared once in `XogoCopyKeys`. Each platform's `XogoCopy` exposes them
through inheritance, so existing call sites keep working unchanged:

```csharp
public sealed class Key : XogoCopyKeys { private Key() { } }
```

`XogoCopy.Key.MenuGames` resolves to the shared constant. **Add new keys to
`XogoCopyKeys` and their translations to `XogoCopyCatalog`** — never to a
platform copy.

What stays per-platform, on purpose:

- VR `LocaleBootstrap` injects the Settings language row; on Flat it only
  starts language (and Unity Localization on desktop). One script.
- `XogoLocale` picks PlayerPrefs key and catalog-vs-Addressables from the
  active scene (`XogoShell.IsFlat`)

## Assembly rules

`Xogo.Shared` must not reference platform code. Both VR and Flat scripts live in
`Assembly-CSharp` and pick Shared up automatically (`autoReferenced: true`).

Shared C# can hold **data and pure logic**, but not anything that needs
`GameManager` or other VR gameplay types.

## Why Monster Mash gameplay scripts stay in VR `Assets/_VR/Scripts`

Playable Flat levels use the same `GameManager` / Monster Mash scripts as VR.
The old Flat duplicates live in `Assets/_Archive/Flat` and do not compile
(`XOGO_ARCHIVE_UNUSED`). Shared art is already here; gameplay types stay out of
this assembly so Shared does not take a dependency on VR systems.

## Asset sharing

Flat originally shipped its own copy of every asset with remapped GUIDs. Duplicates
that were byte-identical have been removed; `_Flat` now references the shared copies
directly (599 files, `_Flat` went from 64 MB to 12 MB).

When adding art both platforms use, put it here rather than copying it into `_Flat`.
