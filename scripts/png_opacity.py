"""Check opacity before Pillow converts native PNG samples to RGB."""

import warnings

import numpy as np


def has_transparent_pixels(image, stream, path):
    has_alpha = "A" in image.getbands()
    color_key = image.info.get("transparency")
    if color_key is None and not has_alpha:
        return False
    if image.mode == "I;16":
        return np.any(np.asarray(image) == color_key)

    if is_16bit_png(stream):
        return _has_transparent_pixels_16bit(path, color_key)
    if has_alpha:
        return image.getchannel("A").getextrema()[0] < 255
    return image.convert("RGBA").getchannel("A").getextrema()[0] < 255


def is_16bit_png(stream):
    # The IHDR bit depth is the first byte after the PNG dimensions.
    position = stream.tell()
    stream.seek(0)
    header = stream.read(25)
    stream.seek(position)
    return header[:8] == b"\x89PNG\r\n\x1a\n" and header[24:25] == b"\x10"


def _has_transparent_pixels_16bit(path, color_key):
    # Pillow reduces 16-bit RGB and alpha samples to 8 bits on load.
    # Use the worldgen PNG driver for this uncommon input.
    import rasterio
    from rasterio.errors import NotGeoreferencedWarning

    with warnings.catch_warnings():
        warnings.simplefilter("ignore", NotGeoreferencedWarning)
        with rasterio.open(path, driver="PNG") as png:
            if color_key is None:
                alpha = png.read(png.count)
                return np.any(alpha != np.iinfo(alpha.dtype).max)
            rgb = png.read((1, 2, 3))
            return np.any(np.all(rgb == np.asarray(color_key)[:, None, None], axis=0))
