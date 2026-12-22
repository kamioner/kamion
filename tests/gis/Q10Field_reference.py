"""Offline reference for KTL edge probes. No Unity or shader execution.
Run from repository root with wgpy.cmd. Periods in metres are WORKING_VALUE.
"""
import os
from pathlib import Path
import struct

from PIL import Image

ROOT = Path(os.environ.get("KTL_INPUT", r"F:\kamion-archiwum\ktl-podlasie"))
WORLD = Path("game/Assets/_Project/Rendering/Textures/World")


def center(tile):
    with (ROOT / f"podlaskie-{tile}.ktl").open("rb") as stream:
        return tuple(v / 100 + 1024 for v in struct.unpack_from("<qq", stream.read(40), 24))


def probe(image, period, origin, scene_center, local):
    # Reduce the centre before adding the sub-metre offset (shader float precision).
    uv = tuple((((s + o) % period + x) % period) / period
               for s, o, x in zip(scene_center, origin, local))
    u, v = uv
    return uv, image.getpixel((int(u * image.width), image.height - 1 - int(v * image.height)))


def rows(center_en, local):
    # Q10Field.shader uses the same integer-compatible periods for every tile.
    x, y = (v % 2048 + d for v, d in zip(center_en, local))
    return tuple((u + slope * v) % period
                 for u, v in ((x, y), (y, x))
                 for slope in (-.75, -.25, .25, .75)
                 for period in (.5, 2, 8))


def main():
    a = center("109-078")
    for layer, period in (("Grass", 7), ("Macro", 53)):
        with Image.open(WORLD / f"T_World_{layer}.png") as image:
            for axis, tile in enumerate(("110-078", "109-079")):
                b = center(tile)
                assert tuple(y - x for x, y in zip(a, b)) == ((2048, 0), (0, 2048))[axis]
                samples = set()
                for i in range(2049):
                    along = i - 1024 if i in (0, 2048) else i - 1024 + 0.125
                    left = (1024, along)[::1 - 2 * axis]
                    right = (-1024, along)[::1 - 2 * axis]
                    uv = tuple(((x + offset) % period) / period for x, offset in zip(a, left))
                    pixel = (int(uv[0] * image.width), image.height - 1 - int(uv[1] * image.height))
                    expected = uv, image.getpixel(pixel)
                    for origin in (a, (a[0] + 4096.25, a[1] - 2048.5)):
                        for c, local in ((a, left), (b, right)):
                            scene = tuple(x - o for x, o in zip(c, origin))
                            if layer == "Grass":
                                restored = tuple(x + o for x, o in zip(scene, origin))
                                assert rows(restored, local) == rows(a, left)
                            result = probe(image, period, origin, scene, local)
                            assert result == expected, (layer, tile, i, origin, result, expected)
                            samples.add(result[1])
                assert len(samples) > 1
                print(layer, image.size, tile, "2049 points, distinct samples", len(samples))


if __name__ == "__main__":
    main()
