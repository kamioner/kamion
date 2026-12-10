"""Road / sky / dark-tone metrics for overcast frames (ADR 0080 r11), same code for renders and street-level photos.

Per image (sRGB 8-bit, image resized to 640 px wide):
  sky       mean RGB of the sky mask (light-metrics.sky_mask)
  road      median RGB of asphalt-like pixels outside the sky mask, if they cover > 50% of the road box
            (x 0.30-0.70, y 0.62-0.92 of the frame; --box to change)
  lt16/lt24 share of pixels with luma below 16 / 24 (crushed blacks)
  veg       10th percentile and median luma of the vegetation pixels (green or dark low-chroma pixels touching the sky band)
Photos: only overcast candidates are kept (sky share >= 12 %, sky saturation < 9 %), as in light-metrics scan.

usage:
  uv run --project tools/worldgen python scripts/road-sky-metrics.py photos <dir> [...]
  uv run --project tools/worldgen python scripts/road-sky-metrics.py frames <dir> [...] [--only id,id [--require-road]]
  A missing or unknown mode produces exit code 2 before scanning any directories.
  In frames, unreadable inputs or directories produce exit code 2, and available measurements
  are still printed. Without --only, each directory must yield at least one measurement.
  With --only, each directory must supply every requested ID.
  With --require-road, every requested frame must be fully opaque before resizing and yield a road sample,
  or the exit code is 2. PNG chunk framing and CRCs are also checked in that mode.
  Exactly black pixels count toward the road box area and never qualify as asphalt.
  The qualifying share is capped by the share of nonblack pixels with saturation below 14%
  and luma below 200 in the native sRGB8 road box before resizing.
  In that mode, different requested IDs in one directory with identical native dimensions and RGB
  samples are all excluded from road metrics and produce exit code 2. Exact RGB8 expansions to RGB16
  count as identical.
  In frames, multiple inputs for the same ID in a directory are excluded and produce exit code 2.
  Either mode accepts --box x0,y0,x1,y1 (normalized bounds in [0, 1], increasing on both axes).
  Pixel bounds are truncated at the resolution being measured. An empty road ROI is reported per image.
"""
import importlib.util
import sys
from pathlib import Path

import numpy as np
from PIL.Image import DecompressionBombError

try:
    from png_opacity import is_16bit_png, native_rgb_signature
except ModuleNotFoundError:
    from scripts.png_opacity import is_16bit_png, native_rgb_signature

spec = importlib.util.spec_from_file_location("lm", Path(__file__).with_name("light-metrics.py"))
lm = importlib.util.module_from_spec(spec)
spec.loader.exec_module(lm)

BOX = (0.30, 0.62, 0.70, 0.92)
MIN_ROAD_SHARE = 0.5
ROAD_SATURATION_PERCENT = 14
ROAD_LUMA_LIMIT = 200


def measure(p: Path, *, require_opaque=False):
    return measure_pixels(lm.load(p, require_opaque=require_opaque))


def road_bounds(width, height):
    x0, y0, x1, y1 = BOX
    return int(x0 * width), int(y0 * height), int(x1 * width), int(y1 * height)


def native_road_coverage(rgb):
    box = np.asarray(rgb.crop(road_bounds(*rgb.size)))
    if box.size == 0:
        return None, 0.0
    mx = box.max(-1).astype(np.uint16)
    mn = box.min(-1)
    nonblack = mx != 0
    low_saturation = (mx - mn) * 100 < mx * ROAD_SATURATION_PERCENT
    # Use the weights from lm.luma with integer arithmetic at the strict cutoff.
    r, g, b = np.moveaxis(box.astype(np.uint32), -1, 0)
    low_luma = 2126 * r + 7152 * g + 722 * b < ROAD_LUMA_LIMIT * 10000
    return (nonblack & low_saturation & low_luma).mean(), (~nonblack).mean()


def measure_pixels(a, *, native_coverage=None):
    h, w, _ = a.shape
    y = lm.luma(a) * 2.55
    mx, mn = a.max(-1), a.min(-1)
    sat = np.where(mx > 1e-6, (mx - mn) / np.maximum(mx, 1e-6), 0)
    m = lm.sky_mask(a)
    out = {"sky_px": float(m.mean() * 100), "lt16": float((y < 16).mean() * 100), "lt24": float((y < 24).mean() * 100)}
    if m.mean() > 0.04:
        out["sky"] = a[m].mean(0) * 255
        out["sky_sat"] = float(np.median(sat[m]) * 100)
        # vegetation against the sky: non-sky pixels within 24 rows below a sky pixel of the same column, green or dark
        below = np.zeros_like(m)
        for s in range(1, 25):
            below[s:] |= m[:-s]
        r, g, b = a[..., 0], a[..., 1], a[..., 2]
        veg = below & ~m & (((g >= r) & (g >= b) & (mx - mn > 0.03)) | (y < 70)) & (y < 150)
        if veg.sum() > 400:
            out["veg_p10"], out["veg_p50"] = float(np.percentile(y[veg], 10)), float(np.percentile(y[veg], 50))
    left, top, right, bottom = road_bounds(w, h)
    roi = (slice(top, bottom), slice(left, right))
    box = a[roi]
    if box.size == 0:
        out["road_status"] = "empty ROI after rounding"
        return out
    bs = sat[roi]
    by = y[roi]
    k = ~m[roi] & (bs < ROAD_SATURATION_PERCENT / 100) & (by < ROAD_LUMA_LIMIT)
    if native_coverage is not None:
        k &= mx[roi] != 0
    road_share = k.mean()
    if native_coverage is not None:
        native_share, black_share = native_coverage
        if native_share is None:
            out["road_status"] = "empty native ROI after rounding"
            return out
        road_share = min(road_share, native_share)
        out["road_native_share"] = float(native_share)
        out["road_black_share"] = float(black_share)
    out["road_px"] = float(road_share * 100)
    if road_share > MIN_ROAD_SHARE:
        out["road"] = np.median(box[k], 0) * 255
    return out


def fmt(v):
    return "/".join(f"{x:.0f}" for x in v)


def report(rows, title, require_road=False):
    print(f"{title}: n={len(rows)}")
    def med(key):
        v = [r[key] for r in rows if key in r]
        return (np.median(np.array(v), 0), len(v)) if v else (None, 0)
    for key in ("sky", "road"):
        v, n = med(key)
        if v is not None:
            print(f"  median {key} RGB {fmt(v)} (mean {np.mean(v):.0f}, B-R {v[2] - v[0]:+.0f}, n={n})")
            q = np.array([np.mean(r[key]) for r in rows if key in r])
            print(f"    {key} mean level p25/p50/p75 = {np.percentile(q, 25):.0f}/{np.percentile(q, 50):.0f}/{np.percentile(q, 75):.0f}")
        elif key == "road" and require_road:
            print("  median road RGB - (n=0)")
    both = [(np.mean(r["road"]), np.mean(r["sky"])) for r in rows if "road" in r and "sky" in r]
    if both:
        d = np.array([s - r for r, s in both])
        print(f"  sky - road level: p25/p50/p75 = {np.percentile(d, 25):.0f}/{np.percentile(d, 50):.0f}/{np.percentile(d, 75):.0f} (n={len(d)})")
    for key in ("lt16", "lt24", "veg_p10", "veg_p50"):
        v, n = med(key)
        if v is not None:
            q = [r[key] for r in rows if key in r]
            print(f"  {key}: p25/p50/p75 = {np.percentile(q, 25):.1f}/{v:.1f}/{np.percentile(q, 75):.1f} (mean {np.mean(q):.1f}, n={n})")


if __name__ == "__main__":
    args = sys.argv[1:]
    if not args:
        print("Missing mode: expected frames or photos", file=sys.stderr)
        sys.exit(2)
    mode, args = args[0], args[1:]
    if mode not in ("frames", "photos"):
        print(f"Unknown mode {mode!r}: expected frames or photos", file=sys.stderr)
        sys.exit(2)
    require_road = "--require-road" in args
    args = [arg for arg in args if arg != "--require-road"]
    requested = set()
    if "--only" in args:
        i = args.index("--only")
        if i + 1 == len(args):
            print("--only: expected a comma-separated list of frame IDs", file=sys.stderr)
            sys.exit(2 if require_road else 1)
        if mode == "frames":
            requested = set(args[i + 1].split(","))
        args = args[:i] + args[i + 2:]
    if "--box" in args:
        i = args.index("--box")
        try:
            x0, y0, x1, y1 = map(float, args[i + 1].split(","))
            if not (0 <= x0 < x1 <= 1 and 0 <= y0 < y1 <= 1):
                raise ValueError
        except (IndexError, ValueError):
            print("--box: expected four finite coordinates x0,y0,x1,y1 "
                  "with 0 <= x0 < x1 <= 1 and 0 <= y0 < y1 <= 1", file=sys.stderr)
            sys.exit(2)
        BOX = (x0, y0, x1, y1)
        args = args[:i] + args[i + 2:]
    if require_road and (not requested or "" in requested or not args):
        print("--require-road: expected frames with --only id,id and at least one frame directory",
              file=sys.stderr)
        sys.exit(2)
    if requested and not args:
        sys.exit("frames --only: expected at least one frame directory")
    incomplete = False
    for d in args:
        rows = []
        missing = requested.copy()
        try:
            files = sorted(Path(d).rglob("*")) if mode == "photos" else sorted(Path(d).iterdir())
        except OSError as exc:
            if mode != "frames":
                raise
            selection = f" ({', '.join(sorted(requested))})" if requested else ""
            print(f"{d}: could not list frames{selection}: {exc}", file=sys.stderr)
            report(rows, d, require_road)
            incomplete = True
            continue
        files = [p for p in files if p.suffix.lower() in lm.EXT
                 and not p.stem.endswith("_mask") and "envcube" not in p.stem]
        if mode == "frames":
            by_id = {}
            for p in files:
                if p.name.startswith(lm.SKIP) or (requested and p.stem not in requested):
                    continue
                by_id.setdefault(p.stem, []).append(p)

            files = []
            for frame_id, paths in by_id.items():
                if len(paths) == 1:
                    files.append(paths[0])
                    continue
                print(f"{d}: frame {frame_id!r}: duplicate inputs: {', '.join(map(str, paths))}",
                      file=sys.stderr)
                missing.discard(frame_id)
                incomplete = True

        measured = {}
        by_pixels = {}
        for p in files:
            missing.discard(p.stem)
            try:
                if require_road:
                    rgb = lm.load_rgb(p, require_opaque=True, check_png_structure=True)
                    with p.open("rb") as stream:
                        fingerprint = native_rgb_signature(rgb, p, is_16bit_png(stream))
                    native_coverage = native_road_coverage(rgb)
                    s = measure_pixels(lm.scaled_pixels(rgb), native_coverage=native_coverage)
                    by_pixels.setdefault(fingerprint, []).append(p)
                else:
                    s = measure(p)
            except SystemExit as exc:
                # The shared opacity check exits for an invalid frame. Keep measuring the batch.
                print(exc, file=sys.stderr)
                incomplete = True
                continue
            except (OSError, DecompressionBombError) as exc:
                if mode == "frames":
                    print(f"{d}: frame {p.stem!r}: could not read {p.name}: {exc}", file=sys.stderr)
                    incomplete = True
                else:
                    print(f"Skipping {p}: {exc}", file=sys.stderr)
                continue
            measured[p] = s

        duplicates = set()
        for paths in by_pixels.values():
            if len(paths) > 1:
                cameras = ", ".join(f"{p.stem!r} ({p})" for p in paths)
                print(f"{d}: road: identical frame pixels for different camera IDs: {cameras}", file=sys.stderr)
                duplicates.update(paths)
                incomplete = True

        for p, s in measured.items():
            if p in duplicates:
                s.pop("road", None)
            elif require_road and "road" not in s:
                reason = s.get("road_status")
                if reason is None:
                    reason = f"{s['road_px']:.6g}% qualifying pixels (requires > {MIN_ROAD_SHARE:.0%})"
                    if s.get("road_black_share"):
                        reason += f"; RGB 0/0/0 excluded ({s['road_black_share']:.6%} of road box)"
                    if s["road_native_share"] <= MIN_ROAD_SHARE:
                        reason += (f"; {s['road_native_share']:.6%} native nonblack pixels with "
                                   f"saturation < {ROAD_SATURATION_PERCENT}% and luma < {ROAD_LUMA_LIMIT}")
                print(f"{d}: frame {p.stem!r}: road: {reason}", file=sys.stderr)
                incomplete = True
            elif "road_status" in s:
                print(f"{p}: road: {s['road_status']}", file=sys.stderr)
            if mode == "photos" and (s["sky_px"] < 12 or s.get("sky_sat", 99) >= 9):
                continue
            rows.append(s)
            if mode == "frames":
                print(f"  {p.stem[:30]:30s} sky {fmt(s['sky']) if 'sky' in s else '-':12s} road {fmt(s['road']) if 'road' in s else '-':12s} "
                      f"lt16 {s['lt16']:.1f} lt24 {s['lt24']:.1f} veg {s.get('veg_p10', float('nan')):.0f}/{s.get('veg_p50', float('nan')):.0f}")
        for frame_id in sorted(missing):
            print(f"{d}: frame {frame_id!r}: missing", file=sys.stderr)
        incomplete |= bool(missing)
        if mode == "frames" and not requested and not rows:
            print(f"{d}: no frames measured", file=sys.stderr)
            incomplete = True
        report(rows, d, require_road)
    if incomplete:
        sys.exit(2)
