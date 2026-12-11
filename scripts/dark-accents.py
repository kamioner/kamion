"""N-2 dark accents metric (review r7 §0 / §10, ADR 0060): per-frame Rec.709 luma (on sRGB values, %) percentiles of the
WorldC control-camera set, mean over the world cameras (vehicle cameras and auxiliary frames excluded).

usage: uv run --project tools/worldgen python scripts/dark-accents.py <render dir> [<render dir> ...] [--json out.json]
       uv run --project tools/worldgen python scripts/dark-accents.py --compare <baseline dir> <candidate dir> [--json out.json]

Sets without world frames report n=0 and null for unavailable aggregate values.
Frames without enough grass pixels report grass_sat as null.
Sets with rejected frames report status "partial" and a list of errors.
The CLI still writes the report and exits with code 2 if any set is partial.
Comparison requires matching, nonempty sets of measured camera IDs, matching
native dimensions per ID, structurally valid and fully opaque PNGs, and distinct native RGB
frames for different camera IDs within and across directories. Its JSON report also includes
`grass_comparison` with D38 coverage and means over shared grass camera IDs, excluding IDs
involved in cross-directory pixel collisions. Grass coverage does
not affect the luminance verdict or the exit code.
"""
import argparse
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image

try:
    from png_opacity import has_transparent_pixels, is_16bit_png, native_rgb_signature
    from png_structure import validate_png_chunks
except ModuleNotFoundError:
    from scripts.png_opacity import has_transparent_pixels, is_16bit_png, native_rgb_signature
    from scripts.png_structure import validate_png_chunks

SKIP_PREFIXES = ("cab-", "truck-", "hedge_", "lamp-", "plate-", "trailer-")
SKIP_CAMERA_IDS = {"chase", "chase-hud"}
# MirrorDump filenames excluded by the Visual QA launcher (case-insensitive).
MIRROR_DUMP_FILENAMES = {"mirror_l.png", "mirror_r.png"}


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


def mean_grass_saturation(values):
    return round(float(np.mean(values)), 2) if values else None


def set_stats(d: Path, *, require_valid_png=False, require_opaque=False, check_duplicates=False,
              native_sizes=None, grass_by_camera=None, pixel_index=None):
    frames = {}
    errors = []
    frames_by_pixels = pixel_index if pixel_index is not None else {}
    for p in sorted(d.glob("*.png")):
        camera_id = p.stem
        if (p.name.lower() in MIRROR_DUMP_FILENAMES
                or camera_id in SKIP_CAMERA_IDS or camera_id.startswith(SKIP_PREFIXES)
                or camera_id.endswith("_mask") or "envcube" in camera_id):
            continue
        try:
            with p.open("rb") as stream:
                if require_valid_png:
                    validate_png_chunks(stream)
                    stream.seek(0)
                with Image.open(stream) as source:
                    if require_opaque and has_transparent_pixels(source, stream, p):
                        raise ValueError("frame contains transparent or translucent pixels")
                    if source.mode == "I;16":
                        # Pillow clips grayscale samples above 255 on direct RGB conversion.
                        native = np.asarray(source, dtype=np.uint32)
                        gray = ((native + 128) // 257).astype(np.uint8)
                        im = Image.fromarray(gray).convert("RGB")
                    else:
                        im = source.convert("RGB")
                    if check_duplicates:
                        pixel_key = native_rgb_signature(im, p, is_16bit_png(stream))
            native_size = im.size
            frames[camera_id] = frame_stats(im)
        except (OSError, EOFError, SyntaxError, ValueError, Image.DecompressionBombError) as exc:
            errors.append({"camera_id": camera_id, "reason": f"{type(exc).__name__}: {exc}"})
            continue
        if check_duplicates:
            frames_by_pixels.setdefault(pixel_key, {})[camera_id] = p
        if native_sizes is not None:
            native_sizes[camera_id] = native_size

    result = {"dir": str(d), "n": len(frames)}
    if errors:
        result.update(status="partial", errors=errors)
    duplicates = [list(matches) for matches in frames_by_pixels.values() if len(matches) > 1]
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
    grass = {
        camera_id: stats["grass_sat"] for camera_id, stats in frames.items()
        if stats["grass_sat"] is not None and stats["grass_px"] > 2.0
    }
    if grass_by_camera is not None:
        grass_by_camera.update(grass)
    mean["grass_sat"] = mean_grass_saturation(list(grass.values()))
    mean["grass_frames"] = len(grass)
    return {**result, "mean": mean,
            "p50_min": round(min(f["p50"] for f in frames.values()), 1),
            "p50_max": round(max(f["p50"] for f in frames.values()), 1),
            "frames": {
                name: {key: round(value, 2) if value is not None else None for key, value in stats.items()}
                for name, stats in frames.items()
            }}


def compare_grass(baseline, candidate):
    shared = sorted(baseline.keys() & candidate.keys())
    baseline_only = sorted(baseline.keys() - candidate.keys())
    candidate_only = sorted(candidate.keys() - baseline.keys())
    if not baseline and not candidate:
        status = "empty"
    elif not shared:
        status = "no_overlap"
    elif baseline_only or candidate_only:
        status = "partial"
    else:
        status = "matched"
    return {
        "status": status,
        "shared_ids": shared,
        "baseline_only_ids": baseline_only,
        "candidate_only_ids": candidate_only,
        "shared_count": len(shared),
        "baseline_mean_sat": mean_grass_saturation([baseline[camera_id] for camera_id in shared]),
        "candidate_mean_sat": mean_grass_saturation([candidate[camera_id] for camera_id in shared]),
    }


def cross_directory_pixel_collisions(baseline_pixels, candidate_pixels):
    return [
        {
            "baseline_camera_id": baseline_id,
            "baseline_path": str(baseline_path),
            "candidate_camera_id": candidate_id,
            "candidate_path": str(candidate_path),
        }
        for signature, baseline_frames in baseline_pixels.items()
        for baseline_id, baseline_path in baseline_frames.items()
        for candidate_id, candidate_path in candidate_pixels.get(signature, {}).items()
        if baseline_id != candidate_id
    ]


def compare_sets(baseline, candidate, baseline_sizes, candidate_sizes, pixel_collisions):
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
            missing_ids or extra_ids or empty_dirs or invalid_frames or dimension_mismatches or pixel_collisions
        ) else "complete",
        "missing_ids": missing_ids,
        "extra_ids": extra_ids,
        "empty_dirs": empty_dirs,
        "dimension_mismatches": dimension_mismatches,
        "cross_directory_pixel_collisions": pixel_collisions,
    }


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Measure dark accents in WorldC control frames.", allow_abbrev=False)
    parser.add_argument("dirs", nargs="*", type=Path, metavar="DIR")
    parser.add_argument("--json", type=Path, metavar="OUT")
    parser.add_argument("--compare", action="store_true",
                        help="compare camera coverage, native dimensions and RGB identity across camera IDs")
    args = parser.parse_intermixed_args()
    if args.compare and len(args.dirs) != 2:
        parser.error("--compare requires exactly two directories: baseline and candidate")
    native_sizes = [{}, {}] if args.compare else [None] * len(args.dirs)
    grass_samples = [{}, {}] if args.compare else [None] * len(args.dirs)
    pixel_indexes = [{}, {}] if args.compare else [None] * len(args.dirs)
    res = [
        set_stats(d, require_valid_png=args.compare, require_opaque=args.compare,
                  check_duplicates=args.compare, native_sizes=sizes, grass_by_camera=grass,
                  pixel_index=pixels)
        for d, sizes, grass, pixels in zip(args.dirs, native_sizes, grass_samples, pixel_indexes, strict=True)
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
        pixel_collisions = cross_directory_pixel_collisions(*pixel_indexes)
        comparison = compare_sets(baseline, candidate, *native_sizes, pixel_collisions)
        for collision in pixel_collisions:
            baseline_id, candidate_id = collision["baseline_camera_id"], collision["candidate_camera_id"]
            for samples in grass_samples:
                samples.pop(baseline_id, None)
                samples.pop(candidate_id, None)
            print(f"Identical native RGB under different camera IDs: "
                  f"baseline {baseline_id} ({collision['baseline_path']}) vs "
                  f"candidate {candidate_id} ({collision['candidate_path']})", file=sys.stderr)
        grass_comparison = compare_grass(*grass_samples)
        failed = comparison["status"] == "incomplete"
        report = {"comparison": comparison, "sets": res, "grass_comparison": grass_comparison}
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
        shared = ", ".join(grass_comparison["shared_ids"]) or "(none)"
        baseline_only = ", ".join(grass_comparison["baseline_only_ids"]) or "(none)"
        candidate_only = ", ".join(grass_comparison["candidate_only_ids"]) or "(none)"
        print(f"D38 grass coverage {grass_comparison['status']}: {grass_comparison['shared_count']} shared ({shared});"
              f" baseline only: {baseline_only}; candidate only: {candidate_only}")
        if grass_comparison["shared_count"]:
            print(f"D38 shared mean saturation: {grass_comparison['baseline_mean_sat']:.2f}%"
                  f" -> {grass_comparison['candidate_mean_sat']:.2f}%")
        else:
            print("D38 shared mean saturation: unavailable")
    if args.json:
        args.json.write_text(json.dumps(report, indent=1, allow_nan=False), encoding="utf-8")
    if failed:
        sys.exit(2)
