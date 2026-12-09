#!/usr/bin/env python3
"""Fetch the pinned, sparse Build Inspector source baseline from GitHub.

Only writes below ../source-baseline. The full repository archive is never
 downloaded. File bytes are authenticated against GitHub's pinned tree by
recomputing each Git blob SHA-1 before they are stored in the manifest.
"""

from __future__ import annotations

import argparse
import base64
from concurrent.futures import ThreadPoolExecutor, as_completed
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path
import ssl
import sys
import time
from urllib.parse import quote
from urllib.request import Request, urlopen

OWNER = "trumank"
REPO = "drg-mods"
COMMIT = "a75f2241d9bea93c76beb7a0835e76c91807cd5d"
ROOT_FILES = (
    ".gitattributes",
    ".gitignore",
    "Cargo.lock",
    "Cargo.toml",
    "FSD.uproject",
    "LICENSE",
    "README.md",
)
PREFIXES = (
    "Content/_AssemblyStorm/BuildInspector/",
    "Content/_Interop/StateManager/",
    "Content/_ModHub/",
    "Content/ModHub/",
    "Config/",
    "Source/",
    "src/",
)
WORKSPACE = Path(__file__).resolve().parents[1]
BASELINE = WORKSPACE / "source-baseline"
UPSTREAM = BASELINE / "upstream"
MANIFEST = BASELINE / "source-manifest.json"
API_HEADERS = {
    "Accept": "application/vnd.github+json",
    "User-Agent": "DRG-BuildInspector-source-baseline/1.0",
    "X-GitHub-Api-Version": "2022-11-28",
}


def trusted_ssl_context() -> ssl.SSLContext:
    """Use Windows trust without certifi; never disable certificate checks."""
    context = ssl.create_default_context()
    if os.name == "nt":
        certificates = []
        for store in ("ROOT", "CA"):
            for der, encoding, _trust in ssl.enum_certificates(store):
                if encoding == "x509_asn":
                    certificates.append(
                        "-----BEGIN CERTIFICATE-----\n"
                        + base64.encodebytes(der).decode("ascii")
                        + "-----END CERTIFICATE-----\n"
                    )
        if certificates:
            context.load_verify_locations(cadata="".join(certificates))
    return context


SSL_CONTEXT = trusted_ssl_context()


def api_json(url: str) -> dict:
    last_error: Exception | None = None
    for attempt in range(5):
        try:
            request = Request(url, headers=API_HEADERS)
            with urlopen(request, timeout=60, context=SSL_CONTEXT) as response:
                return json.load(response)
        except Exception as exc:  # Network errors differ by Python build.
            last_error = exc
            time.sleep(2**attempt)
    raise RuntimeError(f"GitHub API request failed: {url}: {last_error}")


def selected(tree: list[dict]) -> list[dict]:
    files = [
        item
        for item in tree
        if item.get("type") == "blob"
        and (item["path"] in ROOT_FILES or item["path"].startswith(PREFIXES))
    ]
    paths = [item["path"] for item in files]
    missing = set(ROOT_FILES) - set(paths)
    if missing:
        raise RuntimeError(f"Pinned tree is missing required files: {sorted(missing)}")
    if len(paths) != len(set(paths)):
        raise RuntimeError("Pinned tree returned duplicate file paths")
    return sorted(files, key=lambda item: item["path"])


def git_blob_sha1(data: bytes) -> str:
    return hashlib.sha1(f"blob {len(data)}\0".encode("ascii") + data).hexdigest()


def raw_request(path: str) -> bytes:
    # urllib honors the machine's HTTP(S) proxy configuration on every worker.
    url = (
        f"https://raw.githubusercontent.com/{OWNER}/{REPO}/{COMMIT}/"
        f"{quote(path, safe='/')}"
    )
    last_error: Exception | None = None
    for attempt in range(6):
        try:
            request = Request(
                url,
                headers={
                    "Accept": "application/octet-stream",
                    "Accept-Encoding": "identity",
                    "User-Agent": API_HEADERS["User-Agent"],
                },
            )
            with urlopen(request, timeout=60, context=SSL_CONTEXT) as response:
                payload = response.read()
                if response.status == 200:
                    return payload
                last_error = RuntimeError(
                    f"HTTP {response.status} for {path}: {payload[:200]!r}"
                )
                if response.status not in (408, 425, 429, 500, 502, 503, 504):
                    break
        except Exception as exc:  # Network errors differ by Python build.
            last_error = exc
        time.sleep(min(30, 2**attempt))
    raise RuntimeError(f"Unable to fetch {path}: {last_error}")


def destination_for(path: str) -> Path:
    # Reject traversal even though paths originate from the pinned GitHub tree.
    candidate = (UPSTREAM / Path(*path.split("/"))).resolve()
    if candidate != UPSTREAM.resolve() and UPSTREAM.resolve() not in candidate.parents:
        raise RuntimeError(f"Unsafe upstream path: {path}")
    return candidate


def fetch_one(item: dict) -> dict:
    path = item["path"]
    destination = destination_for(path)
    expected_size = item["size"]
    expected_blob = item["sha"]
    if destination.exists():
        data = destination.read_bytes()
        if len(data) == expected_size and git_blob_sha1(data) == expected_blob:
            pass
        else:
            raise RuntimeError(
                f"Existing file does not match pinned blob; refusing overwrite: {path}"
            )
    else:
        data = raw_request(path)
        if len(data) != expected_size:
            raise RuntimeError(
                f"Size mismatch for {path}: got {len(data)}, expected {expected_size}"
            )
        actual_blob = git_blob_sha1(data)
        if actual_blob != expected_blob:
            raise RuntimeError(
                f"Git blob mismatch for {path}: got {actual_blob}, expected {expected_blob}"
            )
        destination.parent.mkdir(parents=True, exist_ok=True)
        temporary = destination.with_name(f".{destination.name}.{os.getpid()}.tmp")
        try:
            temporary.write_bytes(data)
            os.replace(temporary, destination)
        finally:
            if temporary.exists():
                temporary.unlink()

    return {
        "path": path,
        "local_path": destination.relative_to(BASELINE).as_posix(),
        "size_bytes": len(data),
        "sha256": hashlib.sha256(data).hexdigest(),
        "git_blob_sha1": expected_blob,
        "git_mode": item.get("mode"),
        "source_url": (
            f"https://raw.githubusercontent.com/{OWNER}/{REPO}/{COMMIT}/"
            f"{quote(path, safe='/')}"
        ),
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--workers", type=int, default=24, choices=range(1, 33))
    args = parser.parse_args()

    commit_url = f"https://api.github.com/repos/{OWNER}/{REPO}/commits/{COMMIT}"
    commit = api_json(commit_url)
    if commit.get("sha") != COMMIT:
        raise RuntimeError(f"Commit resolution mismatch: {commit.get('sha')}")
    tree_sha = commit["commit"]["tree"]["sha"]
    tree_url = (
        f"https://api.github.com/repos/{OWNER}/{REPO}/git/trees/{tree_sha}?recursive=1"
    )
    tree_response = api_json(tree_url)
    if tree_response.get("truncated"):
        raise RuntimeError("GitHub returned a truncated tree; refusing partial baseline")
    files = selected(tree_response["tree"])
    print(
        f"Pinned {COMMIT}; selected {len(files)} files, "
        f"{sum(item['size'] for item in files)} bytes",
        flush=True,
    )

    BASELINE.mkdir(parents=True, exist_ok=True)
    UPSTREAM.mkdir(parents=True, exist_ok=True)
    records: list[dict] = []
    with ThreadPoolExecutor(max_workers=args.workers) as executor:
        futures = {executor.submit(fetch_one, item): item for item in files}
        for completed, future in enumerate(as_completed(futures), start=1):
            # Surface the actual path on failure instead of losing it in a pool.
            try:
                records.append(future.result())
            except Exception as exc:
                for pending in futures:
                    pending.cancel()
                raise RuntimeError(f"Download failed: {exc}") from exc
            if completed % 250 == 0 or completed == len(files):
                print(f"Fetched/verified {completed}/{len(files)}", flush=True)

    records.sort(key=lambda item: item["path"])
    manifest = {
        "schema_version": 1,
        "generated_at_utc": datetime.now(timezone.utc).isoformat(),
        "upstream": {
            "repository": f"https://github.com/{OWNER}/{REPO}",
            "commit": COMMIT,
            "commit_date_utc": commit["commit"]["committer"]["date"],
            "commit_message": commit["commit"]["message"],
            "commit_url": commit["html_url"],
            "tree_sha1": tree_sha,
            "tree_api_url": tree_url,
            "tree_truncated": tree_response["truncated"],
            "license": "MIT",
            "license_path": "upstream/LICENSE",
        },
        "retrieval": {
            "method": "GitHub REST commit/tree APIs plus pinned raw.githubusercontent.com files",
            "full_repository_archive_downloaded": False,
            "generated_by": "tools/fetch_source_baseline.py",
            "root_files": list(ROOT_FILES),
            "recursive_prefixes": list(PREFIXES),
            "integrity": "Expected Git blob SHA-1 checked before write; SHA-256 recorded for every local file",
        },
        "baseline_scope": {
            "purpose": "Maintainable sparse Build Inspector source baseline, not a complete immediately cookable FSD project",
            "content_asset_files": sum(
                record["path"].startswith("Content/") for record in records
            ),
            "source_files": sum(
                record["path"].startswith("Source/") for record in records
            ),
            "excluded_large_or_unrelated_trees": ["Assets/", "other Content/", "Plugins/"],
        },
        "file_count": len(records),
        "total_size_bytes": sum(record["size_bytes"] for record in records),
        "files": records,
    }
    temporary_manifest = MANIFEST.with_suffix(".json.tmp")
    temporary_manifest.write_text(
        json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
    )
    os.replace(temporary_manifest, MANIFEST)
    print(
        f"Wrote {MANIFEST} with {len(records)} verified files "
        f"({manifest['total_size_bytes']} bytes)",
        flush=True,
    )
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except KeyboardInterrupt:
        print("Interrupted", file=sys.stderr)
        raise SystemExit(130)
