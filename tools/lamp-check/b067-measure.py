"""Measure fixed rectangles in the B-067 Unity PNG series.

Inputs: capture directory and a CSV with tier,camera,chamber,x,y,width,height.
Coordinates start at the upper-left of the full size PNG.
"""
import argparse
import csv
from pathlib import Path

from PIL import Image


def srgb_linear(code):
    value = code / 255.0
    return value / 12.92 if value <= 0.04045 else ((value + 0.055) / 1.055) ** 2.4


LINEAR = [srgb_linear(i) for i in range(256)]


def measure(path, roi):
    x, y, width, height = (int(roi[key]) for key in ("x", "y", "width", "height"))
    with Image.open(path) as image:
        if min(x, y) < 0 or min(width, height) < 1 or x + width > image.width or y + height > image.height:
            raise ValueError(f"{path}: invalid rectangle {roi}")
        data = image.convert("RGB").crop((x, y, x + width, y + height)).tobytes()
        pixels = list(zip(data[0::3], data[1::3], data[2::3]))
    size = len(pixels)
    mean_rgb = [sum(channel) / size for channel in zip(*pixels)]
    luma = sum(0.2126 * LINEAR[r] + 0.7152 * LINEAR[g] + 0.0722 * LINEAR[b] for r, g, b in pixels) / size
    white = sum(min(rgb) >= 250 for rgb in pixels)
    clipped = sum(max(rgb) == 255 for rgb in pixels)
    return [size, *[f"{v:.3f}" for v in mean_rgb], f"{luma:.6f}", white, clipped]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("captures", type=Path)
    parser.add_argument("rois", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    with args.rois.open(newline="", encoding="utf-8-sig") as source:
        rois = list(csv.DictReader(source))
    with args.output.open("w", newline="", encoding="utf-8") as destination:
        writer = csv.writer(destination)
        writer.writerow(["tier", "weather", "case", "camera", "chamber", "pixels",
                         "r_srgb8", "g_srgb8", "b_srgb8", "y709", "near_white_pixels", "clipped_pixels"])
        for roi in rois:
            captures = sorted((args.captures / roi["tier"]).glob(f"*/*/{roi['camera']}.png"))
            if not captures:
                raise FileNotFoundError(f"No frames for {roi['tier']}/{roi['camera']}")
            for path in captures:
                writer.writerow([roi["tier"], path.parent.parent.name, path.parent.name,
                                 roi["camera"], roi["chamber"], *measure(path, roi)])


if __name__ == "__main__":
    main()
