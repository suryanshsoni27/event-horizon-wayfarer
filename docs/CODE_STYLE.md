# Source formatting

The owned C#, native C++/Objective-C++, shaders, Python tools, CMake configuration and Zsh build script use expanded blocks, consistent indentation and readable line wrapping. The repository's formatter configuration keeps future changes consistent with this pass.

## Set up and format

Use Python 3.10 or newer for the optional formatter environment. Run from the repository root:

```sh
python3 -m venv .venv-format
.venv-format/bin/python -m pip install -r requirements-format.txt
.venv-format/bin/python tools/format_code.py --restore-tools
```

The final command restores the pinned local CSharpier tool and formats the source. The script finds `dotnet` on your PATH, or uses the SDK bundled with the project's installed Unity editor on macOS. A separate .NET SDK installation is optional when that Unity SDK is available.

For subsequent runs:

```sh
.venv-format/bin/python tools/format_code.py
```

To check style without writing source files:

```sh
.venv-format/bin/python tools/format_code.py --check
```

## Style and scope

| Source | Formatter | Style |
|---|---|---|
| Gameplay and editor C# | CSharpier 1.2.6 | Four spaces, Allman braces, 100-column target |
| Native C++ and Objective-C++ | clang-format 23.1.5 | Four spaces, Allman braces, 100 columns, existing include order |
| Unity shaders | ShaderLab layout plus clang-format for embedded HLSL/CG | Properties, tags and rendering commands on separate lines; expanded program bodies |
| Python development tools | Black 26.10.1 | Four spaces, 100-column target |
| CMake | cmake-format 0.6.13 | Four spaces, 100-column target |
| Zsh build script | EditorConfig and manual command wrapping | Four spaces; checked with `zsh -n` |

Formatting selects owned source files from Git's tracked and unignored files. Unity's generated data, imported art, model weights, fixtures, saved games and evidence are outside the formatter's source selection. Dependencies for formatting are separate from the game's runtime requirements.

Native and shader passes compare code tokens before writing. CSharpier validates its formatted syntax, and the wrapper restores C# files if that command fails. Black runs its default AST safety checks. Source-checking test tools accept whitespace and line breaks in C# dictionary assignments, so formatting does not weaken the expected-test-key checks.

## Validation of this pass

The baseline was commit `6ab6d14`. All 68 C# files were compared with Roslyn in three preprocessor configurations, normalizing using order and optional trailing commas. Native and shader token streams were compared with the baseline. All 42 original Python ASTs were compared, allowing only the explicitly updated source-check regexes; those regexes were checked against their original expected keys.

Build and gameplay regression results are recorded in [formatting-validation.json](validation/formatting-validation.json).

Formatter references: [CSharpier](https://csharpier.com/docs/Configuration), [clang-format](https://clang.llvm.org/docs/ClangFormatStyleOptions.html), [Black](https://black.readthedocs.io/en/stable/the_black_code_style/current_style.html), [cmake-format](https://cmake-format.readthedocs.io/en/latest/format-usage.html).
