# Deep Rock Galactic Build Inspector — source baseline

This directory is a sparse, reproducible source snapshot of
[`trumank/drg-mods`](https://github.com/trumank/drg-mods) at commit
[`a75f2241d9bea93c76beb7a0835e76c91807cd5d`](https://github.com/trumank/drg-mods/commit/a75f2241d9bea93c76beb7a0835e76c91807cd5d)
(`BuildInspector: Fix showing outdated loadouts`, 2023-08-19).

## Contents

- `upstream/Content/_AssemblyStorm/BuildInspector`: 19 editable Build Inspector `.uasset` files.
- `upstream/Content/_Interop/StateManager`: 2 required StateManager assets.
- `upstream/Content/_ModHub`: 3 ModHub interface assets.
- `upstream/Content/ModHub`: 55 ModHub implementation/UI/font/texture assets.
- `upstream/Config`: 5 project configuration files.
- `upstream/Source`: all 5,390 small FSD source/header/build files from the pinned tree.
- `upstream/src`, `Cargo.toml`, `Cargo.lock`: the upstream Rust cook/package utility.
- `upstream/FSD.uproject`, `.gitattributes`, `.gitignore`, `README.md`.
- `upstream/LICENSE`: upstream MIT license and copyright notice.
- `source-manifest.json`: pinned commit/tree metadata and every file's path, size,
  SHA-256, Git blob SHA-1, Git mode, local path, and pinned download URL.

There are **5,484 upstream files**, totaling **10,832,594 bytes**. Only selected paths
were requested from GitHub; the full repository ZIP/TAR was not downloaded. Large or
unrelated `Assets`, other `Content`, and `Plugins` trees are intentionally absent.
This is a maintainable sparse baseline, **not a complete immediately cookable FSD project**.

## Verify or reproduce

From `D:\demo\deep rock mod`:

```powershell
python tools\verify_source_baseline.py
python tools\fetch_source_baseline.py --workers 24
```

The fetcher uses one GitHub commit API request, one recursive tree API request, and
pinned `raw.githubusercontent.com` file requests. It uses Windows' trusted root store
when running on Windows, never disables TLS validation, verifies each Git blob before
writing, and resumes only when an existing file exactly matches the pinned blob.
The verifier is read-only and additionally checks the Unreal package magic of every
`.uasset` and detects unmanifested files under `upstream`.

See [BUILDING.md](BUILDING.md) for the current machine check, hard build blockers,
upstream packaging-tool caveats, and editor-free UAsset tooling options.

## Scope and preservation

No original PAK/ZIP, game installation, `diagnostics`, or upstream Mod asset was edited.
The only task outputs are this baseline and the helper scripts under `tools`.
