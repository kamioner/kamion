"""KTL2 writer (ADR 0546). All integers little endian, no padding.

Header: magic, schema/generator/library versions, grid ID, SW east/north,
EVRF base, seed, source/override/library SHA-256 digests, section count.
Directory immediately follows, one entry per type in ascending order:
type, version, absolute byte offset, stored bytes, raw bytes, record count,
IEEE CRC32 of stored bytes (check before decompression). Payloads are
independent LZ4 blocks without size prefixes. Callers canonicalize records
inside each opaque block by stable source ID and part index.
"""

from collections.abc import Iterable
from dataclasses import dataclass
from struct import Struct
from zlib import crc32

from lz4.block import compress, decompress

MAGIC = b"KTL2"
SCHEMA_VERSION = 2
HEADER = Struct("<4sIIIqqqiQ32s32s32sI")
ENTRY = Struct("<7I")

# WORKING_VALUE safety caps pending measurements across the full dataset.
MAX_SECTIONS = 256
MAX_BLOCK_BYTES = 16 << 20
MAX_TILE_BYTES = 64 << 20
MAX_RECORDS = 1_000_000


@dataclass(frozen=True)
class Header:
    generator_version: int
    library_version: int
    grid_id: int
    east_cm: int
    north_cm: int
    base_evrf_cm: int
    seed: int
    source_sha256: bytes
    overrides_sha256: bytes
    library_sha256: bytes


@dataclass(frozen=True)
class Section:
    type_id: int
    version: int
    count: int
    data: bytes


def encode(header: Header, sections: Iterable[Section]) -> bytes:
    """Return a canonical tile. Reject oversized input before compression."""
    hashes = (header.source_sha256, header.overrides_sha256, header.library_sha256)
    if any(not isinstance(h, bytes) or len(h) != 32 for h in hashes):
        raise ValueError("expected three binary SHA-256 digests")

    by_type = {}
    raw_total = 0
    for section in sections:
        if len(by_type) >= MAX_SECTIONS:
            raise ValueError("too many sections")
        if not 0 < section.type_id <= 0xFFFFFFFF or not 0 < section.version <= 0xFFFFFFFF:
            raise ValueError("section type and version must be positive u32")
        if section.type_id in by_type:
            raise ValueError(f"duplicate section type {section.type_id}")
        if not 0 <= section.count <= MAX_RECORDS:
            raise ValueError("invalid section record count")
        if not isinstance(section.data, bytes) or len(section.data) > MAX_BLOCK_BYTES:
            raise ValueError("expected bounded section bytes")
        raw_total += len(section.data)
        if raw_total > MAX_TILE_BYTES:
            raise ValueError("raw tile too large")
        by_type[section.type_id] = section

    if not by_type:
        raise ValueError("empty KTL2 directory")
    prefix = HEADER.pack(
        MAGIC, SCHEMA_VERSION, header.generator_version, header.library_version,
        header.grid_id, header.east_cm, header.north_cm, header.base_evrf_cm,
        header.seed, *hashes, len(by_type),
    )
    directory = bytearray()
    blocks = []
    offset = len(prefix) + ENTRY.size * len(by_type)
    for type_id in sorted(by_type):
        section = by_type[type_id]
        block = compress(section.data, store_size=False)
        if len(block) > MAX_BLOCK_BYTES or offset + len(block) > MAX_TILE_BYTES:
            raise ValueError("stored block or tile too large")
        directory.extend(ENTRY.pack(
            type_id, section.version, offset, len(block), len(section.data),
            section.count, crc32(block),
        ))
        blocks.append(block)
        offset += len(block)
    return b"".join((prefix, directory, *blocks))


def decode(blob: bytes):
    """Offline reader matching encode(). Returns (Header, {type_id: (version, count, raw)})."""
    if len(blob) > MAX_TILE_BYTES:
        raise ValueError("stored tile too large")
    if len(blob) < HEADER.size:
        raise ValueError("truncated KTL2 header")
    magic, schema, generator, library, grid_id, east, north, base, seed, src, ovr, lib, count = HEADER.unpack_from(blob)
    if magic != MAGIC or schema != SCHEMA_VERSION:
        raise ValueError("invalid KTL2 header")
    if count == 0 or count > MAX_SECTIONS:
        raise ValueError("invalid section count")
    directory = HEADER.size + ENTRY.size * count
    if directory > len(blob):
        raise ValueError("truncated KTL2 directory")
    header = Header(generator, library, grid_id, east, north, base, seed, src, ovr, lib)
    sections = {}
    next_offset = directory
    raw_total = 0
    previous = 0
    for index in range(count):
        type_id, version, offset, stored, raw, records, checksum = ENTRY.unpack_from(blob, HEADER.size + ENTRY.size * index)
        if type_id <= previous or version == 0:
            raise ValueError("invalid KTL2 section order")
        if offset != next_offset or stored == 0 or offset + stored > len(blob):
            raise ValueError("invalid KTL2 section range")
        if stored > MAX_BLOCK_BYTES or raw > MAX_BLOCK_BYTES or records > MAX_RECORDS:
            raise ValueError("KTL2 limit exceeded")
        block = blob[offset:offset + stored]
        if crc32(block) != checksum:
            raise ValueError("KTL2 CRC32 mismatch")
        payload = decompress(block, uncompressed_size=raw)
        if len(payload) != raw:
            raise ValueError("KTL2 raw size mismatch")
        sections[type_id] = (version, records, payload)
        next_offset += stored
        raw_total += raw
        previous = type_id
        if raw_total > MAX_TILE_BYTES:
            raise ValueError("raw tile too large")
    if next_offset != len(blob):
        raise ValueError("trailing KTL2 bytes")
    return header, sections

