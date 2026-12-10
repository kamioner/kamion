import io
import random
import struct
from zlib import compress, crc32

import pytest
from PIL import Image, PngImagePlugin

from scripts.png_structure import PNG_SIGNATURE, validate_png_chunks


def _chunk(kind, payload):
    return struct.pack(">I", len(payload)) + kind + payload + struct.pack(">I", crc32(kind + payload))


def _png(parts, *, width=3, height=2, color=2, depth=8, interlace=0, entries=1):
    header = struct.pack(">IIBBBBB", width, height, depth, color, 0, 0, interlace)
    palette = _chunk(b"PLTE", bytes(3 * entries)) if color == 3 else b""
    return io.BytesIO(
        PNG_SIGNATURE + _chunk(b"IHDR", header) + palette
        + b"".join(_chunk(b"IDAT", part) for part in parts) + _chunk(b"IEND", b"")
    )


@pytest.mark.parametrize("removed", [1, 4])
def test_rejects_missing_adler_bytes_even_with_correct_chunk_crcs(removed):
    payload = compress(bytes(20))
    with pytest.raises(ValueError, match="incomplete PNG IDAT zlib stream"):
        validate_png_chunks(_png([payload[:2], payload[2:-removed]]))


def test_rejects_wrong_adler_with_correct_chunk_crc():
    payload = compress(bytes(20))
    wrong_tail = bytes([payload[-1] ^ 1])
    with pytest.raises(ValueError, match="invalid PNG IDAT zlib stream"):
        validate_png_chunks(_png([payload[:-1], wrong_tail]))


@pytest.mark.parametrize(
    ("color", "depth", "row_bytes"),
    [(0, 1, 2), (0, 2, 2), (0, 4, 3), (0, 8, 4), (0, 16, 7),
     (2, 8, 10), (2, 16, 19), (3, 1, 2), (3, 2, 2), (3, 4, 3), (3, 8, 4),
     (4, 8, 7), (4, 16, 13), (6, 8, 13), (6, 16, 25)],
)
def test_accepts_png_formats_with_checksum_split_across_idat(color, depth, row_bytes):
    payload = compress(bytes(2 * row_bytes))
    validate_png_chunks(_png([payload[:-2], b"", payload[-2:]], color=color, depth=depth))


@pytest.mark.parametrize(("color", "depth", "size"), [(0, 1, 8), (6, 16, 52)])
def test_accepts_adam7_with_empty_passes(color, depth, size):
    # A 3x2 image has nonempty passes 1, 4, 6 and 7, with 1, 1, 1 and 3 pixels.
    validate_png_chunks(_png([compress(bytes(size))], color=color, depth=depth, interlace=1))


@pytest.mark.parametrize(("size", "reason"), [(19, "shorter"), (1_000_000, "exceeds")])
def test_rejects_streams_with_wrong_decompressed_size(size, reason):
    with pytest.raises(ValueError, match=f"PNG IDAT zlib output .*{reason}"):
        validate_png_chunks(_png([compress(bytes(size))]))


@pytest.mark.parametrize("compressible", [False, True])
def test_consumes_input_and_output_across_internal_blocks(compressible):
    size = 1024 * (1024 + 1)
    raw = bytes(size) if compressible else random.Random(871).randbytes(size)
    validate_png_chunks(_png([compress(raw)], width=1024, height=1024, color=0))


def test_accepts_unused_bytes_at_end_of_final_idat():
    validate_png_chunks(_png([compress(bytes(20)) + b"\0" * (64 * 1024)]))


def test_rejects_additional_stream_in_a_later_idat():
    with pytest.raises(ValueError, match="PNG IDAT chunk data after the zlib stream end"):
        validate_png_chunks(_png([compress(bytes(20)), compress(bytes(20))]))


@pytest.mark.parametrize("kind", [b"acTL", b"fcTL", b"fdAT"])
def test_rejects_each_apng_chunk_independently(kind):
    png = io.BytesIO()
    Image.new("RGB", (4, 4), "white").save(png, "PNG")
    data = png.getvalue()
    after_ihdr = len(PNG_SIGNATURE) + 12 + 13
    chunk = struct.pack(">I4sI", 0, kind, crc32(kind))
    with pytest.raises(ValueError, match=f"APNG {kind.decode()} chunk"):
        validate_png_chunks(io.BytesIO(data[:after_ihdr] + chunk + data[after_ihdr:]))


@pytest.mark.parametrize(
    ("default_image", "animation_frames"),
    [(False, 2), (True, 2), (True, 1)],
)
def test_rejects_apng_with_or_without_separate_default_image(default_image, animation_frames):
    first = Image.new("RGB", (4, 4), "white")
    later = [Image.new("RGB", first.size, "black")]
    if default_image and animation_frames == 2:
        later.append(first)
    png = io.BytesIO()
    first.save(png, "PNG", save_all=True, append_images=later, default_image=default_image)
    png.seek(0)
    with Image.open(png) as apng:
        assert apng.n_frames == animation_frames + int(default_image)
    png.seek(0)
    with pytest.raises(ValueError, match="APNG acTL chunk"):
        validate_png_chunks(png)


def test_accepts_apng_chunk_names_inside_static_png_metadata():
    png = io.BytesIO()
    metadata = PngImagePlugin.PngInfo()
    metadata.add_text("Comment", "acTL fcTL fdAT")
    Image.new("RGB", (4, 4), "white").save(png, "PNG", pnginfo=metadata)
    png.seek(0)
    validate_png_chunks(png)


@pytest.mark.parametrize("after_idat", [False, True], ids=["before-IDAT", "after-IDAT"])
def test_rejects_unknown_critical_chunk(after_idat):
    png = io.BytesIO()
    metadata = PngImagePlugin.PngInfo()
    metadata.add(b"VpAG", b"test metadata", after_idat=after_idat)
    Image.new("RGB", (4, 4), "white").save(png, "PNG", pnginfo=metadata)
    png.seek(0)
    with pytest.raises(ValueError, match="unknown critical PNG chunk VpAG"):
        validate_png_chunks(png)


@pytest.mark.parametrize("bits", [1, 8])
def test_accepts_palette_with_unknown_ancillary_chunk(bits):
    png = io.BytesIO()
    metadata = PngImagePlugin.PngInfo()
    metadata.add(b"vpAG", b"test metadata")
    image = Image.new("P", (4, 4), 1)
    image.putpalette([0, 0, 0, 255, 255, 255])
    image.save(png, "PNG", pnginfo=metadata, bits=bits)
    assert b"PLTE" in png.getvalue() and b"vpAG" in png.getvalue()
    png.seek(0)
    validate_png_chunks(png)


@pytest.mark.parametrize(
    ("palette", "after_idat"),
    [(b"\0\0\0", False), (b"\xff\xff\xff", False), (b"\xff\xff\xff", True)],
    ids=["identical-before-IDAT", "different-before-IDAT", "different-after-IDAT"],
)
def test_rejects_duplicate_palette(palette, after_idat):
    payload = compress(bytes(8))
    png = _png([payload], color=3).getvalue()
    offset = len(png) - len(_chunk(b"IEND", b""))
    if not after_idat:
        offset -= len(_chunk(b"IDAT", payload))
    duplicate = png[:offset] + _chunk(b"PLTE", palette) + png[offset:]
    with pytest.raises(ValueError, match="duplicate PNG PLTE chunk"):
        validate_png_chunks(io.BytesIO(duplicate))


def test_rejects_indexed_png_without_palette():
    palette = _chunk(b"PLTE", b"\0\0\0")
    png = _png([compress(bytes(8))], color=3).getvalue()
    without_palette = png.replace(palette, b"", 1)
    with pytest.raises(ValueError, match="missing PNG PLTE chunk for indexed image"):
        validate_png_chunks(io.BytesIO(without_palette))


@pytest.mark.parametrize(("color", "size"), [(2, 20), (3, 8), (6, 26)], ids=["RGB", "indexed", "RGBA"])
@pytest.mark.parametrize("bad_crc", [False, True], ids=["valid-CRC", "bad-CRC"])
def test_rejects_palette_after_image_data(color, size, bad_crc):
    palette = _chunk(b"PLTE", b"\0\0\0")
    png = _png([compress(bytes(size))], color=color).getvalue().replace(palette, b"", 1)
    offset = len(png) - len(_chunk(b"IEND", b""))
    if bad_crc:
        palette = palette[:-1] + bytes([palette[-1] ^ 1])
    reason = "PNG PLTE chunk CRC mismatch" if bad_crc else "PNG PLTE chunk must precede IDAT"
    with pytest.raises(ValueError, match=reason):
        validate_png_chunks(io.BytesIO(png[:offset] + palette + png[offset:]))


@pytest.mark.parametrize(("color", "size"), [(2, 20), (6, 26)], ids=["RGB", "RGBA"])
def test_accepts_optional_palette_before_image_data(color, size):
    png = _png([b"", compress(bytes(size))], color=color).getvalue()
    offset = len(PNG_SIGNATURE) + 12 + 13
    palette = _chunk(b"PLTE", b"\0\0\0")
    validate_png_chunks(io.BytesIO(png[:offset] + palette + png[offset:]))


@pytest.mark.parametrize(("color", "depth"), [
    (0, 1), (0, 2), (0, 4), (0, 8), (0, 16), (4, 8), (4, 16),
])
def test_grayscale_rejects_palette_after_checking_crc(color, depth):
    channels = 1 if color == 0 else 2
    row_size = 1 + (3 * channels * depth + 7) // 8
    png = _png([compress(bytes(2 * row_size))], color=color, depth=depth).getvalue()
    validate_png_chunks(io.BytesIO(png))

    offset = len(PNG_SIGNATURE) + 12 + 13
    palette = _chunk(b"PLTE", bytes(6))
    bad_crc = palette[:-1] + bytes([palette[-1] ^ 1])
    with pytest.raises(ValueError, match="PNG PLTE chunk CRC mismatch"):
        validate_png_chunks(io.BytesIO(png[:offset] + bad_crc + png[offset:]))
    with pytest.raises(ValueError, match=rf"PNG PLTE chunk is forbidden for grayscale color type {color}\b"):
        validate_png_chunks(io.BytesIO(png[:offset] + palette + png[offset:]))


def _png_with_palette(color, depth, length):
    channels = {2: 3, 3: 1, 6: 4}[color]
    row_size = 1 + (3 * channels * depth + 7) // 8
    header = struct.pack(">IIBBBBB", 3, 2, depth, color, 0, 0, 0)
    return io.BytesIO(
        PNG_SIGNATURE + _chunk(b"IHDR", header) + _chunk(b"PLTE", bytes(length))
        + _chunk(b"IDAT", compress(bytes(2 * row_size))) + _chunk(b"IEND", b"")
    )


@pytest.mark.parametrize(("color", "depth", "entries"), [
    (3, 1, 1), (3, 1, 2), (3, 2, 4), (3, 4, 12), (3, 4, 16), (3, 8, 256),
    (2, 8, 1), (2, 8, 256), (6, 8, 256),
])
def test_accepts_valid_palette_size(color, depth, entries):
    validate_png_chunks(_png_with_palette(color, depth, 3 * entries))


@pytest.mark.parametrize(("color", "depth", "length", "reason"), [
    (3, 4, 0, "complete RGB entries"),
    (3, 4, 49, "complete RGB entries"),
    (3, 4, 51, "bit depth limit"),
    (3, 1, 9, "bit depth limit"),
    (3, 2, 15, "bit depth limit"),
    (3, 8, 771, "complete RGB entries"),
    (2, 8, 771, "complete RGB entries"),
    (6, 8, 2, "complete RGB entries"),
])
def test_rejects_invalid_palette_size(color, depth, length, reason):
    with pytest.raises(ValueError, match=f"PNG PLTE .*{reason}"):
        validate_png_chunks(_png_with_palette(color, depth, length))


@pytest.mark.parametrize(("color", "key"), [
    (2, bytes(6)),
    (3, bytes(1)),
], ids=["RGB-optional-palette", "indexed"])
def test_transparency_requires_palette_first_when_present(color, key):
    png = _png_with_palette(color, 8, 3).getvalue()
    palette = _chunk(b"PLTE", bytes(3))
    transparency = _chunk(b"tRNS", key)

    validate_png_chunks(io.BytesIO(png.replace(palette, palette + transparency, 1)))
    with pytest.raises(ValueError, match="PNG tRNS chunk must follow PLTE"):
        validate_png_chunks(io.BytesIO(png.replace(palette, transparency + palette, 1)))

    without_palette = io.BytesIO(png.replace(palette, transparency, 1))
    if color == 3:
        with pytest.raises(ValueError, match="PNG tRNS chunk must follow PLTE"):
            validate_png_chunks(without_palette)
    else:
        validate_png_chunks(without_palette)


@pytest.mark.parametrize("reverse", [False, True])
def test_rejects_duplicate_transparency_in_either_order(reverse):
    idat = _chunk(b"IDAT", compress(bytes(20)))
    png = _png([compress(bytes(20))]).getvalue()
    keys = [_chunk(b"tRNS", bytes(6)), _chunk(b"tRNS", bytes([0, 1]) * 3)]
    if reverse:
        keys.reverse()
    with pytest.raises(ValueError, match="duplicate PNG tRNS chunk"):
        validate_png_chunks(io.BytesIO(png.replace(idat, b"".join(keys) + idat, 1)))


@pytest.mark.parametrize("after", [b"", compress(bytes(20))], ids=["empty-IDAT", "nonempty-IDAT"])
def test_rejects_transparency_after_first_idat(after):
    payload = compress(bytes(20))
    parts = [after] if after else [after, payload]
    png = _png(parts).getvalue()
    idat = _chunk(b"IDAT", after)
    with pytest.raises(ValueError, match="PNG tRNS chunk must precede IDAT"):
        validate_png_chunks(io.BytesIO(png.replace(idat, idat + _chunk(b"tRNS", bytes(6)), 1)))


@pytest.mark.parametrize(("color", "row_bytes", "length", "reason"), [
    (0, 4, 1, "expects 2 bytes"),
    (0, 4, 2, None),
    (0, 4, 3, "expects 2 bytes"),
    (2, 10, 5, "expects 6 bytes"),
    (2, 10, 6, None),
    (2, 10, 7, "expects 6 bytes"),
    (3, 4, 1, None),
    (3, 4, 2, None),
    (3, 4, 3, "3 alpha values but PLTE has 2 entries"),
    (4, 7, 2, "alpha channel"),
    (6, 13, 6, "alpha channel"),
])
def test_transparency_payload_matches_color_type(color, row_bytes, length, reason):
    payload = compress(bytes(2 * row_bytes))
    png = _png([payload], color=color, entries=2).getvalue()
    idat = _chunk(b"IDAT", payload)
    trns = _chunk(b"tRNS", bytes([255]) * length)
    image = io.BytesIO(png.replace(idat, trns + idat, 1))

    if reason is None:
        validate_png_chunks(image)
    else:
        with pytest.raises(ValueError, match=f"PNG tRNS .*{reason}"):
            validate_png_chunks(image)


@pytest.mark.parametrize(("depth", "entries"), [(1, 1), (2, 2), (4, 12), (8, 63)])
def test_indexed_png_checks_last_sample_and_ignores_row_padding(depth, entries):
    width = 8 // depth + 1
    padding = (1 << (8 - depth)) - 1
    for index in (entries - 1, entries):
        last = (index << (8 - depth)) | padding
        payload = compress(bytes([0, 0, last]))
        png = _png([payload], width=width, height=1, color=3, depth=depth, entries=entries)
        if index < entries:
            validate_png_chunks(png)
        else:
            with pytest.raises(ValueError, match=f"palette index {entries} .* PLTE with {entries} entries"):
                validate_png_chunks(png)


@pytest.mark.parametrize(("filter_type", "filtered"), [
    (0, (3, 3, 3)), (1, (3, 0, 0)), (2, (1, 1, 1)), (3, (2, 1, 1)), (4, (1, 0, 0)),
])
def test_indexed_png_validates_unfiltered_rows_across_split_idat(filter_type, filtered):
    first_row = bytes([0, 2, 2, 2])
    for increment in (0, 1):
        first, second, third = filtered
        data = first_row + bytes([filter_type, first, second, third + increment])
        parts = [bytes([byte]) for byte in compress(data)]
        png = _png(parts, color=3, entries=4)
        if increment:
            with pytest.raises(ValueError, match="palette index 4"):
                validate_png_chunks(png)
        else:
            validate_png_chunks(png)


def test_indexed_png_carries_filtered_padding_into_next_row():
    # One 4-bit pixel per row. Subtracting the previous byte borrows from its high nibble.
    data = bytes([0, 0x1F, 2, 0x01])
    with pytest.raises(ValueError, match="palette index 2"):
        validate_png_chunks(_png([compress(data)], width=1, color=3, depth=4, entries=2))


def test_indexed_adam7_resets_previous_row_at_every_nonempty_pass():
    # A 3x2 image uses passes 1, 4, 6, 7. Up sees zero on the first row of each.
    for last, should_pass in [(0x1F, True), (0x2F, False)]:
        data = bytes([2, 0x1F, 2, 0x1F, 2, 0x1F, 2, 0x11, last])
        png = _png([compress(data)], color=3, depth=4, interlace=1, entries=2)
        if should_pass:
            validate_png_chunks(png)
        else:
            with pytest.raises(ValueError, match="palette index 2"):
                validate_png_chunks(png)


def test_indexed_png_keeps_a_partial_scanline_between_inflate_blocks():
    width = 70_000
    row = bytes([0]) + bytes(width - 1)
    validate_png_chunks(_png([compress(row + b"\x01")], width=width, height=1, color=3, entries=2))
    with pytest.raises(ValueError, match="palette index 2"):
        validate_png_chunks(_png([compress(row + b"\x02")], width=width, height=1, color=3, entries=2))
