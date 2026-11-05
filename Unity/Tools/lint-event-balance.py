#!/usr/bin/env python3
"""Finds event handlers that are subscribed but never unsubscribed.

A `+=` with no matching `-=` on a static or long-lived event (SceneManager.sceneLoaded,
XogoLocale.Changed, an InputAction) keeps calling back into a destroyed MonoBehaviour
and stacks a duplicate handler every time the object is recreated.

Only `+=` / `-=` whose right-hand side is a method declared in the same class counts,
so plain accumulators like `timer += Time.deltaTime` are ignored. Classes split across
several partial files are analysed together.

Run from Unity/:  python3 Tools/lint-event-balance.py
"""
import glob
import os
import re
import sys
from collections import defaultdict

METHOD = re.compile(r"\b(?:void|Task|IEnumerator|async\s+void)\s+(\w+)\s*\(")
CLASS = re.compile(r"^\s*(?:public|internal|abstract|sealed|partial|static|\s)*class\s+(\w+)", re.M)
ADD = re.compile(r"([\w\.]+)\s*\+=\s*(\w+)\s*;")
REMOVE = re.compile(r"([\w\.]+)\s*-=\s*(\w+)\s*;")

# Subscribed once for the lifetime of the application on purpose.
ALLOWED = {
    ("XRCanvasRuntimeFix", "SceneManager.sceneLoaded"),
    ("XRCanvasCameraRuntimeFix", "SceneManager.sceneLoaded"),
    ("LocaleBootstrap", "SceneManager.sceneLoaded"),
}

# Only the code this project owns; asset-store plugins are not ours to fix.
OWNED = ("Assets/Scripts", "Assets/_Flat", "Assets/_Shared")


def owned_sources():
    for root in OWNED:
        yield from glob.glob(root + "/**/*.cs", recursive=True)


def main():
    groups = defaultdict(
        lambda: {"add": defaultdict(int), "rem": defaultdict(int), "methods": set(), "files": set()}
    )

    for path in owned_sources():
        src = open(path, encoding="utf-8", errors="replace").read()
        cm = CLASS.search(src)
        if not cm:
            continue
        # Flat and VR both define e.g. GameManager; keep the shells separate.
        shell = "Flat" if os.sep + "_Flat" + os.sep in os.sep + path else "VR"
        g = groups[(shell, cm.group(1))]
        g["files"].add(path)
        g["methods"].update(METHOD.findall(src))
        for m in ADD.finditer(src):
            g["add"][(m.group(1), m.group(2))] += 1
        for m in REMOVE.finditer(src):
            g["rem"][(m.group(1), m.group(2))] += 1

    problems = []
    for (shell, cls), g in groups.items():
        for key in set(g["add"]) | set(g["rem"]):
            event, handler = key
            if handler not in g["methods"]:
                continue
            if (cls, event) in ALLOWED:
                continue
            added, removed = g["add"][key], g["rem"][key]
            if removed == 0 and added > 0:
                problems.append((shell, cls, event, handler, added, removed, sorted(g["files"])[0]))

    if not problems:
        print("✅ All event subscriptions have matching unsubscriptions")
        return 0

    print(f"⚠️  {len(problems)} event subscriptions without unsubscriptions:\n")
    for shell, cls, event, handler, a, r, path in sorted(problems):
        print(f"  [{shell}] {cls}: {event} += {handler}   (+= {a}, -= {r})")
        print(f"      {path}")
    return 1


if __name__ == "__main__":
    sys.exit(main())
