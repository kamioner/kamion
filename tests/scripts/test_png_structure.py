import io
import struct
from zlib import crc32

import pytest
from PIL import Image, PngImagePlugin

from scripts.png_structure import PNG_SIGNATURE, validate_png_chunks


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
