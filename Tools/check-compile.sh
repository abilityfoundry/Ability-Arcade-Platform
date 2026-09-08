#!/bin/bash
# Offline compile check for both shells, using the reference list from the
# Unity-generated Assembly-CSharp.csproj. Does not require opening Unity.
#
#   ./Tools/check-compile.sh        # both assemblies
#   ./Tools/check-compile.sh vr     # Assembly-CSharp only
#   ./Tools/check-compile.sh flat   # Xogo.Flat only
#
# Note: com.unity.localization and com.unity.addressables are listed in
# Packages/manifest.json but Unity has not downloaded them yet, so their DLLs
# cannot be referenced. Errors that trace back to that are reported separately as
# "环境性" and do not count as failures. They disappear once Unity resolves the
# packages on next open.
cd "$(dirname "$0")/.." || exit 1

which=${1:-both}
fail=0

# Errors caused by the two unresolved packages rather than by project code.
ENV_PATTERN="namespace 'UnityEngine'|name 'XogoLocale'|'Locale' is inaccessible|name 'LocalizationSettings'"

run() {
    local label=$1 mk=$2 rsp=$3 allow_env=$4
    echo "=== $label ==="
    python3 "$mk" || return 1

    local out errs real env_errs
    out=$(csc @"$rsp" 2>&1)
    errs=$(echo "$out" | grep 'error CS')

    if [ "$allow_env" = "yes" ]; then
        env_errs=$(echo "$errs" | grep -cE "$ENV_PATTERN")
        real=$(echo "$errs" | grep -vE "$ENV_PATTERN" | grep -c 'error CS')
        echo "$errs" | grep -vE "$ENV_PATTERN" | grep 'error CS' | head -40
        echo "--- $label 错误数: $real（另有 $env_errs 个环境性错误：Localization 包未下载）---"
    else
        real=$(echo "$errs" | grep -c 'error CS')
        echo "$errs" | head -40
        echo "--- $label 错误数: $real ---"
    fi

    [ "$real" -eq 0 ]
}

if [ "$which" = "both" ] || [ "$which" = "vr" ]; then
    run "Assembly-CSharp (VR)" Tools/_mkbuild.py /tmp/build.rsp no || fail=1
fi
if [ "$which" = "both" ] || [ "$which" = "flat" ]; then
    run "Xogo.Flat" Tools/_mkbuild_flat.py /tmp/build_flat.rsp yes || fail=1
fi

exit $fail
