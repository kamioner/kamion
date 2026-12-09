"""Validate static PNG chunk framing and checksums before decoding pixels."""

import struct
from zlib import crc32

PNG_SIGNATURE = b"\x89PNG\r\n\x1a\n"


def validate_png_chunks(stream):
    """Check framing and CRCs, rejecting APNG and unknown critical chunks."""
    if stream.read(len(PNG_SIGNATURE)) != PNG_SIGNATURE:
        raise ValueError("expected a PNG image (invalid signature)")

    previous = None
    has_idat = False
    while True:
        header = stream.read(8)
        if not header:
            raise ValueError("missing PNG IEND chunk")
        if len(header) != 8:
            raise ValueError("incomplete PNG chunk header (expected complete IEND)")
        length, kind = struct.unpack(">I4s", header)
        if not kind.isalpha() or not kind[2:3].isupper() or length >= 2**31:
            raise ValueError(f"invalid PNG chunk header ({kind!r}, length {length})")
        name = kind.decode("ascii")
        if previous is None and (kind != b"IHDR" or length != 13):
            raise ValueError("PNG must start with a 13-byte IHDR chunk")
        if previous is not None and kind == b"IHDR":
            raise ValueError("duplicate PNG IHDR chunk")
        if kind == b"IDAT" and has_idat and previous != b"IDAT":
            raise ValueError("PNG IDAT chunks must be consecutive")
        if kind == b"IEND" and (length != 0 or not has_idat):
            raise ValueError("PNG IEND must be empty and follow image data")

        checksum = crc32(kind)
        remaining = length
        while remaining:
            block = stream.read(min(remaining, 64 * 1024))
            if not block:
                raise ValueError(f"incomplete PNG {name} chunk payload")
            checksum = crc32(block, checksum)
            remaining -= len(block)
        stored = stream.read(4)
        if len(stored) != 4:
            raise ValueError(f"incomplete PNG {name} chunk CRC")
        if checksum != int.from_bytes(stored, "big"):
            raise ValueError(f"PNG {name} chunk CRC mismatch")
        if kind in (b"acTL", b"fcTL", b"fdAT"):
            raise ValueError(f"APNG {name} chunk is not allowed in a static PNG")
        # PNG marks critical chunks with an uppercase first letter.
        if kind[:1].isupper() and kind not in (b"IHDR", b"PLTE", b"IDAT", b"IEND"):
            raise ValueError(f"unknown critical PNG chunk {name}")
        if kind == b"IEND":
            if stream.read(1):
                raise ValueError("unexpected data after PNG IEND chunk")
            return
        has_idat |= kind == b"IDAT"
        previous = kind
