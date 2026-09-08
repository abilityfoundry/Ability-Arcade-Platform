#!/usr/bin/env python3
"""Mirror of InputGlyphResolver's glyph lookup, run against the real sprite sheets.

Reports which Input System control names each sheet can draw, so the alias table
can be checked without opening the editor.
"""

import re
import sys
from pathlib import Path

SHEETS = Path("Assets/All Assets/TextMesh Pro/Resources/Sprite Assets")

FRAGMENT_ALIASES = [
    ("THUMBSTICKCLICKED", "STICKPRESS"),
    ("THUMBSTICKTOUCHED", "STICKPRESS"),
    ("THUMBSTICK", "STICK"),
    ("PRIMARYTOUCHED", "PRIMARYBUTTON"),
    ("SECONDARYTOUCHED", "SECONDARYBUTTON"),
    ("TRIGGERTOUCHED", "TRIGGERPRESSED"),
    ("HAT/", "DPAD/"),
]

NAME_ALIASES = {
    "MENU": "START",
    "SYSTEM": "START",
}


def normalize(name):
    return "".join(c.upper() for c in name if c not in " -_/")


def load_index(sheet_name):
    text = (SHEETS / f"{sheet_name}.asset").read_text(encoding="utf-8", errors="replace")
    names = [m.group(1).strip() for m in re.finditer(r"m_Name: (.+)", text)]
    index = {n: n for n in names if n}
    for n in names:
        if n and normalize(n) not in index:
            index[normalize(n)] = n
    return index


def fragment_aliases(control):
    out = control
    for src, dst in FRAGMENT_ALIASES:
        out = out.replace(src, dst)
    return out


def strip_hand(control):
    if control.startswith("LEFT") and len(control) > 4:
        return control[4:]
    if control.startswith("RIGHT") and len(control) > 5:
        return control[5:]
    return None


def candidates(control):
    yield control
    yield fragment_aliases(control)
    if control in NAME_ALIASES:
        yield NAME_ALIASES[control]
    if len(control) == 1 and control.isdigit():
        yield "DIGIT" + control
    unhanded = strip_hand(control)
    if unhanded is None:
        return
    yield unhanded
    yield fragment_aliases(unhanded)
    if unhanded in NAME_ALIASES:
        yield NAME_ALIASES[unhanded]


def resolve(index, control):
    for candidate in candidates(control):
        if candidate in index:
            return index[candidate]
        if normalize(candidate) in index:
            return index[normalize(candidate)]
    return None


CASES = {
    "Keyboard and Mouse_Grey": [
        "SPACE", "ENTER", "ESCAPE", "TAB", "A", "Z", "1", "0", "LEFTSHIFT",
        "LEFTCTRL", "LEFTALT", "LEFTARROW", "UPARROW", "F1", "NUMPAD1",
        "NUMPADENTER", "BACKQUOTE", "SEMICOLON", "CONTEXTMENU", "OEM1", "OEM5",
        "LEFTBUTTON", "RIGHTBUTTON", "MIDDLEBUTTON", "FORWARDBUTTON",
        "BACKBUTTON", "SCROLL/Y",
    ],
    "XBOX": [
        "BUTTONSOUTH", "BUTTONNORTH", "BUTTONEAST", "BUTTONWEST", "START",
        "SELECT", "LEFTSHOULDER", "RIGHTSHOULDER", "LEFTTRIGGER",
        "RIGHTTRIGGER", "DPAD/UP", "DPAD/DOWN", "LEFTSTICKPRESS",
        "RIGHTSTICKPRESS", "LEFTSTICK/UP", "RIGHTSTICK/UP", "HAT/UP",
    ],
    "PS4": [
        "BUTTONSOUTH", "START", "SELECT", "LEFTSTICKPRESS", "TOUCHPADBUTTON",
        "SYSTEM", "LEFTSTICK/UP",
    ],
    "PS5": ["BUTTONSOUTH", "LEFTSTICKPRESS", "TOUCHPADBUTTON", "DPAD/UP"],
    "Nintendo Switch": [
        "BUTTONSOUTH", "START", "SELECT", "LEFTSTICK/UP", "RIGHTSTICK",
        "RIGHTSTICK/RIGHT", "LEFTSTICKPRESS",
    ],
    "QUEST": [
        "RIGHTPRIMARYBUTTON", "LEFTPRIMARYBUTTON", "RIGHTSECONDARYBUTTON",
        "LEFTMENU", "RIGHTTRIGGERPRESSED", "RIGHTGRIPPRESSED",
        "RIGHTTHUMBSTICKCLICKED", "LEFTTHUMBSTICKCLICKED",
        "RIGHTTHUMBSTICK/UP", "LEFTTHUMBSTICK/LEFT", "RIGHTTHUMBSTICKTOUCHED",
        "RIGHTTHUMBRESTTOUCHED", "RIGHTPRIMARYTOUCHED",
    ],
}


def main():
    failures = 0
    for sheet, controls in CASES.items():
        index = load_index(sheet)
        print(f"=== {sheet} ===")
        for control in controls:
            glyph = resolve(index, control)
            if glyph is None:
                failures += 1
                print(f"  MISS  {control}")
            elif glyph != control:
                print(f"  alias {control} -> {glyph}")
        print()
    print(f"{failures} control(s) fall back to a text chip")
    return 0


if __name__ == "__main__":
    sys.exit(main())
