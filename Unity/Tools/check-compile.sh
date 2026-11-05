#!/bin/bash
# Offline compile check, using the reference lists from the Unity-generated
# .csproj files. Does not require opening Unity. VR and Flat code compile in the
# same assemblies, so one pass covers both shells.
#
#   ./Tools/check-compile.sh           # runtime, then Editor scripts and tests
#   ./Tools/check-compile.sh runtime   # Assembly-CSharp + Xogo.Shared only
#
# The result comes from csc's exit status, so a compiler that fails without
# printing a CS error (or is not installed) still fails the check.
cd "$(dirname "$0")/.." || exit 1

which=${1:-all}
case "$which" in
    all|runtime) ;;
    *) echo "usage: $0 [all|runtime]" >&2; exit 2 ;;
esac

out_dir=$(mktemp -d) || exit 1
trap 'rm -rf "$out_dir"' EXIT

run() {
    local target=$1
    echo "=== $target ==="
    python3 Tools/_mkbuild.py "$target" "$out_dir" || return 1

    local out status errs
    out=$(csc @"$out_dir/$target.rsp" 2>&1)
    status=$?
    errs=$(echo "$out" | grep 'error CS')

    if [ "$status" -ne 0 ] && [ -z "$errs" ]; then
        echo "$out" | head -40
    elif [ -n "$errs" ]; then
        echo "$errs" | head -40
    fi
    echo "--- $target: csc exit $status, $(echo -n "$errs" | grep -c 'error CS') errors ---"

    [ "$status" -eq 0 ]
}

# Editor scripts and tests reference the runtime DLL, so they need it to build.
run runtime || exit 1
if [ "$which" = "all" ]; then
    fail=0
    run editor || fail=1
    run tests || fail=1
    exit $fail
fi
