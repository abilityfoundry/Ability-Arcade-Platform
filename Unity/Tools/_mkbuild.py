"""Builds a csc response file for offline validation of Assembly-CSharp.

Reference list and scripting defines come from the Unity-generated
Assembly-CSharp.csproj (349+ DLLs). The source list is scanned live rather than
taken from the csproj so that newly added or deleted files are picked up without
reopening Unity.
"""
import glob
import os
import re
import sys

csproj = open("Assembly-CSharp.csproj", encoding="utf-8").read()
refs = re.findall(r"<HintPath>(.*?)</HintPath>", csproj)
defines = re.findall(r"<DefineConstants>(.*?)</DefineConstants>", csproj)[0]

# ProjectReference targets are sibling asmdefs; use the DLLs Unity already built.
for pr in re.findall(r'<ProjectReference Include="(.*?)"', csproj):
    dll = "Library/ScriptAssemblies/" + pr.replace(".csproj", ".dll")
    if os.path.exists(dll) and "Editor" not in pr:
        refs.append(dll)

# Folders that compile into their own assembly, or into Assembly-CSharp-Editor.
asmdef_dirs = {os.path.dirname(p) for p in glob.glob("Assets/**/*.asmdef", recursive=True)}


def excluded(path):
    if os.sep + "Editor" + os.sep in path or path.startswith("Editor" + os.sep):
        return True
    return any(path.startswith(d + os.sep) for d in asmdef_dirs)


# Start from the csproj list (it encodes Unity's real assembly boundaries), drop
# files Unity has not noticed are gone, then add files it has not noticed are new.
listed = [p for p in re.findall(r'<Compile Include="(.*?)"', csproj) if os.path.exists(p)]
srcs = list(listed)
seen = set(listed)
for p in sorted(glob.glob("Assets/**/*.cs", recursive=True)):
    if p not in seen and not excluded(p):
        srcs.append(p)
# _Shared has its own auto-referenced asmdef; compile it in so its types resolve.
for p in sorted(glob.glob("Assets/_Shared/**/*.cs", recursive=True)):
    if p not in seen:
        srcs.append(p)

sys.stderr.write(f"源文件 {len(srcs)} 个，引用 {len(refs)} 个\n")

args = [
    "-target:library",
    "-out:/tmp/asmcs.dll",
    "-nostdlib+",
    "-langversion:9.0",
    "-warn:0",
    "-define:" + defines,
]
args += ["-r:" + r for r in refs]
args += srcs

with open("/tmp/build.rsp", "w", encoding="utf-8") as fh:
    fh.write(
        "\n".join(
            '"' + a + '"' if (" " in a and not a.startswith("-")) else a for a in args
        )
    )
