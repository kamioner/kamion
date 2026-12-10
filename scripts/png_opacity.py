"""Inspect native PNG samples and convert renders to RGB8 for display and measurement."""

import warnings
from hashlib import sha256

import numpy as np
from PIL import Image


def frame_rgb8(im: Image.Image) -> Image.Image:
    if im.format == "PNG" and im.mode == "I;16":
        samples = np.asarray(im, dtype=np.uint32)
        gray = ((samples + 128) // 257).astype(np.uint8)
        return Image.fromarray(gray).convert("RGB")
    return im if im.mode == "RGB" else im.convert("RGB")


def has_transparent_pixels(image, stream, path):
    minimum, full = alpha_minimum(image, stream, path)
    return minimum < full


def alpha_minimum(image, stream, path):
    """Return the minimum effective alpha and the value for full opacity."""
    has_alpha = "A" in image.getbands()
    color_key = image.info.get("transparency")
    full = 65535 if is_16bit_png(stream) else 255
    if color_key is None and not has_alpha:
        return full, full
    if image.mode == "I;16":
        return (0 if np.any(np.asarray(image) == color_key) else full), full

    if full == 65535:
        return _alpha_minimum_16bit(path, color_key), full
    if has_alpha:
        return image.getchannel("A").getextrema()[0], full
    return image.convert("RGBA").getchannel("A").getextrema()[0], full


def is_16bit_png(stream):
    # The IHDR bit depth is the first byte after the PNG dimensions.
    position = stream.tell()
    stream.seek(0)
    header = stream.read(25)
    stream.seek(position)
    return header[:8] == b"\x89PNG\r\n\x1a\n" and header[24:25] == b"\x10"


def native_rgb_signature(frame, path, native_16bit):
    """Identify native RGB samples, treating exact RGB8 expansions as RGB8."""
    if not native_16bit:
        return frame.size, 8, sha256(frame.tobytes()).digest()

    # Pillow drops the low bytes of RGB16 during decode. Keep them for identity only.
    rgb = read_native_rgb16(path)
    upper = (rgb >> 8).astype(np.uint8)
    if np.array_equal(upper, rgb & 0xFF):
        # An exact 8-to-16-bit expansion repeats each byte. Hash interleaved RGB8.
        return frame.size, 8, sha256(upper.transpose(1, 2, 0).tobytes()).digest()
    return frame.size, 16, sha256(rgb.tobytes()).digest()


def read_native_rgb16(path):
    """Return native RGB bands in planar order, expanding grayscale to RGB."""
    import rasterio
    from rasterio.errors import NotGeoreferencedWarning

    with warnings.catch_warnings():
        warnings.simplefilter("ignore", NotGeoreferencedWarning)
        with rasterio.open(path, driver="PNG") as png:
            bands = (1, 1, 1) if png.count < 3 else (1, 2, 3)
            return png.read(bands)


def _alpha_minimum_16bit(path, color_key):
    # Pillow reduces 16-bit RGB and alpha samples to 8 bits on load.
    # Use the worldgen PNG driver for this uncommon input.
    import rasterio
    from rasterio.errors import NotGeoreferencedWarning

    with warnings.catch_warnings():
        warnings.simplefilter("ignore", NotGeoreferencedWarning)
        with rasterio.open(path, driver="PNG") as png:
            if color_key is None:
                return int(png.read(png.count).min())
            rgb = png.read((1, 2, 3))
            return 0 if np.any(np.all(rgb == np.asarray(color_key)[:, None, None], axis=0)) else 65535
