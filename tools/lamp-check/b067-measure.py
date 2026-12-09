"""Measure fixed rectangles in the B-067 Unity PNG series.

Inputs: capture directory and a CSV with tier,camera,chamber,x,y,width,height.
Coordinates start at the upper-left of the full size PNG.
"""
import argparse
import csv
import sys
import tempfile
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
            raise ValueError(f"invalid rectangle for {image.width}x{image.height} image")
        data = image.convert("RGB").crop((x, y, x + width, y + height)).tobytes()
        pixels = list(zip(data[0::3], data[1::3], data[2::3]))
    size = len(pixels)
    mean_rgb = [sum(channel) / size for channel in zip(*pixels)]
    luma = sum(0.2126 * LINEAR[r] + 0.7152 * LINEAR[g] + 0.0722 * LINEAR[b] for r, g, b in pixels) / size
    white = sum(min(rgb) >= 250 for rgb in pixels)
    clipped = sum(max(rgb) == 255 for rgb in pixels)
    return [size, *[f"{v:.3f}" for v in mean_rgb], f"{luma:.6f}", white, clipped]


def write_measurements(writer, captures_dir, rois):
    writer.writerow(["tier", "weather", "case", "camera", "chamber", "pixels",
                     "r_srgb8", "g_srgb8", "b_srgb8", "y709", "near_white_pixels", "clipped_pixels"])
    for row, roi in enumerate(rois, start=1):
        tier, camera, chamber = roi["tier"], roi["camera"], roi["chamber"]
        coordinates = ", ".join(f"{key}={roi.get(key)}" for key in ("x", "y", "width", "height"))
        context = f"ROI row {row} ({tier}/{camera}, {chamber}, {coordinates})"
        tier_dir = captures_dir / tier
        pattern = f"*/*/{camera}.png"
        captures = sorted(tier_dir.glob(pattern))
        if not captures:
            raise ValueError(f"{context}: No frames matching {tier_dir / pattern}")
        for path in captures:
            try:
                values = measure(path, roi)
            except (OSError, ValueError, TypeError, Image.DecompressionBombError) as error:
                raise ValueError(f"{context}: {path}: {error}") from error
            writer.writerow([tier, path.parent.parent.name, path.parent.name, camera, chamber, *values])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("captures", type=Path)
    parser.add_argument("rois", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    temporary = None
    try:
        with args.rois.open(newline="", encoding="utf-8-sig") as source:
            rois = list(csv.DictReader(source))
        with tempfile.NamedTemporaryFile(
            mode="w", dir=args.output.parent, suffix=".tmp",
            newline="", encoding="utf-8", delete=False,
        ) as destination:
            temporary = Path(destination.name)
            write_measurements(csv.writer(destination), args.captures, rois)
        temporary.replace(args.output)
    except (OSError, ValueError, csv.Error) as error:
        print(error, file=sys.stderr)
        return 1
    finally:
        if temporary is not None:
            temporary.unlink(missing_ok=True)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
