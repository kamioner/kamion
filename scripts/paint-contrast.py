"""Road paint vs asphalt contrast from visual-QA frames (review r6 W-H6, ADR 0049 addendum).

For every <id>.png that has a <id>_mask.png (visual-qa.ps1 -Mask ':marking_white', paint slots flat magenta):
  paint   = mask pixels, eroded by 2 px (no edge blend with the asphalt), lower 60 % of the frame (near road);
  asphalt = a ring 4..14 px around the paint (dilated mask minus the paint, minus anything saturated > 0.25 or
            magenta in the mask render) - i.e. the asphalt the eye compares the line with.
Display luma Y' = Rec.709 weights on the sRGB-encoded 0..255 values (the review's "luminancja wyswietlania").
Reports per frame and pooled: paint median / p95 / max-channel p99 (sRGB), asphalt median, ratio = paint/asphalt
median Y' (display) and the linear-light ratio.
Frames with zero asphalt median keep their luminance measurements and report both ratios as null.
The summary counts these frames and uses only available ratios for ratio statistics.
Use --expect-cameras ID,ID to require a measured pair for each listed camera in every directory.
Add --require-ratios to require both contrast ratios for each expected camera.
In this mode, frames and masks must be complete PNGs with valid chunk CRCs and fully opaque at native precision.
An invalid image causes exit code 1 and its pair is skipped.
In this mode, an expected camera's measured alias with both ratios takes precedence over one without them.
In this mode, the summary includes only expected cameras with both ratios that pass the alias and frame checks.
Other available measurements remain in the per-camera report.
If multiple aliases have both ratios, their decoded RGB frames and masks must match at native precision.
Conflicting aliases are reported and that camera is excluded from all summary statistics.
Within each directory, required cameras yielding both ratios must have distinct frames.
A shared frame is identified by its native dimensions and decoded RGB samples and excludes all cameras sharing it.
Across directories, required frames must also have distinct identities, even for different camera IDs.
Colliding frames are excluded from their directory summaries and retain their per-camera measurements.
Across directories, a required camera's selected pairs must have matching native dimensions.
A mismatch excludes that camera from every summary and preserves its per-camera measurements.
Incomplete sets still produce available measurements and return exit code 1 with diagnostics on stderr.
Unreadable images also cause exit code 1, even without --expect-cameras or when an alias supplies a measurement.
"""
import argparse
import json
import sys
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


def srgb_to_lin(v):
    v = v / 255.0
    return np.where(v <= 0.04045, v / 12.92, ((v + 0.055) / 1.055) ** 2.4)


def camera_key(name):
    return name.replace("-", "_")


class ImageReadError(Exception):
    pass


class NonOpaqueImageError(Exception):
    pass


def read_rgb(path: Path, role: str, *, strict=False, identify=False):
    try:
        with path.open("rb") as stream:
            if strict:
                validate_png_chunks(stream)
                stream.seek(0)
            with Image.open(stream) as image:
                if strict and has_transparent_pixels(image, stream, path):
                    raise NonOpaqueImageError(f"{role} {path.name} must be fully opaque")
                if role == "frame" and image.mode == "I;16":
                    signature = native_rgb_signature(image, path, True) if identify else None
                    # Pillow clips grayscale samples above 255 on direct RGB conversion.
                    native = np.asarray(image, dtype=np.uint32)
                    gray = ((native + 128) // 257).astype(np.uint8)
                    return Image.fromarray(gray).convert("RGB"), signature
                rgb = image.convert("RGB")
                signature = native_rgb_signature(rgb, path, is_16bit_png(stream)) if identify else None
                return rgb, signature
    except (OSError, SyntaxError, ValueError, Image.DecompressionBombError) as error:
        raise ImageReadError(f"cannot read {role} {path.name}: {error}") from error


def measure(frame, mask):
    im = np.asarray(frame, dtype=np.float64)
    mk = np.asarray(mask, dtype=np.int32)
    if mk.shape != im.shape:
        return None, "frame and mask dimensions differ"
    h = im.shape[0]
    magenta = (mk[..., 0] > 200) & (mk[..., 1] < 60) & (mk[..., 2] > 200)
    rows = np.zeros(magenta.shape, bool)
    rows[int(h * 0.4):, :] = True
    paint = ndimage.binary_erosion(magenta, iterations=2) & rows
    ring = ndimage.binary_dilation(magenta, iterations=14) & ~ndimage.binary_dilation(magenta, iterations=4) & rows
    mx = im.max(-1)
    mn = im.min(-1)
    sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1), 0)
    ring &= sat < 0.25
    paint_px, asphalt_px = int(paint.sum()), int(ring.sum())
    if paint_px < 200 or asphalt_px < 200:
        return None, f"insufficient sample (paint={paint_px}, asphalt={asphalt_px}; need 200 pixels each)"
    y = im[..., 0] * 0.2126 + im[..., 1] * 0.7152 + im[..., 2] * 0.0722
    pm, am = float(np.median(y[paint])), float(np.median(y[ring]))
    result = {
        "paint_px": paint_px, "asphalt_px": asphalt_px,
        "paint_median": round(pm, 1), "paint_p95": round(float(np.percentile(y[paint], 95)), 1),
        "paint_maxch_p99": round(float(np.percentile(mx[paint], 99)), 1),
        "asphalt_median": round(am, 1),
    }
    if am == 0:
        result.update(status="zero_asphalt_median", ratio_display=None, ratio_linear=None)
        return result, None

    yl = srgb_to_lin(im) @ np.array([0.2126, 0.7152, 0.0722])
    result["ratio_display"] = round(pm / am, 3)
    result["ratio_linear"] = round(float(np.median(yl[paint]) / np.median(yl[ring])), 3)
    return result, None


def main():
    parser = argparse.ArgumentParser(description="Measure road paint and asphalt contrast.")
    parser.add_argument("directories", nargs="+", type=Path)
    parser.add_argument("--json", type=Path, help="write available measurements to this file")
    parser.add_argument(
        "--expect-cameras", metavar="ID,ID", help="comma-separated camera IDs required in every directory"
    )
    parser.add_argument(
        "--require-ratios", action="store_true",
        help="require complete opaque PNGs, distinct required frames and both ratios; "
             "require distinct frames and matching dimensions per camera across directories; "
             "summarize only valid required cameras",
    )
    args = parser.parse_intermixed_args()
    expected = set()
    if args.expect_cameras is not None:
        expected = {camera_key(name.strip()) for name in args.expect_cameras.split(",")}
        if "" in expected:
            parser.error("--expect-cameras requires nonempty comma-separated camera IDs")
    if args.require_ratios and not expected:
        parser.error("--require-ratios requires --expect-cameras")
    required_ratios = expected if args.require_ratios else set()
    directory_reports = []
    sizes_by_camera = {}
    frames_by_signature = {}
    incomplete = False
    for d in args.directories:
        measurements = {}
        seen = set()
        rejected = set()
        ratio_pairs = {}
        cameras_by_frame = {}
        excluded = set()
        problems = {key: [] for key in expected}
        for m in sorted(d.glob("*_mask.png")):
            img = m.with_name(m.name.removesuffix("_mask.png") + ".png")
            key = camera_key(img.stem)
            if not img.is_file():
                if key in problems:
                    problems[key].append(f"missing frame {img.name} for {m.name}")
                continue
            try:
                identify = key in required_ratios
                frame, frame_signature = read_rgb(
                    img, "frame", strict=args.require_ratios, identify=identify,
                )
                mask, mask_signature = read_rgb(
                    m, "mask", strict=args.require_ratios, identify=identify,
                )
            except (ImageReadError, NonOpaqueImageError) as error:
                incomplete = True
                rejected.add(key)
                print(f"{d}: camera {key}: {error}", file=sys.stderr)
                continue
            if key in seen and key not in required_ratios:
                continue
            r, problem = measure(frame, mask)
            if r is not None:
                if key in required_ratios and (r["ratio_display"] is None or r["ratio_linear"] is None):
                    # Keep the first measurement as a fallback until an alias meets the requirement.
                    measurements.setdefault(key, (img.stem, r))
                    problem = r["status"]
                else:
                    if key in required_ratios:
                        signature = (frame_signature, mask_signature)
                        pair = f"{img.name} + {m.name}"
                        cameras_by_frame.setdefault(frame_signature, {}).setdefault(key, (mask_signature, pair))
                        first_signature, first_pair = ratio_pairs.setdefault(key, (signature, pair))
                        if signature != first_signature:
                            incomplete = True
                            excluded.add(key)
                            print(f"{d}: camera {key}: conflicting alias pairs: {first_pair} vs {pair}",
                                  file=sys.stderr)
                        if key in seen:
                            continue
                    measurements[key] = (img.stem, r)
                    seen.add(key)
            if problem is not None and key in problems:
                problems[key].append(f"{img.name} + {m.name}: {problem}")
        for cameras in cameras_by_frame.values():
            if len(cameras) > 1:
                incomplete = True
                excluded.update(cameras)
                shared_mask = len({mask_signature for mask_signature, _ in cameras.values()}) == 1
                duplicate_kind = "frame-mask pair" if shared_mask else "frame"
                pairs = "; ".join(f"{key}: {pair}" for key, (_, pair) in sorted(cameras.items()))
                print(f"{d}: duplicate {duplicate_kind} across required cameras: {pairs}", file=sys.stderr)
        missing = expected - seen
        if missing:
            incomplete = True
            for img in sorted(d.glob("*.png")):
                if img.name.endswith("_mask.png") or not img.is_file():
                    continue
                key = camera_key(img.stem)
                mask = img.with_name(f"{img.stem}_mask.png")
                if key in missing and not mask.is_file():
                    problems[key].append(f"missing mask {mask.name} for {img.name}")
            for key in sorted(missing):
                details = problems[key]
                if not details and key not in rejected:
                    details = [f"missing frame {key}.png and mask {key}_mask.png"]
                for detail in details:
                    print(f"{d}: camera {key}: {detail}", file=sys.stderr)
        available = {key: value for key, value in measurements.items() if key not in excluded}
        summary_keys = required_ratios & seen if args.require_ratios else available.keys()
        for key in sorted(ratio_pairs.keys() & available.keys()):
            (frame_signature, _), _ = ratio_pairs[key]
            sizes_by_camera.setdefault(key, {})[d] = frame_signature[0]
            stem, _ = available[key]
            frames_by_signature.setdefault(frame_signature, {})[d] = (key, f"{stem}.png")
        directory_reports.append((d, available, summary_keys))

    collisions_by_directory = {}
    for copies in frames_by_signature.values():
        if len(copies) > 1:
            incomplete = True
            details = []
            for d, (key, filename) in sorted(copies.items()):
                collisions_by_directory.setdefault(d, set()).add(key)
                details.append(f"{d}: camera {key}: {filename}")
            print(f"duplicate frame across directories: {'; '.join(details)}", file=sys.stderr)

    mismatched_cameras = set()
    for key, sizes in sorted(sizes_by_camera.items()):
        if len(set(sizes.values())) > 1:
            incomplete = True
            mismatched_cameras.add(key)
            details = ", ".join(f"{d} ({width}x{height})" for d, (width, height) in sorted(sizes.items()))
            print(f"camera {key}: pair dimensions differ across directories: {details}", file=sys.stderr)

    res = {}
    for d, available, summary_keys in directory_reports:
        per = dict(available.values())
        summary_keys = summary_keys - mismatched_cameras - collisions_by_directory.get(d, set())
        frames = [result for key, (_, result) in available.items() if key in summary_keys]
        if frames:
            ratios = [v["ratio_display"] for v in frames if v["ratio_display"] is not None]
            per["_summary"] = {
                "frames": len(frames),
                "valid_ratio_frames": len(ratios),
                "invalid_ratio_frames": len(frames) - len(ratios),
                "ratio_display_median": round(float(np.median(ratios)), 3) if ratios else None,
                "ratio_display_min": min(ratios, default=None),
                "paint_median_max": max(v["paint_median"] for v in frames),
                "paint_maxch_p99_max": max(v["paint_maxch_p99"] for v in frames),
                "asphalt_median_median": round(float(np.median([v["asphalt_median"] for v in frames])), 1),
            }
        res[str(d)] = per
        print(f"== {d}")
        for k, v in per.items():
            print(f"  {k:32s} {v}")
    if args.json:
        args.json.write_text(json.dumps(res, indent=1), encoding="utf-8")
    return int(incomplete)


if __name__ == "__main__":
    sys.exit(main())
