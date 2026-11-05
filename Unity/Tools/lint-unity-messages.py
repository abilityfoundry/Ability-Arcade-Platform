#!/usr/bin/env python3
"""Finds Unity magic methods that silently hide a base class implementation.

Unity dispatches Awake/Start/Update/etc. by reflection and only invokes the most
derived declaration it finds. So if a base class declares `private void Awake()`
and a subclass declares its own `private void Awake()`, the base one never runs and
every field it initialised stays null or zero -- with no compiler warning.

This project hit that twice: nine BaseButton subclasses skipped the base Awake
(leaving progressCircle, originalScale and parentLayoutGroup unset), and the same
trap was waiting for the MiniGameSession subclasses.

Run from Unity/:  python3 Tools/lint-unity-messages.py
"""
import glob
import os
import re
import sys

MESSAGES = (
    "Awake",
    "Start",
    "Update",
    "LateUpdate",
    "FixedUpdate",
    "OnEnable",
    "OnDisable",
    "OnDestroy",
)

CLASS_RE = re.compile(r"\bclass\s+(\w+)\s*(?:<[^>]*>)?\s*:\s*([\w<>., ]+)")


def scan():
    # class name -> (base name, {message: "hiding"|"override"|"virtual"})
    decls = {}
    where = {}

    # Only the code this project owns; asset-store plugins are not ours to fix.
    owned = ("Assets/Scripts", "Assets/_Flat", "Assets/_Shared")
    paths = [p for root in owned for p in glob.glob(root + "/**/*.cs", recursive=True)]

    for path in paths:
        src = open(path, encoding="utf-8", errors="replace").read()

        for m in CLASS_RE.finditer(src):
            name = m.group(1)
            base = m.group(2).split(",")[0].strip()
            base = re.sub(r"<.*", "", base)

            # Body of this class, roughly: up to the next class declaration.
            nxt = CLASS_RE.search(src, m.end())
            body = src[m.end(): nxt.start() if nxt else len(src)]

            kinds = {}
            for msg in MESSAGES:
                mm = re.search(
                    r"(public|private|protected|internal)?\s*"
                    r"(override\s+|virtual\s+)?void\s+" + msg + r"\s*\(\s*\)",
                    body,
                )
                if mm:
                    mod = (mm.group(2) or "").strip()
                    kinds[msg] = mod if mod else "plain"
            decls[name] = (base, kinds)
            where[name] = path
    return decls, where


def main():
    decls, where = scan()
    problems = []

    for name, (base, kinds) in decls.items():
        # Walk up the chain looking for a base that declares the same message.
        for msg, kind in kinds.items():
            if kind == "override":
                continue
            cur = base
            seen = set()
            while cur in decls and cur not in seen:
                seen.add(cur)
                base_base, base_kinds = decls[cur]
                if msg in base_kinds:
                    problems.append((name, where[name], msg, cur, base_kinds[msg]))
                    break
                cur = base_base

    if not problems:
        print("✅ No hidden Unity message methods found")
        return 0

    print(f"⚠️  Found {len(problems)} Unity message methods hiding base implementations:\n")
    for name, path, msg, base, base_kind in sorted(problems):
        print(f"  {name}.{msg}()  hides  {base}.{msg}()   [{base_kind}]")
        print(f"      {path}")
    print(
        "\nFix: make the base method protected virtual and the derived method "
        "protected override, calling base.<method>()."
    )
    return 1


if __name__ == "__main__":
    sys.exit(main())
