"""Validate static PNG chunks and the image data stream before decoding pixels."""

import struct
import zlib

PNG_SIGNATURE = b"\x89PNG\r\n\x1a\n"
BLOCK_SIZE = 64 * 1024
INDEXED_COLOR = 3
COLOR_FORMATS = {
    0: (1, (1, 2, 4, 8, 16)),
    2: (3, (8, 16)),
    INDEXED_COLOR: (1, (1, 2, 4, 8)),
    4: (2, (8, 16)),
    6: (4, (8, 16)),
}
ADAM7_PASSES = (
    (0, 0, 8, 8), (4, 0, 8, 8), (0, 4, 4, 8), (2, 0, 4, 4),
    (0, 2, 2, 4), (1, 0, 2, 2), (0, 1, 1, 2),
)


def _image_data_size(ihdr):
    width, height, depth, color, compression, filtering, interlace = struct.unpack(">IIBBBBB", ihdr)
    if not (0 < width < 2**31 and 0 < height < 2**31):
        raise ValueError("invalid PNG IHDR dimensions")
    channels, depths = COLOR_FORMATS.get(color, (0, ()))
    if depth not in depths or compression or filtering or interlace not in (0, 1):
        raise ValueError("invalid PNG IHDR image format")

    size = 0
    passes = ADAM7_PASSES if interlace else ((0, 0, 1, 1),)
    for x, y, dx, dy in passes:
        if x < width and y < height:
            columns = (width - x + dx - 1) // dx
            rows = (height - y + dy - 1) // dy
            # Each nonempty scanline has a filter byte and byte-aligned samples.
            size += rows * (1 + (columns * channels * depth + 7) // 8)
    return size


def _consume_idat(inflater, payload, remaining):
    while True:
        limit = min(BLOCK_SIZE, remaining + 1)
        try:
            produced = len(inflater.decompress(payload, limit))
        except zlib.error as exc:
            raise ValueError(f"cannot read PNG (invalid PNG IDAT zlib stream: {exc})") from exc
        remaining -= produced
        if remaining < 0:
            raise ValueError("PNG IDAT zlib output exceeds the IHDR image size")
        payload = inflater.unconsumed_tail
        if inflater.eof or (not payload and produced < limit):
            return remaining


def validate_png_chunks(stream):
    """Check static PNG framing, CRCs, critical chunks and the zlib stream."""
    if stream.read(len(PNG_SIGNATURE)) != PNG_SIGNATURE:
        raise ValueError("expected a PNG image (invalid signature)")

    previous = None
    has_plte = False
    has_trns = False
    has_idat = False
    inflater = zlib.decompressobj()
    idat_error = None
    image_remaining = 0
    ihdr = bytearray()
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

        if kind == b"IDAT" and length and inflater.eof:
            idat_error = "unexpected PNG IDAT chunk data after the zlib stream end"

        checksum = zlib.crc32(kind)
        remaining = length
        while remaining:
            block = stream.read(min(remaining, BLOCK_SIZE))
            if not block:
                raise ValueError(f"incomplete PNG {name} chunk payload")
            checksum = zlib.crc32(block, checksum)
            remaining -= len(block)
            if kind == b"IHDR":
                ihdr.extend(block)
            elif kind == b"IDAT" and idat_error is None and not inflater.eof:
                # The PNG specification permits unused bytes at the end of the final IDAT.
                try:
                    image_remaining = _consume_idat(inflater, block, image_remaining)
                except ValueError as exc:
                    # Preserve chunk diagnostics, including CRC, before reporting zlib failures.
                    idat_error = str(exc)
        stored = stream.read(4)
        if len(stored) != 4:
            raise ValueError(f"incomplete PNG {name} chunk CRC")
        if checksum != int.from_bytes(stored, "big"):
            raise ValueError(f"PNG {name} chunk CRC mismatch")
        if kind == b"IHDR":
            image_remaining = _image_data_size(ihdr)
            bit_depth, color_type = ihdr[8:10]
        if kind == b"PLTE":
            if has_plte:
                raise ValueError("duplicate PNG PLTE chunk")
            if has_idat:
                raise ValueError("PNG PLTE chunk must precede IDAT")
            if has_trns:
                raise ValueError("PNG tRNS chunk must follow PLTE")
            entries, remainder = divmod(length, 3)
            if remainder or not 1 <= entries <= 256:
                raise ValueError(f"PNG PLTE must contain 1 to 256 complete RGB entries (got {length} bytes)")
            if color_type == INDEXED_COLOR and entries > (1 << bit_depth):
                raise ValueError(f"PNG PLTE has {entries} entries, exceeding the {bit_depth}-bit depth limit")
            has_plte = True
        if kind == b"tRNS":
            if has_trns:
                raise ValueError("duplicate PNG tRNS chunk")
            if has_idat:
                raise ValueError("PNG tRNS chunk must precede IDAT")
            if color_type == INDEXED_COLOR and not has_plte:
                raise ValueError("PNG tRNS chunk must follow PLTE")
            has_trns = True
        if kind in (b"acTL", b"fcTL", b"fdAT"):
            raise ValueError(f"APNG {name} chunk is not allowed in a static PNG")
        # PNG marks critical chunks with an uppercase first letter.
        if kind[:1].isupper() and kind not in (b"IHDR", b"PLTE", b"IDAT", b"IEND"):
            raise ValueError(f"unknown critical PNG chunk {name}")
        if kind == b"IEND":
            if stream.read(1):
                raise ValueError("unexpected data after PNG IEND chunk")
            if idat_error is not None:
                raise ValueError(idat_error)
            if not inflater.eof:
                raise ValueError("incomplete PNG IDAT zlib stream (missing end or Adler-32)")
            if image_remaining:
                raise ValueError("PNG IDAT zlib output is shorter than the IHDR image size")
            if color_type == INDEXED_COLOR and not has_plte:
                raise ValueError("missing PNG PLTE chunk for indexed image (required before IDAT)")
            return
        has_idat |= kind == b"IDAT"
        previous = kind
