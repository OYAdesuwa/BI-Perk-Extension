# Build prerequisites and feasible alternatives

Checked on 2026-12-06 (Asia/Shanghai) on the current Windows machine. Checks were
read-only; no editor, SDK, package manager dependency, or Mod tool was installed.

## Current result: BUILD BLOCKED

| Prerequisite / tool | Observed state | Consequence |
|---|---|---|
| Python | Python 3.12.10 | Baseline fetch/hash verification is available. |
| .NET | SDK 8.0.413; .NET 8.0.21 runtime | Useful for .NET-based asset tooling, but not an Unreal C++ toolchain. |
| Git | Not on `PATH` | Not required by the Python fetcher. |
| Rust | `cargo` and `rustc` not on `PATH` | The upstream Rust packager cannot run here as-is. |
| Unreal editor | `UE4Editor`/`UE4Editor-Cmd` not on `PATH`; common UE4.27 paths absent | Cannot open, compile, or cook the Blueprint project here. |
| Unreal configuration | `UNREAL` unset; upstream EngineAssociation `{D5E5A85C-3AC7-47B9-8C96-47130F841F41}` is not registered | Upstream `cook_project()` cannot locate its required editor installation. |
| Legacy Unreal registry | `HKLM\SOFTWARE\EpicGames\Unreal Engine\4.0` points to `D:\epic\Epic Games\4.0`, which does not exist | This stale UE4.0 value is not a UE4.27 installation and is not usable. |
| Native C++ tools | `cl`, `msbuild`, and `vswhere` not found | `Source/FSD` and `Source/FSDEngine` cannot be compiled here. |
| Original game PAK locator | `FSD_PAK` unset | The upstream utility's unconditional remove-all-particles step cannot locate its input through that override. |
| UAssetGUI / UAssetAPI | Not on `PATH`; none found in this workspace, common install paths, or user NuGet cache | No existing local editor-free parser was identified. |

## Why the sparse baseline is not a one-command build

1. **UE4.27 is the hard blocker.** The upstream utility calls
   `$UNREAL/UE4Editor-Cmd FSD.uproject -run=cook -targetplatform=WindowsNoEditor`.
   A compatible Deep Rock Galactic UE4.27 editor/project setup and its required native
   build toolchain must be supplied outside this task. Merely installing .NET or a
   standalone asset parser does not replace cooking.
2. **The complete FSD project is intentionally not present.** `FSD.uproject` refers to
   modules and plugins, while this baseline excludes `Plugins` and unrelated content.
   The pinned tree contains plugin descriptors for BPGen, DSTelemetry, DiscordSDK,
   FSDRawInput, FSDTests, GoogleAnalytics, Modio, PS5_Mock, and SimpleUGC. Resolve the
   actually required project dependencies from the same commit in a prepared build
   environment rather than assuming this sparse snapshot can cook by itself.
3. **The upstream Rust program packages all hard-coded mods, not only Build Inspector.**
   Its Build Inspector job includes only `BuildInspector/**` and
   `_Interop/StateManager/**`. ModHub sources are retained here for maintenance/reference,
   not silently added to the upstream PAK recipe.
4. **`--no-cook` still needs cooked inputs.** It expects
   `Saved/Cooked/WindowsNoEditor`, which is not part of the source baseline.
5. **The upstream utility always runs its remove-all-particles provider afterward.**
   That code locates `FSD-WindowsNoEditor.pak` through `FSD_PAK` or Steam and expects
   additional cooked dummy assets. Therefore even `--no-cook --no-zip` is not a clean,
   isolated Build Inspector-only command in this sparse tree.

The Rust utility is preserved as upstream evidence/reference, not represented as a
working build on this machine. No changes were made to its recipes or to any Mod asset.

## Recommended actual-build route

Use an existing, known-good DRG UE4.27 modding/build environment (or prepare one on a
machine where a large engine/toolchain installation is acceptable). Match the engine
and FSD project dependencies, add the pinned Build Inspector/StateManager/ModHub source
paths without overwriting unrelated work, compile/cook for WindowsNoEditor, and only
then package the intended Build Inspector file set. Use a narrowly scoped Build Inspector
packaging command instead of running the upstream all-mods routine unchanged. Validate
both the packaged file list and in-game behavior on copies/output outside the original
PAK/ZIP and game directories.

Alternative: if a trusted machine already has matching cooked outputs, an editor-free
PAK writer such as `repak` can assemble those cooked files. This avoids the editor only
for repackaging; it cannot cook edited Blueprint source assets. No `repak` binary was
installed or run here.

## Editor-free asset inspection options (not installed)

Official releases were queried through GitHub's API on 2026-12-06:

- [UAssetGUI](https://github.com/atenfyr/UAssetGUI), MIT, latest release observed:
  `v1.1.0` (2026-05-01). Its standalone
  [UAssetGUI.exe](https://github.com/atenfyr/UAssetGUI/releases/download/v1.1.0/UAssetGUI.exe)
  was listed as 13,163,201 bytes.
- [UAssetAPI](https://github.com/atenfyr/UAssetAPI), MIT, latest release observed:
  `v1.1.0` (2026-05-01). Its
  [library ZIP](https://github.com/atenfyr/UAssetAPI/releases/download/v1.1.0/UAssetAPI-v1.1.0.zip)
  was listed as 4,141,361 bytes.

These are the recommended options for a future, explicitly approved editor-free
inspection/export step. Select UE4.27 and use any DRG-specific mapping data required by
the asset/tool version. Work only on copies. Such tools can parse and export many Unreal
assets without an editor, but Blueprint bytecode, references, and game-specific data can
require correct engine/mapping support; successful parsing is not a cook or runtime test.
No substantive Mod modification was attempted in this task.
