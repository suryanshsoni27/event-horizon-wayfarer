"""Format the game's owned source files, or verify their style with --check."""

import argparse
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
CSHARP_ROOTS = (
    "UnityProject/Assets/Scripts/",
    "UnityProject/Assets/Editor/",
    "UnityProject/Assets/FirstLight/",
)
NATIVE_EXTENSIONS = {".cpp", ".h", ".mm", ".inc"}
PROGRAM_STARTS = {"HLSLPROGRAM", "HLSLINCLUDE", "CGPROGRAM", "CGINCLUDE"}
PROGRAM_ENDS = {"ENDHLSL", "ENDCG"}
SHADER_COMMANDS = {
    "Shader",
    "Properties",
    "SubShader",
    "Pass",
    "Tags",
    "Name",
    "Blend",
    "BlendOp",
    "Cull",
    "ZWrite",
    "ZTest",
    "ColorMask",
    "Offset",
    "LOD",
    "Fallback",
    "CustomEditor",
    "UsePass",
    "Stencil",
    "Ref",
    "Comp",
    "Fail",
    "ZFail",
    "ReadMask",
    "WriteMask",
    "Lighting",
    "AlphaToMask",
    "GrabPass",
    "Category",
    "Fog",
}
# Strings/comments remain atomic; braces or command names inside them are never reformatted as code.
TOKEN = re.compile(
    r'//[^\n]*|/\*[\s\S]*?\*/|"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])*\''
    r"|\b(?:2DArray|CubeArray|2D|3D)\b"
    r"|(?:\d+\.?\d*|\.\d+)(?:[eE][+-]?\d+)?[fFuUlL]*"
    r"|[A-Za-z_]\w*|>>=|<<=|\+\+|--|->|::|&&|\|\||==|!=|<=|>=|\+=|-=|\*=|/=|<<|>>"
    r"|[^\s]"
)


def code_tokens(text):
    return [m.group() for m in TOKEN.finditer(text) if not m.group().startswith(("//", "/*"))]


def executable(name):
    local = Path(sys.executable).parent / name
    path = str(local) if local.is_file() else shutil.which(name)
    if not path:
        raise SystemExit(
            f"Missing {name}. Install requirements-format.txt in a virtual environment."
        )
    return path


def dotnet():
    if shutil.which("dotnet"):
        return shutil.which("dotnet")
    # Unity ships a compatible SDK on macOS; a separate system installation is optional.
    version_file = ROOT / "UnityProject/ProjectSettings/ProjectVersion.txt"
    match = re.search(r"m_EditorVersion:\s*(\S+)", version_file.read_text())
    if match:
        hub = Path("/Applications/Unity/Hub/Editor")
        candidates = sorted(
            hub.glob(match[1] + "*/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet")
        )
        if candidates:
            return str(candidates[-1])
    raise SystemExit(
        "Install a .NET 8 SDK or use Unity's bundled SDK, then run dotnet tool restore."
    )


def run(arguments, **kwargs):
    env = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_SKIP_FIRST_TIME_EXPERIENCE="1")
    return subprocess.run(arguments, cwd=ROOT, env=env, check=True, **kwargs)


def source_files():
    listed = subprocess.check_output(
        ["git", "ls-files", "--cached", "--others", "--exclude-standard", "-z"], cwd=ROOT
    )
    return sorted({Path(os.fsdecode(name)) for name in listed.split(b"\0") if name})


def format_shader(source, clang):
    """Lay out ShaderLab commands and format each embedded HLSL/CG program separately."""
    tokens = list(TOKEN.finditer(source))
    lines, stack, current = [], [], ""
    parentheses = 0
    previous = ""

    def flush():
        nonlocal current, previous
        if current:
            lines.append("    " * len(stack) + current.rstrip())
        current, previous = "", ""

    def append(value):
        nonlocal current, previous
        tight = value in {",", ")", "]", ";", "."} or previous in {"(", "[", "."}
        if previous in {"-", "+"} and re.match(r"[\d.]", value):
            tight = True
        current += ("" if not current or tight else " ") + value
        previous = value

    i = 0
    while i < len(tokens):
        token = tokens[i].group()
        following = tokens[i + 1].group() if i + 1 < len(tokens) else ""
        scope = stack[-1] if stack else ""
        if token in PROGRAM_STARTS:
            flush()
            end = i + 1
            while end < len(tokens) and tokens[end].group() not in PROGRAM_ENDS:
                end += 1
            if end == len(tokens):
                raise ValueError("Shader program is missing its closing marker")
            body = source[tokens[i].end() : tokens[end].start()].strip() + "\n"
            formatted = run(
                [clang, "--assume-filename=program.hlsl", "--style=file"],
                input=body,
                text=True,
                capture_output=True,
            ).stdout
            if code_tokens(body) != code_tokens(formatted):
                raise ValueError("Formatter changed HLSL tokens; shader was not written")
            indent = "    " * len(stack)
            lines.append(indent + token)
            lines.extend(indent + line if line else "" for line in formatted.rstrip().splitlines())
            lines.append(indent + tokens[end].group())
            i = end + 1
            continue
        if token.startswith(("//", "/*")):
            flush()
            lines.extend("    " * len(stack) + line.strip() for line in token.splitlines())
        elif token == "{" and following == "}":
            append("{}")
            i += 1
        elif token == "{":
            header = current.split()[0] if current else ""
            flush()
            lines.append("    " * len(stack) + "{")
            stack.append(header)
        elif token == "}":
            flush()
            if not stack:
                raise ValueError("Unbalanced ShaderLab braces")
            stack.pop()
            lines.append("    " * len(stack) + "}")
        else:
            property_start = scope == "Properties" and token.startswith("_") and following == "("
            tag_start = scope == "Tags" and token.startswith('"') and following == "="
            if parentheses == 0 and (property_start or tag_start or token in SHADER_COMMANDS):
                flush()
            append(token)
            parentheses += (token == "(") - (token == ")")
        i += 1
    flush()
    if stack or parentheses:
        raise ValueError("Unbalanced ShaderLab syntax")
    formatted = "\n".join(lines) + "\n"
    if code_tokens(source) != code_tokens(formatted):
        raise ValueError("Formatter changed ShaderLab tokens; shader was not written")
    return formatted


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--check", action="store_true", help="Check formatting without changing files"
    )
    parser.add_argument(
        "--restore-tools", action="store_true", help="Restore the pinned local CSharpier tool first"
    )
    args = parser.parse_args()
    if args.restore_tools:
        run([dotnet(), "tool", "restore", "--tool-manifest", ".config/dotnet-tools.json"])
    paths = source_files()
    csharp = [str(p) for p in paths if p.suffix == ".cs" and p.as_posix().startswith(CSHARP_ROOTS)]
    native = [p for p in paths if p.parts[0] == "native" and p.suffix in NATIVE_EXTENSIONS]
    shader_includes = [
        p for p in paths if p.as_posix().startswith("UnityProject/Assets/") and p.suffix == ".hlsl"
    ]
    python = [str(p) for p in paths if p.parts[0] == "tools" and p.suffix == ".py"]
    shaders = [
        p
        for p in paths
        if p.as_posix().startswith("UnityProject/Assets/") and p.suffix == ".shader"
    ]
    cmake = [str(p) for p in paths if p.name == "CMakeLists.txt"]
    clang = executable("clang-format")

    originals = {path: (ROOT / path).read_bytes() for path in csharp}
    try:
        run(
            [dotnet(), "csharpier", "check" if args.check else "format"]
            + ([] if args.check else ["--no-cache"])
            + csharp
        )
    except subprocess.CalledProcessError:
        if not args.check:
            for path, content in originals.items():
                (ROOT / path).write_bytes(content)
        raise
    run([sys.executable, "-m", "black", "--quiet", *(["--check"] if args.check else []), *python])
    for path in [*native, *shader_includes]:
        original = (ROOT / path).read_text()
        formatted = run([clang, str(path)], text=True, capture_output=True).stdout
        if code_tokens(original) != code_tokens(formatted):
            raise ValueError(f"Formatter changed code tokens: {path}")
        if args.check:
            if original != formatted:
                raise SystemExit(f"Needs formatting: {path}")
        else:
            (ROOT / path).write_text(formatted)
    for path in shaders:
        original = (ROOT / path).read_text()
        formatted = format_shader(original, clang)
        if args.check:
            if original != formatted:
                raise SystemExit(f"Needs formatting: {path}")
        else:
            (ROOT / path).write_text(formatted)
    run([executable("cmake-format"), "--check" if args.check else "-i", *cmake])
    for path in paths:
        if path.suffix == ".sh":
            run(["zsh", "-n", str(path)])
    print(
        f"{'Checked' if args.check else 'Formatted'} {len(csharp)} C#, {len(native)} native, "
        f"{len(shaders)} shaders and {len(shader_includes)} shader includes, {len(python)} Python and {len(cmake)} CMake files; Zsh syntax checked."
    )


if __name__ == "__main__":
    main()
