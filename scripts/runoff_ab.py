"""Parapet run-off A/B on the control renders (visual-qa.ps1 -Runoff on|off, same cameras).

diff = luminance(off) - luminance(on) (> 0 where the streak layer darkens the wall). Per frame:
  px_ge3        pixels darkened by >= 3 levels (8-bit), i.e. visible streak area
  p99_dark      99th percentile of the darkening over those pixels (levels)
  vert_ratio    horizontal / vertical energy of the diff over all adjacent pairs within the frame
                (vertical energy floored at 1e-6; > 1 indicates vertical structures)
  top_share     share of thresholded darkening in the upper half of each contiguous vertical run,
                including the middle pixel of odd-length runs
Usage: uv run --project tools/worldgen python scripts/runoff_ab.py <dir_on> <dir_off> [cam ...]
Without camera IDs, PNGs on either side determine which cameras to check.
If neither directory contains camera PNGs, the command reports both paths and exits with status 1.
Missing, unreadable or non-opaque PNGs and pairs with different dimensions are reported on stderr.
Valid pairs still produce metrics, and the command exits with status 1 if any pair
was rejected.
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image


LUMA_SCALE = 10_000


def read_luminance_units(p, role):
    try:
        with Image.open(p) as image:
            alpha = None
            frame = image
            if "A" not in frame.getbands() and "transparency" in frame.info:
                # Resolve transparency only for pixels that use the palette or color key.
                frame = frame.convert("RGBA")
            if "A" in frame.getbands():
                alpha = frame.getchannel("A")
            rgb = frame.convert("RGB")
    except (OSError, SyntaxError, ValueError, Image.DecompressionBombError) as exc:
        raise ValueError(f"cannot read PNG {p}: {exc}") from exc
    if alpha is not None and alpha.getextrema()[0] < 255:
        raise ValueError(f"non-opaque {role} PNG {p}: expected a fully opaque frame")
    a = np.asarray(rgb, dtype=np.int32)
    return 2126 * a[..., 0] + 7152 * a[..., 1] + 722 * a[..., 2]


def measure(on, off):
    on_lum = read_luminance_units(on, "on")
    off_lum = read_luminance_units(off, "off")
    if on_lum.shape != off_lum.shape:
        on_h, on_w = on_lum.shape
        off_h, off_w = off_lum.shape
        raise ValueError(f"image dimensions differ (on {on_w}x{on_h}, off {off_w}x{off_h})")
    darkening_units = off_lum - on_lum
    m = darkening_units >= 3 * LUMA_SCALE
    d = darkening_units / LUMA_SCALE
    gx = np.abs(np.diff(d, axis=1))
    gy = np.abs(np.diff(d, axis=0))
    vr = float(gx.sum() / max(gy.sum(), 1e-6))
    top, tot = 0.0, 0.0
    for x in np.nonzero(m.any(0))[0]:
        ys = np.nonzero(m[:, x])[0]
        weights = d[ys, x]
        breaks = np.flatnonzero(np.diff(ys) > 1) + 1
        for run in np.split(weights, breaks):
            top += float(run[: (len(run) + 1) // 2].sum())
        tot += float(weights.sum())
    return {"px_ge3": int(m.sum()), "p99_dark": round(float(np.percentile(d[m], 99)), 1) if m.any() else 0.0,
            "vert_ratio": round(vr, 2), "top_share": round(top / max(tot, 1e-6), 2)}


def main():
    d_on, d_off = Path(sys.argv[1]), Path(sys.argv[2])
    cams = sys.argv[3:] or sorted({p.stem for directory in (d_on, d_off)
                                  for p in directory.glob("*.png") if p.is_file()})
    if not cams:
        print(f"no camera PNGs found in on directory '{d_on}' or off directory '{d_off}'",
              file=sys.stderr)
        return 1
    status = 0
    for cam in cams:
        a, b = d_on / f"{cam}.png", d_off / f"{cam}.png"
        missing = [side for side, path in (("on", a), ("off", b)) if not path.is_file()]
        if missing:
            suffix = "PNGs" if len(missing) == 2 else "PNG"
            print(f"{cam}: missing {' and '.join(missing)} {suffix}", file=sys.stderr)
            status = 1
            continue
        try:
            metrics = measure(a, b)
        except ValueError as exc:
            print(f"{cam}: {exc}", file=sys.stderr)
            status = 1
            continue
        print(cam, json.dumps(metrics))
    return status


if __name__ == "__main__":
    sys.exit(main())
