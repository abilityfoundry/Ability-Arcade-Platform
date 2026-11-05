"""Builds a csc response file for offline validation of one project assembly.

    python3 Tools/_mkbuild.py <runtime|editor|tests> <output-dir>

Writes <output-dir>/<target>.rsp, which compiles to <output-dir>/<target>.dll.

Reference lists and scripting defines come from the Unity-generated .csproj
files. Source lists are scanned live rather than taken only from the csproj so
that newly added or deleted files are picked up without reopening Unity.

"runtime" compiles Assembly-CSharp and Xogo.Shared together, as one DLL. The
"editor" and "tests" targets reference that DLL, so build "runtime" first.
"""
import glob
import os
import re
import sys

CSPROJ = {
    "runtime": "Assembly-CSharp.csproj",
    "editor": "Assembly-CSharp-Editor.csproj",
    "tests": "Xogo.Shared.Tests.csproj",
}
SHARED_DIR = "Assets/_Shared"
TESTS_DIR = "Assets/_Shared/Tests/Editor"
# Compiled from source into runtime.dll, so Unity's built copies must not also be
# referenced: their types would collide with the ones in runtime.dll.
BUILT_FROM_SOURCE = {"Assembly-CSharp", "Xogo.Shared"}

target, out_dir = sys.argv[1], sys.argv[2]
csproj = open(CSPROJ[target], encoding="utf-8").read()
defines = re.findall(r"<DefineConstants>(.*?)</DefineConstants>", csproj)[0]


def is_superseded(reference):
    name = os.path.splitext(os.path.basename(reference))[0]
    return name in BUILT_FROM_SOURCE


refs = [r for r in re.findall(r"<HintPath>(.*?)</HintPath>", csproj) if not is_superseded(r)]

# ProjectReference targets are sibling asmdefs; use the DLLs Unity already built.
for pr in re.findall(r'<ProjectReference Include="(.*?)"', csproj):
    dll = "Library/ScriptAssemblies/" + pr.replace(".csproj", ".dll")
    if is_superseded(dll) or not os.path.exists(dll):
        continue
    if target == "runtime" and "Editor" in pr:
        continue
    refs.append(dll)

if target != "runtime":
    refs.append(os.path.join(out_dir, "runtime.dll"))

asmdef_dirs = {os.path.dirname(p) for p in glob.glob("Assets/**/*.asmdef", recursive=True)}


def in_editor_folder(path):
    return os.sep + "Editor" + os.sep in path or path.startswith("Editor" + os.sep)


def in_asmdef(path, ignore=()):
    return any(path.startswith(d + os.sep) for d in asmdef_dirs if d not in ignore)


def belongs_to_target(path):
    if target == "tests":
        return path.startswith(TESTS_DIR + os.sep)
    if target == "editor":
        return in_editor_folder(path) and not in_asmdef(path)
    # Runtime includes Xogo.Shared, but not its nested test assembly or Editor folders.
    return not in_editor_folder(path) and not in_asmdef(path, ignore={SHARED_DIR})


# Start from the csproj list (it encodes Unity's real assembly boundaries), drop
# files Unity has not noticed are gone, then add files it has not noticed are new.
listed = [p for p in re.findall(r'<Compile Include="(.*?)"', csproj) if os.path.exists(p)]
seen = set(listed)
srcs = listed + [
    p for p in sorted(glob.glob("Assets/**/*.cs", recursive=True))
    if p not in seen and belongs_to_target(p)
]

sys.stderr.write(f"{len(srcs)} source files, {len(refs)} references\n")

args = [
    "-target:library",
    "-out:" + os.path.join(out_dir, target + ".dll"),
    "-nostdlib+",
    "-langversion:9.0",
    "-warn:0",
    "-define:" + defines,
]
args += ["-r:" + r for r in refs]
args += srcs

with open(os.path.join(out_dir, target + ".rsp"), "w", encoding="utf-8") as fh:
    fh.write(
        "\n".join(
            '"' + a + '"' if " " in a else a for a in args
        )
    )
