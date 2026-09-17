# Games

All titles share the same input contract. `GameInputMode` describes how the
loop consumes a press, not which device it came from.

| Game | Folder | Mode | Loop | VR | 2D Web |
| ---- | ------ | ---- | ---- | -- | ------ |
| **Cloudy Garden** | `Cloudy Garden/` | `Regular` | Move clouds and rain on flowers | yes | not ported |
| **Music Café** | `MusicCafe/` | `OneTap` | Press as notes reach the target | yes | yes |
| **Monster Mash** | `Monster Mash/` | `Regular` | Mix jellies to match a potion | yes | yes |
| **Endless Runner** | `EndlessRunner/` | `MultiReact` | Jump, lane, or shoot | yes | not ported |
| **World Tour** | `WorldTour/` | menu-style | Street View panoramas + a guess | yes | not ported |

`None` on World Tour is the menu-style navigate-and-confirm path, not "no
input". The panorama ground arrows are the exception: they use gaze-hold and
are not `BaseButton`s, so they are not reachable by highlight navigation.

Music Café is the only title with a difficulty control (Easy Mode scales note
speed). The rest use Inspector constants.

A Flat menu row whose scene is not in the 2D build must not resolve to the VR
scene. `XogoShell` appends ` Flat` so the load fails instead of putting a
headset scene on a phone.

Per-system notes still live beside VR gameplay code, e.g.
`Assets/_VR/Scripts/EndlessRunner/*.md`.
