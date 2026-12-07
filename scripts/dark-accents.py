"""N-2 dark accents metric (review r7 §0 / §10, ADR 0060): per-frame Rec.709 luma (on sRGB values, %) percentiles of the
WorldC control-camera set, mean over the world cameras (vehicle cameras and auxiliary frames excluded).

usage: uv run --project tools/worldgen python scripts/dark-accents.py <render dir> [<render dir> ...] [--json out.json]
       uv run --project tools/worldgen python scripts/dark-accents.py --compare <baseline dir> <candidate dir> [--json out.json]

Sets without world frames report n=0 and null for unavailable aggregate values.
Frames without enough grass pixels report grass_sat as null.
Sets with rejected frames report status "partial" and a list of errors.
The CLI still writes the report and exits with code 2 if any set is partial.
Comparison requires matching, nonempty sets of measured camera IDs, matching
native dimensions per ID, fully opaque frames, and distinct full-resolution RGB
frames within each directory. Its JSON report contains
`comparison` and `sets`, even when the comparison is incomplete.
"""
import argparse
import hashlib
import json
import sys
import warnings
from pathlib import Path

import numpy as np
from PIL import Image

SKIP_PREFIXES = ("cab-", "truck-", "hedge_", "lamp-", "plate-", "trailer-")
SKIP_CAMERA_IDS = {"chase", "chase-hud"}


def luma(a):
    return (0.2126 * a[..., 0] + 0.7152 * a[..., 1] + 0.0722 * a[..., 2]) * 100.0


def frame_stats(im: Image.Image, width=1024):
    if im.width > width:
        im = im.resize((width, round(im.height * width / im.width)), Image.BILINEAR)
    a = np.asarray(im, np.float32) / 255.0
    y = luma(a)
    mx, mn = a.max(-1), a.min(-1)
    sat = np.where(mx > 1e-6, (mx - mn) / np.maximum(mx, 1e-6), 0) * 100
    # grass (D38): green-hue pixels (hue 60-160 deg, G the largest channel, chroma > 0.04) below the horizon half
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    hue = (np.degrees(np.arctan2(np.sqrt(3) * (g - b), 2 * r - g - b)) + 360) % 360
    gm = (hue > 60) & (hue < 160) & (g >= r) & (g >= b) & ((mx - mn) > 0.04)
    gm[: int(a.shape[0] * 0.45)] = False
    gsat = float(np.median(sat[gm])) if gm.sum() > 400 else None
    return {"grass_sat": gsat, "grass_px": float(gm.mean() * 100), "p05": float(np.percentile(y, 5)), "p10": float(np.percentile(y, 10)), "p50": float(np.percentile(y, 50)),
            "lt28": float((y < 28).mean() * 100), "sat50": float(np.median(sat))}


def has_transparent_pixels_16bit(path: Path, color_key):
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


def has_transparent_pixels(image: Image.Image, path: Path, *, native_16bit):
    has_alpha = "A" in image.getbands()
    color_key = image.info.get("transparency")
    if color_key is None and not has_alpha:
        return False
    if image.mode == "I;16":
        return np.any(np.asarray(image) == color_key)
    if native_16bit:
        return has_transparent_pixels_16bit(path, color_key)
    if has_alpha:
        return image.getchannel("A").getextrema()[0] < 255
    return image.convert("RGBA").getchannel("A").getextrema()[0] < 255


def set_stats(d: Path, *, require_opaque=False, check_duplicates=False, native_sizes=None):
    frames = {}
    errors = []
    ids_by_pixels = {}
    for p in sorted(d.glob("*.png")):
        camera_id = p.stem
        if (camera_id in SKIP_CAMERA_IDS or camera_id.startswith(SKIP_PREFIXES)
                or camera_id.endswith("_mask") or "envcube" in camera_id):
            continue
        try:
            with p.open("rb") as stream:
                # The PNG IHDR bit depth is the first byte after the dimensions.
                header = stream.read(25) if require_opaque else b""
                native_16bit = header[:8] == b"\x89PNG\r\n\x1a\n" and header[24:25] == b"\x10"
                with Image.open(stream) as source:
                    if require_opaque and has_transparent_pixels(source, p, native_16bit=native_16bit):
                        raise ValueError("frame contains transparent or translucent pixels")
                    im = source.convert("RGB")
            native_size = im.size
            if check_duplicates:
                pixel_key = (native_size, hashlib.sha256(im.tobytes()).digest())
            frames[camera_id] = frame_stats(im)
        except (OSError, EOFError, SyntaxError, ValueError, Image.DecompressionBombError) as exc:
            errors.append({"camera_id": camera_id, "reason": f"{type(exc).__name__}: {exc}"})
            continue
        if check_duplicates:
            ids_by_pixels.setdefault(pixel_key, []).append(camera_id)
        if native_sizes is not None:
            native_sizes[camera_id] = native_size

    result = {"dir": str(d), "n": len(frames)}
    if errors:
        result.update(status="partial", errors=errors)
    duplicates = [ids for ids in ids_by_pixels.values() if len(ids) > 1]
    if duplicates:
        result["duplicate_camera_ids"] = duplicates
    keys = ["p05", "p10", "p50", "lt28", "sat50"]
    if not frames:
        return {
            **result,
            "mean": dict.fromkeys([*keys, "grass_sat"]) | {"grass_frames": 0},
            "p50_min": None, "p50_max": None, "frames": {},
        }

    mean = {k: round(float(np.mean([f[k] for f in frames.values()])), 2) for k in keys}
    gs = [f["grass_sat"] for f in frames.values() if f["grass_sat"] is not None and f["grass_px"] > 2.0]
    mean["grass_sat"] = round(float(np.mean(gs)), 2) if gs else None
    mean["grass_frames"] = len(gs)
    return {**result, "mean": mean,
            "p50_min": round(min(f["p50"] for f in frames.values()), 1),
            "p50_max": round(max(f["p50"] for f in frames.values()), 1),
            "frames": {
                name: {key: round(value, 2) if value is not None else None for key, value in stats.items()}
                for name, stats in frames.items()
            }}


def compare_sets(baseline, candidate, baseline_sizes, candidate_sizes):
    baseline_ids = baseline["frames"].keys()
    candidate_ids = candidate["frames"].keys()
    missing_ids = sorted(baseline_ids - candidate_ids)
    extra_ids = sorted(candidate_ids - baseline_ids)
    empty_dirs = [r["dir"] for r in (baseline, candidate) if not r["frames"]]
    invalid_frames = any(r.get("errors") or r.get("duplicate_camera_ids") for r in (baseline, candidate))
    dimension_mismatches = [
        {
            "camera_id": camera_id,
            "baseline_dir": baseline["dir"],
            "candidate_dir": candidate["dir"],
            "baseline_size": baseline_sizes[camera_id],
            "candidate_size": candidate_sizes[camera_id],
        }
        for camera_id in sorted(baseline_ids & candidate_ids)
        if baseline_sizes[camera_id] != candidate_sizes[camera_id]
    ]
    return {
        "status": "incomplete" if (
            missing_ids or extra_ids or empty_dirs or invalid_frames or dimension_mismatches
        ) else "complete",
        "missing_ids": missing_ids,
        "extra_ids": extra_ids,
        "empty_dirs": empty_dirs,
        "dimension_mismatches": dimension_mismatches,
    }


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Measure dark accents in WorldC control frames.", allow_abbrev=False)
    parser.add_argument("dirs", nargs="*", type=Path, metavar="DIR")
    parser.add_argument("--json", type=Path, metavar="OUT")
    parser.add_argument("--compare", action="store_true",
                        help="compare camera coverage and native dimensions, requiring opaque, distinct frames")
    args = parser.parse_intermixed_args()
    if args.compare and len(args.dirs) != 2:
        parser.error("--compare requires exactly two directories: baseline and candidate")
    native_sizes = [{}, {}] if args.compare else [None] * len(args.dirs)
    res = [
        set_stats(d, require_opaque=args.compare, check_duplicates=args.compare, native_sizes=sizes)
        for d, sizes in zip(args.dirs, native_sizes, strict=True)
    ]
    for r in res:
        errors = r.get("errors", [])
        for error in errors:
            print(f"{r['dir']}: {error['camera_id']}.png: {error['reason']}", file=sys.stderr)
        for ids in r.get("duplicate_camera_ids", []):
            print(f"{r['dir']}: duplicate RGB frames for camera IDs: {', '.join(ids)}", file=sys.stderr)
        if errors:
            print(f"{r['dir']}: n={r['n']}/{r['n'] + len(errors)} (partial)"
                  f" mean {r['mean']} p50 {r['p50_min']}-{r['p50_max']}")
        elif r["n"] == 0:
            print(f"{r['dir']}: n=0 (no eligible world camera frames)")
        else:
            print(f"{r['dir']}: n={r['n']} mean {r['mean']} p50 {r['p50_min']}-{r['p50_max']}")
    report = res
    failed = any(r.get("errors") for r in res)
    if args.compare:
        baseline, candidate = res
        comparison = compare_sets(baseline, candidate, *native_sizes)
        failed = comparison["status"] == "incomplete"
        report = {"comparison": comparison, "sets": res}
        message = f"Comparison {comparison['status']}: baseline {baseline['dir']}, candidate {candidate['dir']}"
        if failed:
            missing = ", ".join(comparison["missing_ids"]) or "(none)"
            extra = ", ".join(comparison["extra_ids"]) or "(none)"
            print(f"{message}; missing IDs in candidate: {missing}; extra IDs in candidate: {extra}",
                  file=sys.stderr)
            for directory in comparison["empty_dirs"]:
                print(f"{directory}: no measured world camera IDs", file=sys.stderr)
            for mismatch in comparison["dimension_mismatches"]:
                bw, bh = mismatch["baseline_size"]
                cw, ch = mismatch["candidate_size"]
                print(f"{mismatch['camera_id']}.png: native dimensions differ: "
                      f"{mismatch['baseline_dir']} ({bw}x{bh}) vs {mismatch['candidate_dir']} ({cw}x{ch})",
                      file=sys.stderr)
        else:
            print(f"{message}; {baseline['n']} matching camera IDs")
    if args.json:
        args.json.write_text(json.dumps(report, indent=1, allow_nan=False), encoding="utf-8")
    if failed:
        sys.exit(2)
