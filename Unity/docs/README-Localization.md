# Localization

Player-facing copy is a catalog in C#, not the Unity Localization package.
Quest builds must not depend on Addressables string tables.

The catalog lives in `Assets/_Shared/Localization/` (`XogoCopyKeys`,
`XogoCopyCatalog`). Both shells read it. Add keys there, not in a platform
folder.

English is the source. Simplified Chinese, Traditional Chinese, Japanese, and
Spanish ship with it. First launch follows the headset language; after that
the choice is stored in PlayerPrefs (`Xogo.Locale`).

---

## 1. The short version

| Piece | Role |
| --- | --- |
| `XogoCopyCatalog` | Authoritative strings. One row per key: `en`, `zh-Hans`, `zh-Hant`, `ja`, `es`. Edit here. |
| `XogoCopy.Get` / `Format` | Runtime lookup against the active locale (`zh-TW` → Traditional, system language as fallback). |
| `XogoLocale.Cycle` | Advances the five locales and notifies listeners. |
| `XogoSceneLocalizer` | Replaces matching TMP labels, narrator tags, and English word-art sprites. |
| Settings **Language** | Injected into `SettingPanel` before AR/VR with a dedicated globe icon. Five buttons share the visible card width. Confirm cycles the language. |

There is no editor menu to generate tables. Changing `XogoCopyCatalog` is
enough; Play Mode and device builds both read that dictionary.

---

## 2. Startup and the Language row

`LocaleBootstrap` is created on the first scene load (`RuntimeInitializeOnLoad`).
It marks the catalog ready, localizes baked scene text, and — when the Settings
scene has a `Focus` object — clones that row into a `Language` control.

Confirming Language calls `UIButton.CycleLocale`. Native names stay in their
own script (`locale.en`, `locale.zh-Hans`, …) so a player who landed on the
wrong language can still find theirs. The control is injected into the main
menu `SettingPanel` as its own button, sitting just before **AR/VR**. The
five settings buttons are sized to the visible Settings card (the 12-wide
expanded panel), not the larger inner `SettingPanel` rect. The visible label
is two lines (`Language` + `简体中文`); the narrator still reads
`Language: {name}`. It stays on that Next/Last chain — not inside the
Accessibility scene.

Do not add a second pointer-only language picker. If a new settings control
cannot be highlighted and confirmed with one button, it is not done.

---

## 3. Inventory

| Path | What it is |
| --- | --- |
| `Assets/Scripts/Localization/XogoCopy.cs` | Resolves the active locale and looks up copy. |
| `Assets/Scripts/Localization/XogoCopyCatalog.cs` | Every player-facing string, in all five locales. |
| `Assets/Scripts/Localization/XogoLocale.cs` | Cycles and persists the language. |
| `Assets/Scripts/Localization/LocaleBootstrap.cs` | Catalog start, scene localizer, Language row inject. |
| `Assets/Scripts/Localization/LocalizedLabel.cs` | Optional: apply one key to a TMP label. |
| `Assets/Scripts/Localization/XogoLocalizedSprite.cs` | Swaps baked English word-art sprites by locale. |
| `Assets/_Shared/Localization/WordArt/` | Per-locale PNG variants (`music_good_zh-Hans`, `click_to_start_ja`, …). English keeps the original inspector sprite. |
| `Assets/Fonts/NotoSansSC-Regular SDF.asset` (and JP, TC) | CJK fallbacks hung on TMP Settings. |

Runtime English assignments (calibration prompts, mash HUD, settings toggles)
call `XogoCopy.Get` / `Format` directly. `DynamicButtonIcon` is a composer
(prefix + glyph + suffix), the same job as NonVR `DynamicButtonLabel`. Callers
pass catalog strings through `Configure` — `DynamicInputManager` does this on
each calibration step and on language change; `DynamicTutorialManager` does
it for garden prompts. Scene YAML that already says `Games` or `Settings` is
rewritten by the localizer; new labels you type in the Inspector should
still exist as the English cell of a catalog row so they can be found.

Word-art images (`MusicCafe_Good`, `Click to Start`, `Monster Mash Start`,
`UI_NextLevel`, `UI_Levels`, `UI_Quit`, `UI_Replay`) cannot be string-replaced. Add a PNG named `{stem}_{locale}` under
`Assets/_Shared/Localization/WordArt/` and a row in `XogoLocalizedSprite`, then
run **Xogo → Localization → Update word art in scenes**. That puts a
`LocalizedWordArt` table in each scene listing the variants it uses, so the art
ships with that scene (on the web: with that game's download, never with the
menu). The folder is deliberately not a `Resources` folder.
`LocalizedWordArtTests` fails if a scene uses word art its table is missing.
`XogoSceneLocalizer` swaps `Image` / `SpriteRenderer` sprites on scene load
and language change. TMP labels enable auto-size so a longer translation
shrinks to fit the existing rect instead of clipping.

`BaseButton.tag` is the narrator string. When you change a visible label,
change the tag in the same place — the localizer will follow a catalog match,
but an empty tag stays silent.

---

## 4. CJK fonts

The default TMP font (LiberationSans / Poppins) has no CJK. Noto Sans SC sits
under `Assets/Fonts/` and is listed on TMP Settings `m_fallbackFontAssets`.
JP and TC OTFs remain in the project; **Xogo > Repair CJK TMP Fonts** can
rebuild them as dynamic SDF assets with atlas textures as sub-assets.

A serialized glyph whose `atlasIndex` points at a missing atlas makes TMP 3.0.7
throw `MissingReferenceException: m_AtlasTextures ... doesn't exist anymore`
and blank every label on that canvas — including button glyphs. Play Mode
rebuilds the Noto fallbacks in memory from the OTFs (`TmpFallbackSanitizer`)
and pre-warms every character in `XogoCopyCatalog` so CJK does not render as □.

If a CJK label shows tofu (□), check that TMP Settings still points at:

- `fe5f068f9039a443b95fd8bfc7428125` — Noto Sans SC
- `a2775757936ee4cbebbbb37f87cd50c4` — Noto Sans JP
- `98c1236a51ff34d3b9ba4c84d70fc563` — Noto Sans TC

---

## 5. Adding copy

1. Add a key to `XogoCopy.Key`.
2. Add a five-cell row to `XogoCopyCatalog.Entries`.
3. Call `XogoCopy.Get(key)` (or `Format`) where the string is assigned.

Do not concatenate sentence fragments in gameplay code. Prefix/suffix pairs
that wrap a button glyph (`Press ` + sprite + ` to confirm`) are the exception:
look the fragments up, then pass them to `DynamicButtonIcon.Configure`, the
same way NonVR uses `DynamicButtonLabel.Configure`.

Open-board AAC labels and login error text from Firebase are data, not product
copy; they stay as received.
