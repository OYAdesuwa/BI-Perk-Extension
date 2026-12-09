from pathlib import Path
import struct
import zlib

PAK = Path(r"D:\demo\deep rock mod\build-inspector.pak")
OUT = Path(r"D:\demo\deep rock mod\analysis\cooked")
NAMES = ["ItemTooltip", "ItemOverclockTooltip", "ItemUpgradeTooltip"]
data = PAK.read_bytes()

class Cursor:
    def __init__(self, value): self.data, self.pos = value, 0
    def take(self, size):
        result = self.data[self.pos:self.pos + size]
        self.pos += size
        return result
    def u32(self): return struct.unpack("<I", self.take(4))[0]
    def i32(self): return struct.unpack("<i", self.take(4))[0]
    def u64(self): return struct.unpack("<Q", self.take(8))[0]
    def string(self):
        count = self.i32()
        if not count: return ""
        raw = self.take(abs(count) * (2 if count < 0 else 1))
        return raw[:-2 if count < 0 else -1].decode("utf-16le" if count < 0 else "ascii")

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
encoded = index.take(index.u32())
fdi = Cursor(data[fdi_offset:fdi_offset + fdi_size])
paths = []
for _ in range(fdi.u32()):
    directory = fdi.string()
    for _ in range(fdi.u32()):
        paths.append((directory.lstrip("/") + fdi.string(), fdi.i32()))

def entry(offset):
    cursor = Cursor(encoded)
    cursor.pos = offset
    bits = cursor.u32()
    compression = (bits >> 23) & 0x3f
    block_size = bits & 0x3f
    if block_size == 0x3f:
        cursor.u32()
    def varint(bit): return cursor.u32() if bits & (1 << bit) else cursor.u64()
    file_offset, uncompressed = varint(31), varint(30)
    compressed = varint(29) if compression else uncompressed
    return file_offset, uncompressed, compressed, compression

def read_entry(offset, uncompressed, compressed, compression):
    data_file = PAK.open("rb")
    data_file.seek(offset)
    data_file.read(8)
    stored_compressed = struct.unpack("<Q", data_file.read(8))[0]
    stored_uncompressed = struct.unpack("<Q", data_file.read(8))[0]
    method = struct.unpack("<I", data_file.read(4))[0]
    data_file.read(20)
    blocks = []
    if method:
        for _ in range(struct.unpack("<I", data_file.read(4))[0]):
            blocks.append(struct.unpack("<QQ", data_file.read(16)))
    data_file.read(5)
    body_offset = data_file.tell()
    body = data_file.read(stored_compressed)
    if not method:
        return body
    result = bytearray()
    for start, end in blocks:
        relative = start - (body_offset - offset)
        result.extend(zlib.decompress(body[relative:relative + end - start]))
    assert len(result) == stored_uncompressed
    return bytes(result)

for path, encoded_offset in paths:
    if any(f"/{name}." in path for name in NAMES):
        target = OUT / Path(path).name
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(read_entry(*entry(encoded_offset)))
        print(target)
