"""World lighting / atmosphere metrics (ADR 0080): sky structure and gradient, tonal range, grass variation.

Per image (Rec.709 luma on sRGB values, %):
  p10 / p50 / p90      whole frame
  sky_top / sky_hor    mean luma of the sky pixels in the upper and the lowest third of the sky region
  sky_sigma            luma std-dev after subtracting each sky row's mean (historical cloud structure measure)
  sky_band_sigma       RMS departure of sky row means from a fitted straight line, weighted by sky pixel count
  sky_sat              median HSV saturation of the sky (%)
  grass_sat / grass_sigma   green-hue pixels below the horizon: median saturation, luma std-dev at 16 px blocks (patches)
Sky mask: pixels connected to the top edge that are bright and low-chroma or blue (simple flood by rows; good enough for
street-level frames, same code for renders and photos).

usage:
  uv run --project tools/worldgen python scripts/light-metrics.py frames <dir> [<dir> ...]
      [--require-same-cameras] [--require-sky] [--require-opaque] [--require-distinct-frames] [--json out.json]
  uv run --project tools/worldgen python scripts/light-metrics.py scan <photo dir> [...] [--top 12]   # overcast candidates

Both modes require at least one directory argument. Usage errors exit with code 2 before processing inputs.
With --require-same-cameras, every directory must have the same qualifying camera IDs
(filename stems) as the first directory. A mismatch stops the comparison before reporting.
Frames reports sky coverage as the count of cameras with all sky metrics finite over all qualifying cameras.
With --require-sky, incomplete coverage in any directory exits with code 1 before writing the JSON.
With --require-opaque, any transparent or translucent pixel in a frame exits with code 1
before reporting or writing the JSON. Opacity is checked at the native sample depth.
With --require-distinct-frames, frames must be opaque and each camera's native dimensions
must match across directories. A frame matching both native dimensions and native RGB
samples of another frame is rejected regardless of directory or camera ID. Exact RGB8
expansion to RGB16 counts as the same samples. A mismatch or duplicate
exits with code 1 before reporting or writing the JSON.
Files named .png must also pass PNG chunk validation before measurement.
"""
import argparse
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image

try:
    from png_opacity import has_transparent_pixels, is_16bit_png, native_rgb_signature
    from png_structure import PNG_SIGNATURE, validate_png_chunks
except ModuleNotFoundError:
    from scripts.png_opacity import has_transparent_pixels, is_16bit_png, native_rgb_signature
    from scripts.png_structure import PNG_SIGNATURE, validate_png_chunks

SKIP = ("cab-", "truck-", "trailer-", "hedge_")
EXT = (".png", ".jpg", ".jpeg")
SKY_METRICS = ("sky_top", "sky_hor", "sky_sigma", "sky_band_sigma", "sky_sat")


def load_rgb(p: Path, *, require_opaque=False, check_png_structure=False):
    with p.open("rb") as stream:
        if check_png_structure:
            is_png = stream.read(len(PNG_SIGNATURE)) == PNG_SIGNATURE
            stream.seek(0)
            if is_png:
                try:
                    validate_png_chunks(stream)
                except ValueError as exc:
                    raise OSError(f"{exc} ({p})") from exc
                stream.seek(0)
        with Image.open(stream) as source:
            if require_opaque and has_transparent_pixels(source, stream, p):
                raise SystemExit(f"{p.parent}: camera {p.stem!r}: "
                                 f"frame contains transparent or translucent pixels ({p.name})")
            if source.format == "PNG" and source.mode == "I;16":
                # Pillow clips grayscale samples when converting directly to RGB.
                native = np.asarray(source, dtype=np.uint32)
                gray = ((native + 128) // 257).astype(np.uint8)
                return Image.fromarray(gray).convert("RGB")
            return source.convert("RGB")


def scaled_pixels(im, width=640):
    if im.width > width:
        im = im.resize((width, round(im.height * width / im.width)), Image.BILINEAR)
    return np.asarray(im, np.float32) / 255.0


def load(p: Path, width=640, *, require_opaque=False):
    return scaled_pixels(load_rgb(p, require_opaque=require_opaque), width)


def luma(a):
    return (0.2126 * a[..., 0] + 0.7152 * a[..., 1] + 0.0722 * a[..., 2]) * 100.0


def sky_mask(a):
    y = luma(a)
    mx, mn = a.max(-1), a.min(-1)
    sat = np.where(mx > 1e-6, (mx - mn) / np.maximum(mx, 1e-6), 0)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    green_tolerance = 0.04  # WORKING_VALUE, checked on archived High clear and overcast (ADR 0080).
    blue = (b > r) & (b >= g * (1 - green_tolerance))
    cand = ((y > 55) & (sat < 0.16)) | ((y > 35) & blue & (sat < 0.75))
    h, w = y.shape
    m = np.zeros_like(cand)
    alive = np.ones(w, bool)
    neighbour_radius = 4
    kernel = np.ones(2 * neighbour_radius + 1) / (2 * neighbour_radius + 1)
    for r in range(int(h * 0.75)):
        alive &= cand[r]
        # let a column re-join when its neighbours are sky (lamp posts, wires)
        if r % 4 == 0:
            nb = np.convolve(alive.astype(np.float32), kernel, mode="full")
            nb = nb[neighbour_radius:neighbour_radius + w] > 0.6
            alive |= nb & cand[r]
        m[r] = alive
        if alive.mean() < 0.02:
            break
    return m


def sky_band_sigma(y, mask):
    counts = mask.sum(axis=1)
    rows = np.flatnonzero(counts)
    if rows.size < 3:
        return 0.0
    weights = counts[rows]
    means = y.sum(axis=1, where=mask, dtype=np.float64)[rows] / weights
    height = rows - np.average(rows, weights=weights)
    centered = means - np.average(means, weights=weights)
    slope = np.sum(weights * height * centered) / np.sum(weights * height**2)
    residual = centered - slope * height
    return float(np.sqrt(np.average(residual**2, weights=weights)))


def stats(a):
    y = luma(a)
    mx, mn = a.max(-1), a.min(-1)
    sat = np.where(mx > 1e-6, (mx - mn) / np.maximum(mx, 1e-6), 0) * 100
    out = {"p10": float(np.percentile(y, 10)), "p50": float(np.percentile(y, 50)), "p90": float(np.percentile(y, 90)),
           "clip": float((y > 98).mean() * 100)}
    m = sky_mask(a)
    out["sky_px"] = float(m.mean() * 100)
    if m.mean() > 0.04:
        rows = np.where(m.any(1))[0]
        r0, r1 = rows[0], rows[-1]
        third = max(1, (r1 - r0) // 3)
        top = y[r0:r0 + third][m[r0:r0 + third]]
        bottom = slice(max(r0, r1 - third), r1 + 1)
        hor = y[bottom][m[bottom]]
        out["sky_top"], out["sky_hor"] = float(top.mean()), float(hor.mean())
        # Historical structure metric: within-row variation.
        res = []
        for r in range(r0, r1 + 1):
            if m[r].sum() > 20:
                v = y[r][m[r]]
                res.append(v - v.mean())
        out["sky_sigma"] = float(np.concatenate(res).std()) if res else 0.0
        out["sky_band_sigma"] = sky_band_sigma(y, m)
        out["sky_sat"] = float(np.median(sat[m]))
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    hue = (np.degrees(np.arctan2(np.sqrt(3) * (g - b), 2 * r - g - b)) + 360) % 360
    gm = (hue > 55) & (hue < 165) & (g >= r) & (g >= b) & ((mx - mn) > 0.04)
    gm[: int(a.shape[0] * 0.45)] = False
    out["grass_px"] = float(gm.mean() * 100)
    if gm.sum() > 600:
        out["grass_sat"] = float(np.median(sat[gm]))
        h, w = y.shape
        bl = []
        for by in range(0, h - 15, 16):
            for bx in range(0, w - 15, 16):
                k = gm[by:by + 16, bx:bx + 16]
                if k.mean() > 0.9:
                    bl.append(y[by:by + 16, bx:bx + 16].mean())
        out["grass_sigma"] = float(np.std(bl)) if len(bl) > 8 else float("nan")
    return out


def frame_paths(directory: Path):
    if not directory.is_dir():
        raise SystemExit(f"Expected a frame directory: {directory}")

    paths = {}
    for path in sorted(directory.iterdir()):
        if (path.suffix.lower() not in EXT or path.name.startswith(SKIP)
                or path.stem.endswith("_mask") or "envcube" in path.stem
                or not path.is_file()):
            continue
        if path.stem in paths:
            raise SystemExit(f"Duplicate frame name {path.stem!r}: {paths[path.stem]} and {path}")
        paths[path.stem] = path
    if not paths:
        raise SystemExit(f"No qualifying frames in directory: {directory}")
    return paths


def require_matching_dimensions(inputs):
    references = {}
    for _, paths in inputs:
        for name, path in paths.items():
            try:
                with path.open("rb") as stream:
                    is_png = stream.read(len(PNG_SIGNATURE)) == PNG_SIGNATURE
                    stream.seek(0)
                    if is_png or path.suffix.lower() == ".png":
                        validate_png_chunks(stream)
                        stream.seek(0)
                    with Image.open(stream) as source:
                        width, height = source.size
            except (OSError, ValueError) as exc:
                raise SystemExit(f"camera {name!r}: {path}: {exc}") from exc
            ref_path, ref_width, ref_height = references.setdefault(name, (path, width, height))
            if (width, height) != (ref_width, ref_height):
                raise SystemExit(f"camera {name!r}: native frame dimensions differ: "
                                 f"{ref_path} ({ref_width}x{ref_height}) and {path} ({width}x{height})")


def frames(dirs, out_json, require_same_cameras=False, require_sky=False, *,
           require_opaque=False, require_distinct_frames=False):
    res = []
    keys = ("p10", "p50", "p90", "clip", *SKY_METRICS, "grass_sat", "grass_sigma")
    directories = [Path(d) for d in dirs]
    inputs = [(d, frame_paths(d)) for d in directories]
    if require_same_cameras and inputs:
        reference_dir, reference_paths = inputs[0]
        mismatches = []
        for directory, paths in inputs[1:]:
            missing = sorted(reference_paths.keys() - paths.keys())
            extra = sorted(paths.keys() - reference_paths.keys())
            if missing or extra:
                mismatches.append(f"{directory} (reference: {reference_dir}): "
                                  f"missing camera IDs: {missing}; extra camera IDs: {extra}")
        if mismatches:
            raise SystemExit("\n".join(mismatches))
    if require_distinct_frames:
        require_matching_dimensions(inputs)
    missing_sky = []
    duplicates = []
    seen = {}
    for d, paths in inputs:
        fr = {}
        for name, path in paths.items():
            rgb = load_rgb(path, require_opaque=require_opaque or require_distinct_frames)
            if require_distinct_frames:
                with path.open("rb") as stream:
                    fingerprint = native_rgb_signature(rgb, path, is_16bit_png(stream))
                first_path = seen.get(fingerprint)
                if first_path is None:
                    seen[fingerprint] = path
                else:
                    duplicates.append(f"identical frames: camera {first_path.stem!r} ({first_path}) "
                                      f"and camera {name!r} ({path})")
            fr[name] = stats(scaled_pixels(rgb))
        incomplete = [name for name, metrics in fr.items()
                      if not all(math.isfinite(metrics.get(key, math.nan)) for key in SKY_METRICS)]
        coverage = {"measured": len(fr) - len(incomplete), "total": len(fr)}
        if require_sky and incomplete:
            cameras = ", ".join(f"{name} (sky_px={fr[name]['sky_px']:.6g}%)" for name in incomplete)
            missing_sky.append(f"{d}: sky_coverage={coverage['measured']}/{coverage['total']}; "
                               f"incomplete sky metrics: {cameras}")
        mean = {}
        for k in keys:
            v = [f[k] for f in fr.values() if k in f and math.isfinite(f[k])]
            mean[k] = round(float(np.mean(v)), 2) if v else None
        rounded_frames = {
            name: {key: round(value, 2) if math.isfinite(value) else None for key, value in metrics.items()}
            for name, metrics in fr.items()
        }
        res.append({"dir": str(d), "n": len(fr), "mean": mean, "frames": rounded_frames,
                    "sky_coverage": coverage})
    if duplicates or missing_sky:
        raise SystemExit("\n".join(duplicates + missing_sky))
    for row in res:
        coverage = row["sky_coverage"]
        print(f"{row['dir']}: n={row['n']} sky_coverage={coverage['measured']}/{coverage['total']} "
              + " ".join(f"{k}={row['mean'][k]}" for k in keys))
    if out_json:
        Path(out_json).write_text(json.dumps(res, indent=1, allow_nan=False), encoding="utf-8")


def scan(dirs, top):
    rows = []
    for d in dirs:
        for p in sorted(Path(d).rglob("*")):
            if p.suffix.lower() not in EXT:
                continue
            try:
                s = stats(load(p))
            except OSError as exc:
                print(f"Skipping {p}: {exc}", file=sys.stderr)
                continue
            if s.get("sky_px", 0) < 12 or "sky_sat" not in s:
                continue
            # overcast: grey sky (low chroma), no deep blue
            if s["sky_sat"] < 9:
                rows.append((s["sky_sigma"], p, s))
    rows.sort(key=lambda t: -t[0])
    print(f"overcast candidates: {len(rows)}")
    for sg, p, s in rows[:top]:
        print(f"{p} sky_px={s['sky_px']:.0f} top={s['sky_top']:.0f} hor={s['sky_hor']:.0f} sigma={sg:.1f} sat={s['sky_sat']:.1f} "
              f"p10={s['p10']:.0f} p50={s['p50']:.0f} p90={s['p90']:.0f} grass_sat={s.get('grass_sat', float('nan')):.0f} "
              f"sky_band_sigma={s['sky_band_sigma']:.1f}")
    if rows:
        for k in ("p10", "p50", "p90", "sky_top", "sky_hor", "sky_sigma", "sky_band_sigma", "sky_sat"):
            print(f"  median {k} = {np.median([r[2][k] for r in rows]):.1f}")
        gs = [r[2]["grass_sat"] for r in rows if "grass_sat" in r[2] and r[2]["grass_px"] > 3]
        gg = [r[2]["grass_sigma"] for r in rows if r[2].get("grass_sigma") == r[2].get("grass_sigma") and "grass_sigma" in r[2]]
        if gs:
            print(f"  median grass_sat = {np.median(gs):.1f} (n={len(gs)}), grass_sigma = {np.median(gg) if gg else float('nan'):.1f} (n={len(gg)})")


def nonempty_path(value):
    if not value:
        raise argparse.ArgumentTypeError("expected a non-empty path")
    return value


def main(argv):
    parser = argparse.ArgumentParser(
        description="Measure world lighting in rendered frames or scan photos for overcast candidates.",
        allow_abbrev=False,
    )
    parser.add_argument("mode", choices=("frames", "scan"))
    mode = parser.parse_args(argv[:1]).mode

    mode_parser = argparse.ArgumentParser(prog=f"{parser.prog} {mode}", allow_abbrev=False)
    mode_parser.add_argument("dirs", metavar="directory", nargs="+", type=nonempty_path)
    if mode == "frames":
        mode_parser.add_argument("--json", metavar="PATH", type=nonempty_path)
        mode_parser.add_argument("--require-same-cameras", action="store_true")
        mode_parser.add_argument("--require-sky", action="store_true")
        mode_parser.add_argument("--require-opaque", action="store_true")
        mode_parser.add_argument("--require-distinct-frames", action="store_true")
        args = mode_parser.parse_intermixed_args(argv[1:])
        frames(args.dirs, args.json, require_same_cameras=args.require_same_cameras,
               require_sky=args.require_sky, require_opaque=args.require_opaque,
               require_distinct_frames=args.require_distinct_frames)
    else:
        mode_parser.add_argument("--top", type=int, default=12)
        args = mode_parser.parse_intermixed_args(argv[1:])
        scan(args.dirs, args.top)


if __name__ == "__main__":
    main(sys.argv[1:])
