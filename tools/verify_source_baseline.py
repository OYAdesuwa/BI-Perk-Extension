#!/usr/bin/env python3
"""Read-only verification of source-manifest.json and all pinned local files."""

from __future__ import annotations

import hashlib
import json
from pathlib import Path

EXPECTED_COMMIT = "a75f2241d9bea93c76beb7a0835e76c91807cd5d"
BASELINE = Path(__file__).resolve().parents[1] / "source-baseline"
MANIFEST = BASELINE / "source-manifest.json"
UPSTREAM = BASELINE / "upstream"
UASSET_MAGIC = b"\xc1\x83\x2a\x9e"


def git_blob_sha1(data: bytes) -> str:
    return hashlib.sha1(f"blob {len(data)}\0".encode("ascii") + data).hexdigest()


def main() -> int:
    manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
    errors: list[str] = []
    if manifest["upstream"]["commit"] != EXPECTED_COMMIT:
        errors.append(f"Unexpected commit: {manifest['upstream']['commit']}")

    records = manifest["files"]
    expected_paths = {record["local_path"] for record in records}
    if len(expected_paths) != len(records):
        errors.append("Manifest contains duplicate local_path values")

    checked = 0
    uasset_count = 0
    total_bytes = 0
    for record in records:
        relative = Path(*record["local_path"].split("/"))
        path = (BASELINE / relative).resolve()
        if BASELINE.resolve() not in path.parents:
            errors.append(f"Path escapes baseline: {record['local_path']}")
            continue
        try:
            data = path.read_bytes()
        except OSError as exc:
            errors.append(f"{record['local_path']}: {exc}")
            continue
        checked += 1
        total_bytes += len(data)
        if len(data) != record["size_bytes"]:
            errors.append(f"{record['local_path']}: size mismatch")
        sha256 = hashlib.sha256(data).hexdigest()
        if sha256 != record["sha256"]:
            errors.append(f"{record['local_path']}: SHA-256 mismatch")
        blob = git_blob_sha1(data)
        if blob != record["git_blob_sha1"]:
            errors.append(f"{record['local_path']}: Git blob SHA-1 mismatch")
        if record["path"].endswith(".uasset"):
            uasset_count += 1
            if not data.startswith(UASSET_MAGIC):
                errors.append(f"{record['local_path']}: invalid UE package magic")

    actual_paths = {
        path.relative_to(BASELINE).as_posix()
        for path in UPSTREAM.rglob("*")
        if path.is_file()
    }
    for missing in sorted(expected_paths - actual_paths):
        errors.append(f"Missing local file: {missing}")
    for extra in sorted(actual_paths - expected_paths):
        errors.append(f"Unmanifested local file: {extra}")
    if checked != manifest["file_count"]:
        errors.append(f"file_count mismatch: checked {checked}")
    if total_bytes != manifest["total_size_bytes"]:
        errors.append(f"total_size_bytes mismatch: measured {total_bytes}")

    result = {
        "commit": manifest["upstream"]["commit"],
        "manifest_files": len(records),
        "verified_files": checked,
        "uasset_magic_verified": uasset_count,
        "total_size_bytes": total_bytes,
        "unmanifested_files": len(actual_paths - expected_paths),
        "status": "PASS" if not errors else "FAIL",
        "errors": errors,
    }
    print(json.dumps(result, ensure_ascii=False, indent=2))
    return 0 if not errors else 1


if __name__ == "__main__":
    raise SystemExit(main())
