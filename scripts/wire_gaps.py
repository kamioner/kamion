"""REVIEW r6 W-P0 acceptance: power-line continuity in the control renders.

Three renders of the same cameras (scripts/visual-qa.ps1 -Wires on|off|solid):
  expected path E = off - solid luminance > max(12, 0.2 * off)      (where a wire is in the frame)
  drawn wire    D = off - on luminance >= DRAWN_MIN levels (8-bit)  (what the player sees)
Per 8-connected run of E, ordered along its major axis: a step (column or row) of the run where E exists is covered
when D has a pixel of that run there; a gap = > 2 consecutive uncovered steps. Runs with fewer than 12 pixels
are ignored. Touching traces (including crossings) share a run, so this measures projected continuity.
Reports gaps per 100 px of wire, coverage and contrast (levels darker than the frame without wires). A second count
(gaps_alpha) uses D = drawn darkening >= 10 % of the solid wire's darkening, i.e. the line is drawn with >= 10 % of
full opacity: it separates rendering breaks from a continuous wire that is merely < 3 levels over a dark background;
gaps_bright_bg counts gaps only where the background is sky / light (>= 100 levels).
With explicit camera IDs, only those cameras are checked. Otherwise, cameras are discovered in all three directories.
Each camera needs all three PNGs with matching pixel dimensions. Incomplete or mismatched cameras are reported to
stderr and skipped. The command exits with status 1 if any camera fails validation or no cameras are discovered.
Usage: uv run --project tools/worldgen --with scipy python scripts/wire_gaps.py <dir_on> <dir_off> <dir_solid> [cam ...]
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage as ndi

DRAWN_MIN = 3


class FrameSizeMismatch(ValueError):
    """The three renders cannot be compared pixel by pixel."""


def lum(image):
    a = np.asarray(image.convert("RGB"), dtype=np.float32)
    return 0.2126 * a[..., 0] + 0.7152 * a[..., 1] + 0.0722 * a[..., 2]


def measure(on, off, solid):
    with Image.open(on) as on_frame, Image.open(off) as off_frame, Image.open(solid) as solid_frame:
        frames = {"on": on_frame, "off": off_frame, "solid": solid_frame}
        if not (on_frame.size == off_frame.size == solid_frame.size):
            sizes = ", ".join(f"{role}={frame.width}x{frame.height}" for role, frame in frames.items())
            raise FrameSizeMismatch(f"frame dimensions differ: {sizes}")
        lo, lf, ls = map(lum, frames.values())
    E = (lf - ls) > np.maximum(12.0, 0.2 * lf)
    r = _gaps(E, (lf - lo) >= DRAWN_MIN, lf - lo)
    r["gaps_alpha"] = _gaps(E, (lf - lo) >= 0.1 * (lf - ls), lf - lo)["gaps_gt2px"]
    # against sky / light background only (off >= 100 levels): where a dark conductor must read as a line
    r["gaps_bright_bg"] = _gaps(E & (lf >= 100), (lf - lo) >= DRAWN_MIN, lf - lo)["gaps_gt2px"]
    return r


def _gaps(E, D, dark):
    # Keep the original mask topology: dilation lets a parallel wire cover a gap in its neighbour.
    labels, _ = ndi.label(E, structure=np.ones((3, 3)))
    total_len, gaps, contrast = 0, 0, []
    for label, bounds in enumerate(ndi.find_objects(labels), start=1):
        ys, xs = np.nonzero(labels[bounds] == label)
        if len(xs) < 12:
            continue
        horiz = (xs.max() - xs.min()) >= (ys.max() - ys.min())
        a = xs if horiz else ys
        m = int(a.max() - a.min() + 1)
        cov = np.zeros(m, bool)
        present = np.zeros(m, bool)
        present[a - a.min()] = True
        cov[a[D[bounds][ys, xs]] - a.min()] = True
        run = 0
        for c, p in zip(cov, present):
            if p and not c:
                run += 1
                continue
            if run > 2:
                gaps += 1
            run = 0
        if run > 2:
            gaps += 1
        total_len += int(present.sum())
        contrast += list(dark[bounds][ys, xs])
    c = np.asarray(contrast) if contrast else np.zeros(1)
    return {"wire_px": total_len, "gaps_gt2px": gaps, "gaps_per_100px": round(100.0 * gaps / max(total_len, 1), 3),
            "coverage_pct": round(100.0 * float((c >= DRAWN_MIN).mean()), 1),
            "contrast_p50": round(float(np.median(c)), 1), "contrast_p10": round(float(np.percentile(c, 10)), 1)}


def main():
    d_on, d_off, d_solid = (Path(x) for x in sys.argv[1:4])
    directories = {"on": d_on, "off": d_off, "solid": d_solid}
    cams = sys.argv[4:] or sorted({
        path.stem for directory in directories.values() for path in directory.glob("*.png") if path.is_file()
    })
    if not cams:
        print("No camera PNGs found in the on, off or solid directories.", file=sys.stderr)
        return 1

    status = 0
    for cam in cams:
        frames = {role: directory / f"{cam}.png" for role, directory in directories.items()}
        missing = {role: path for role, path in frames.items() if not path.is_file()}
        if missing:
            for role, path in missing.items():
                print(f"{cam}: missing {role} PNG: {path}", file=sys.stderr)
            status = 1
            continue
        try:
            result = measure(*frames.values())
        except FrameSizeMismatch as error:
            print(f"{cam}: {error}", file=sys.stderr)
            status = 1
            continue
        print(cam, json.dumps(result))
    return status


if __name__ == "__main__":
    sys.exit(main())
