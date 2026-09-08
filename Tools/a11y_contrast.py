#!/usr/bin/env python3
"""Check every foreground/background color pair this repo declares together.

Usage:
    python3 Tools/a11y_contrast.py            # audit declared pairs
    python3 Tools/a11y_contrast.py FG BG      # check one pair, e.g. ffffff 48d466
"""
import glob, re, sys

def lin(c):
    c /= 255
    return c / 12.92 if c <= 0.03928 else ((c + 0.055) / 1.055) ** 2.4

def lum(rgb):
    r, g, b = (lin(v) for v in rgb)
    return 0.2126 * r + 0.7152 * g + 0.0722 * b

def ratio(a, b):
    la, lb = lum(a), lum(b)
    hi, lo = max(la, lb), min(la, lb)
    return (hi + 0.05) / (lo + 0.05)

hx = lambda c: "#%02X%02X%02X" % c

NAMED = {"white": (255, 255, 255), "black": (0, 0, 0), "red": (255, 0, 0),
         "green": (0, 255, 0), "yellow": (255, 255, 0), "blue": (0, 0, 255),
         "cyan": (0, 255, 255), "magenta": (255, 0, 255), "gray": (128, 128, 128),
         "grey": (128, 128, 128), "clear": None}

def parse_color(expr):
    """Resolve `new Color32(r,g,b,a)`, `new Color(f,f,f,f)`, or `Color.white`."""
    m = re.search(r"Color32\(\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*\)", expr)
    if m:
        r, g, b, a = (int(x) for x in m.groups())
        return (r, g, b) if a >= 242 else None
    m = re.search(r"new Color\(\s*([\d.]+)f?\s*,\s*([\d.]+)f?\s*,\s*([\d.]+)f?"
                  r"(?:\s*,\s*([\d.]+)f?)?\s*\)", expr)
    if m:
        r, g, b, a = m.group(1), m.group(2), m.group(3), m.group(4)
        if a is not None and float(a) < 0.95:
            return None
        return tuple(round(float(v) * 255) for v in (r, g, b))
    m = re.search(r"Color\.(\w+)", expr)
    if m:
        return NAMED.get(m.group(1))
    return None

if len(sys.argv) == 3:
    fg, bg = (tuple(int(a.lstrip("#")[i:i+2], 16) for i in (0, 2, 4)) for a in sys.argv[1:3])
    r = ratio(fg, bg)
    print(f"{hx(fg)} on {hx(bg)}  {r:.2f}:1   "
          f"body(4.5) {'PASS' if r >= 4.5 else 'FAIL'}   "
          f"large/icon(3.0) {'PASS' if r >= 3.0 else 'FAIL'}")
    sys.exit(0 if r >= 4.5 else 1)

# Pair up `<state>BgColor` with `<state>TextColor` declared in the same file.
FIELD = re.compile(r"public\s+Color\s+(\w*?)(BgColor|TextColor)\s*=\s*([^;]+);")
findings, checked = [], 0
for path in sorted(glob.glob("Assets/Scripts/**/*.cs", recursive=True)):
    decl = {}
    for m in FIELD.finditer(open(path, errors="replace").read()):
        state, kind, expr = m.group(1) or "default", m.group(2), m.group(3)
        c = parse_color(expr)
        if c:
            decl.setdefault(state, {})[kind] = c
    for state, d in decl.items():
        if "BgColor" in d and "TextColor" in d:
            checked += 1
            r = ratio(d["TextColor"], d["BgColor"])
            if r < 4.5:
                findings.append((r, path, state, d["TextColor"], d["BgColor"]))

print(f"declared fg/bg pairs checked: {checked}")
if not findings:
    print("all declared pairs meet 4.5:1")
    sys.exit(0)
print(f"below 4.5:1: {len(findings)}\n")
for r, path, state, fg, bg in sorted(findings):
    print(f"  {r:5.2f}:1  {hx(fg)} on {hx(bg)}   {state:<12} {path}")
sys.exit(1)
