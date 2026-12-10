"""N-4 berberis metric (review r7 §10 / r8 N-22, ADR 0060): hedge pixels from visual-qa `-Mask ':hedge_'` (<id>_mask.png,
magenta), eroded 2 px; Rec.709 luma p50 and sigma (% of sRGB), mean R-B (%), median HSV saturation (%), mask share.
Frames are measured at 1024 px width like the review. RGB is resized using only source pixels
inside the mask, with bilinear weights normalized by the local mask coverage.
Grayscale PNG16 frames are rounded to RGB8 for measurement, not for native identity checks.
Frame and mask must have identical source dimensions. A mismatched pair is reported and skipped.
An unreadable frame or mask is reported as invalid_image and does not stop the remaining pairs.

With --strict, every selected camera must have a measurement and both its frame and mask must be valid, fully opaque PNGs.
Measured pairs for distinct camera IDs must have different native RGB frames and hedge mask regions.
Incomplete runs still emit all results and exit with code 2.

usage: python scripts/hedge-metrics.py <render dir> [ids...] [--json out] [--strict]
"""
import argparse
import json
import sys
from hashlib import sha256
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

try:
    from png_opacity import has_transparent_pixels, is_16bit_png, native_rgb_signature
    from png_structure import validate_png_chunks
except ModuleNotFoundError:
    from scripts.png_opacity import has_transparent_pixels, is_16bit_png, native_rgb_signature
    from scripts.png_structure import validate_png_chunks

IDS = ["photo-biezenstwa-ground", "hedge_a_close", "hedge_c_along", "g3a_eye_s0362", "g3a_rondo_bie_approach"]
MIN_PIXELS = 50


def masked_rgb(frame, source_mask, sample_mask, size):
    def bilinear(channel):
        return np.asarray(Image.fromarray(channel).resize(size, Image.BILINEAR))[sample_mask]

    # Every selected pixel is inside the nearest-neighbor mask, so its bilinear
    # footprint includes at least one masked source pixel with positive weight.
    coverage = bilinear(source_mask.astype(np.float32))
    rgb = np.asarray(frame)
    channels = [bilinear(rgb[..., band].astype(np.float32) * source_mask) for band in range(3)]
    return np.column_stack(channels) / coverage[:, None] / 255.0


def measure_pair(d: Path, cid: str, *, strict=False):
    f, m = d / f"{cid}.png", d / f"{cid}_mask.png"
    missing = [path.name for path in (f, m) if not path.exists()]
    if missing:
        return {"status": "missing_files", "missing_files": missing}, None
    images = []
    key = None
    for role, path in (("frame", f), ("mask", m)):
        try:
            with path.open("rb") as stream:
                if strict:
                    validate_png_chunks(stream)
                    stream.seek(0)
                with Image.open(stream) as image:
                    if strict and has_transparent_pixels(image, stream, path):
                        return {"status": f"non_opaque_{role}", "role": role, "file": path.name}, None
                    check_identity = strict and role == "frame"
                    native_16bit = check_identity and is_16bit_png(stream)
                    # convert() decodes the full image and returns a copy independent of the file.
                    if role == "frame" and image.format == "PNG" and image.mode == "I;16":
                        native = np.asarray(image, dtype=np.uint32)
                        gray = ((native + 128) // 257).astype(np.uint8)
                        rgb = Image.fromarray(gray).convert("RGB")
                    else:
                        rgb = image.convert("RGB")
                    images.append(rgb)
                    if check_identity:
                        key = native_rgb_signature(rgb, path, native_16bit)
        except (OSError, SyntaxError, ValueError, Image.DecompressionBombError) as error:
            return {"status": "invalid_image", "role": role, "file": path.name, "error": str(error)}, None
    frame, mask_image = images
    if frame.size != mask_image.size:
        return {"status": "dimension_mismatch", "frame_size": list(frame.size),
                "mask_size": list(mask_image.size)}, None
    red, green, blue = np.moveaxis(np.asarray(mask_image), -1, 0)
    source_mask = (red > 0.9 * 255) & (green < 0.15 * 255) & (blue > 0.9 * 255)
    result = stats(frame, source_mask)
    if not strict or "p50" not in result:
        return result, None
    mask_key = (mask_image.size, sha256(np.packbits(source_mask)).digest())
    return result, (key, mask_key)


def stats(frame, source_mask):
    height, width = source_mask.shape
    size = (1024, round(height * 1024 / width))
    mask = np.asarray(Image.fromarray(source_mask).resize(size, Image.NEAREST))
    mask = ndimage.binary_erosion(mask, iterations=2)
    count = int(mask.sum())
    if count < MIN_PIXELS:
        return {"px": count}
    px = masked_rgb(frame, source_mask, mask, size)
    y = (0.2126 * px[:, 0] + 0.7152 * px[:, 1] + 0.0722 * px[:, 2]) * 100
    mx, mn = px.max(1), px.min(1)
    sat = np.where(mx > 1e-6, (mx - mn) / np.maximum(mx, 1e-6), 0) * 100
    return {"px": count, "share": round(float(mask.mean() * 100), 2), "p50": round(float(np.median(y)), 1),
            "sigma": round(float(y.std()), 2), "r_b": round(float((px[:, 0] - px[:, 2]).mean() * 100), 1),
            "sat": round(float(np.median(sat)), 1)}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Measure luminance and color inside hedge masks.")
    parser.add_argument("directory", type=Path, help="directory containing render and mask PNGs")
    parser.add_argument("ids", nargs="*", help="camera IDs (defaults to the standard review cameras)")
    parser.add_argument("--json", type=Path, help="write the per-camera report to this file")
    parser.add_argument("--strict", action="store_true",
                        help="require valid opaque PNGs, distinct frames and mask regions, and a measurement per camera (exit 2 on failure)")
    args = parser.parse_intermixed_args()

    results = {}
    frames = {}
    masks = {}
    incomplete = False
    for cid in dict.fromkeys(args.ids or IDS):
        result, key = measure_pair(args.directory, cid, strict=args.strict)
        if args.strict and "p50" not in result:
            incomplete = True
            diagnostic = result
            if "px" in result:
                diagnostic = f"{result['px']} pixels after erosion (minimum {MIN_PIXELS})"
                result = {"status": "insufficient_pixels", "px": result["px"], "min_px": MIN_PIXELS}
            print(f"{cid}: {diagnostic}", file=sys.stderr)
        elif result.get("status") == "missing_files":
            result = None
        elif key is not None:
            frame_key, mask_key = key
            frames.setdefault(frame_key, []).append(cid)
            masks.setdefault(mask_key, []).append(cid)
        results[cid] = result

    for groups, status, suffix, label in (
        (frames, "duplicate_frame", ".png", "duplicate RGB frames"),
        (masks, "duplicate_mask", "_mask.png", "duplicate hedge masks"),
    ):
        for cameras in groups.values():
            if len(cameras) < 2:
                continue
            incomplete = True
            paths = [str(args.directory / f"{cid}{suffix}") for cid in cameras]
            details = ", ".join(f"{cid} ({path})" for cid, path in zip(cameras, paths))
            print(f"{label}: {details}", file=sys.stderr)
            for cid, path in zip(cameras, paths):
                collision = {"status": status, "file": path, "camera_ids": cameras}
                if results[cid].get("status") == "duplicate_frame":
                    results[cid]["duplicate_mask"] = collision
                else:
                    results[cid] = collision

    for cid, result in results.items():
        print(f"{args.directory.name:16s} {cid:26s} {result}")
    if args.json:
        args.json.write_text(json.dumps(results, indent=1), encoding="utf-8")
    if incomplete:
        sys.exit(2)
