"""List file paths from an uncompressed, unencrypted PAK v11 index."""
from pathlib import Path
import argparse
import re
import struct


class Cursor:
    def __init__(self, value):
        self.data, self.pos = value, 0

    def take(self, size):
        result = self.data[self.pos:self.pos + size]
        self.pos += size
        return result

    def u32(self):
        return struct.unpack("<I", self.take(4))[0]

    def i32(self):
        return struct.unpack("<i", self.take(4))[0]

    def u64(self):
        return struct.unpack("<Q", self.take(8))[0]

    def string(self):
        count = self.i32()
        if not count:
            return ""
        raw = self.take(abs(count) * (2 if count < 0 else 1))
        return raw[:-2 if count < 0 else -1].decode(
            "utf-16le" if count < 0 else "ascii"
        )


def list_paths(pak):
    data = pak.read_bytes()
    _, _, index_offset, index_size = struct.unpack_from("<IIQQ", data, len(data) - 204)
    index = Cursor(data[index_offset:index_offset + index_size])
    index.string()
    index.u32()
    index.u64()
    index.u32()
    index.u64()
    index.u64()
    index.take(20)
    index.u32()
    fdi_offset, fdi_size = index.u64(), index.u64()
    index.take(20)
    index.take(index.u32())
    fdi = Cursor(data[fdi_offset:fdi_offset + fdi_size])
    paths = []
    for _ in range(fdi.u32()):
        directory = fdi.string()
        for _ in range(fdi.u32()):
            paths.append(directory.lstrip("/") + fdi.string())
            fdi.i32()
    return paths


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("pak", type=Path)
    parser.add_argument("--match", default="")
    args = parser.parse_args()
    pattern = re.compile(args.match, re.I) if args.match else None
    paths = list_paths(args.pak)
    print(f"entries={len(paths)}")
    for path in paths:
        if pattern is None or pattern.search(path):
            print(path)


if __name__ == "__main__":
    main()
