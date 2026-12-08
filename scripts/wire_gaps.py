"""REVIEW r6 W-P0 acceptance: power-line continuity in the control renders.

Three renders of the same cameras (scripts/visual-qa.ps1 -Wires on|off|solid):
  expected path E = off - solid luminance > max(12, 0.2 * off)      (where a wire is in the frame)
  drawn wire    D = off - on luminance >= 3 levels (8-bit)          (what the player sees)
Luminance thresholds use the Rec.709 weights on the 8-bit RGB values.
Per 8-connected run of E, ordered along its major axis: a step (column or row) of the run where E exists is covered
when D has a pixel of that run there; a gap = > 2 consecutive uncovered steps. Runs with fewer than 12 pixels
are ignored. Touching traces (including crossings) share a run, so this measures projected continuity.
Reports gaps per 100 px of wire, coverage and contrast (levels darker than the frame without wires). A second count
(gaps_alpha) uses D = drawn darkening >= 10 % of the solid wire's darkening, i.e. the line is drawn with >= 10 % of
full opacity: it separates rendering breaks from a continuous wire that is merely < 3 levels over a dark background;
gaps_bright_bg counts gaps only where the background is sky / light (>= 100 levels).
The sample_status is measured or no_wire_sample. A zero wire_px means the continuity,
coverage and contrast metrics are null. A zero bright_bg_wire_px means gaps_bright_bg is null.
With explicit camera IDs, only those cameras are checked. Otherwise, cameras are discovered in all three directories.
Each camera needs all three readable PNGs with matching pixel dimensions and fully opaque decoded pixels.
Missing, unreadable, transparent or mismatched frames are reported to stderr and the affected camera is skipped.
The command exits with status 1 if any camera fails validation or no cameras are discovered.
--require-wire also returns status 1 if any checked camera has no measurable wire sample.
In that mode, identical decoded RGB in on and solid invalidates the camera before measurement.
Identical ordered triples of decoded RGB across camera IDs invalidate every camera in the group.
Valid triples are reported even when their sample is empty.
Usage: uv run --project tools/worldgen --with scipy python scripts/wire_gaps.py [--require-wire] <dir_on> <dir_off> <dir_solid> [cam ...]
"""
import argparse
import hashlib
import json
import sys
from contextlib import ExitStack
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops
from scipy import ndimage as ndi

LUMA_SCALE = 10_000
DRAWN_MIN = 3 * LUMA_SCALE


class FrameSizeMismatch(ValueError):
    """The three renders cannot be compared pixel by pixel."""


class FrameReadError(ValueError):
    """A camera frame could not be decoded as an opaque image."""


class DuplicateWireFrames(ValueError):
    """The on and solid frames have identical decoded RGB pixels."""


def luminance_units(image):
    # Store Rec.709 luma in 1/10000-level units so threshold comparisons are exact.
    rgb = np.asarray(image, dtype=np.int32)
    return 2126 * rgb[..., 0] + 7152 * rgb[..., 1] + 722 * rgb[..., 2]


def _read_frames(on, off, solid, *, require_wire):
    with ExitStack() as stack:
        frames = {}
        for role, path in {"on": on, "off": off, "solid": solid}.items():
            try:
                frame = stack.enter_context(Image.open(path))
                frame.load()
                alpha = None
                if "A" in frame.getbands():
                    alpha = frame.getchannel("A")
                elif "transparency" in frame.info:
                    # Check the pixels that use a palette entry or transparent color.
                    frame = frame.convert("RGBA")
                    alpha = frame.getchannel("A")
                rgb = frame.convert("RGB")
            except (OSError, EOFError, SyntaxError, ValueError, Image.DecompressionBombError) as error:
                raise FrameReadError(f"cannot read {role} PNG: {path}: {error}") from error
            if alpha is not None and alpha.getextrema()[0] < 255:
                raise FrameReadError(f"non-opaque {role} PNG: {path} (expected a fully opaque frame)")
            frames[role] = rgb
        if not (frames["on"].size == frames["off"].size == frames["solid"].size):
            sizes = ", ".join(f"{role}={frame.width}x{frame.height}" for role, frame in frames.items())
            raise FrameSizeMismatch(f"frame dimensions differ: {sizes}")
        if require_wire and ImageChops.difference(frames["on"], frames["solid"]).getbbox() is None:
            raise DuplicateWireFrames(f"identical decoded RGB in on PNG: {on} and solid PNG: {solid}")
        return frames


def measure(on, off, solid, *, require_wire=False):
    return _measure_frames(_read_frames(on, off, solid, require_wire=require_wire))


def _measure_frames(frames):
    lo, lf, ls = map(luminance_units, frames.values())
    solid_darkening = lf - ls
    darkening = lf - lo
    expected = (solid_darkening > 12 * LUMA_SCALE) & (5 * solid_darkening > lf)
    drawn = darkening >= DRAWN_MIN
    result = _gaps(expected, drawn, darkening)
    result["sample_status"] = "no_wire_sample"
    result["gaps_alpha"] = None
    result["bright_bg_wire_px"] = 0
    result["gaps_bright_bg"] = None
    if result["wire_px"] == 0:
        return result

    result["sample_status"] = "measured"
    result["gaps_alpha"] = _gaps(expected, 10 * darkening >= solid_darkening, darkening)["gaps_gt2px"]
    # against sky / light background only (off >= 100 levels): where a dark conductor must read as a line
    bright = _gaps(expected & (lf >= 100 * LUMA_SCALE), drawn, darkening)
    result["bright_bg_wire_px"] = bright["wire_px"]
    result["gaps_bright_bg"] = bright["gaps_gt2px"]
    return result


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
    if total_len == 0:
        return {"wire_px": 0, "gaps_gt2px": None, "gaps_per_100px": None,
                "coverage_pct": None, "contrast_p50": None, "contrast_p10": None}
    c = np.asarray(contrast)
    return {"wire_px": total_len, "gaps_gt2px": gaps, "gaps_per_100px": round(100.0 * gaps / total_len, 3),
            "coverage_pct": round(100.0 * float((c >= DRAWN_MIN).mean()), 1),
            "contrast_p50": round(float(np.median(c)) / LUMA_SCALE, 1),
            "contrast_p10": round(float(np.percentile(c, 10)) / LUMA_SCALE, 1)}


def main():
    parser = argparse.ArgumentParser(description="Measure wire continuity in on/off/solid renders.")
    parser.add_argument(
        "--require-wire", action="store_true",
        help="require a measurable wire sample, distinct on/solid RGB pixels, and independent camera triples",
    )
    parser.add_argument("dir_on", type=Path)
    parser.add_argument("dir_off", type=Path)
    parser.add_argument("dir_solid", type=Path)
    parser.add_argument("cameras", nargs="*", metavar="cam", help="camera IDs (default: discover in all three directories)")
    args = parser.parse_intermixed_args()

    directories = {"on": args.dir_on, "off": args.dir_off, "solid": args.dir_solid}
    cams = args.cameras or sorted({
        path.stem for directory in directories.values() for path in directory.glob("*.png") if path.is_file()
    })
    if not cams:
        print("No camera PNGs found in the on, off or solid directories.", file=sys.stderr)
        return 1

    status = 0
    results = []
    camera_groups = {}
    if args.require_wire:
        cams = dict.fromkeys(cams)
    for cam in cams:
        frames = {role: directory / f"{cam}.png" for role, directory in directories.items()}
        missing = {role: path for role, path in frames.items() if not path.is_file()}
        if missing:
            for role, path in missing.items():
                print(f"{cam}: missing {role} PNG: {path}", file=sys.stderr)
            status = 1
            continue
        try:
            images = _read_frames(*frames.values(), require_wire=args.require_wire)
        except (FrameReadError, FrameSizeMismatch, DuplicateWireFrames) as error:
            print(f"{cam}: {error}", file=sys.stderr)
            status = 1
            continue
        if args.require_wire:
            # Keep compact fingerprints in role order and compare decoded content, including dimensions.
            signature = tuple((image.size, hashlib.sha256(image.tobytes()).digest()) for image in images.values())
            camera_groups.setdefault(signature, {})[cam] = frames
        results.append((cam, _measure_frames(images)))

    duplicates = set()
    for group in camera_groups.values():
        if len(group) < 2:
            continue
        duplicates.update(group)
        details = "; ".join(
            f"{cam}: " + ", ".join(f"{role} PNG: {path}" for role, path in paths.items())
            for cam, paths in group.items()
        )
        print(f"duplicate decoded RGB on/off/solid triple across cameras: {details}", file=sys.stderr)
        status = 1

    for cam, result in results:
        if cam in duplicates:
            continue
        print(cam, json.dumps(result))
        if args.require_wire and result["wire_px"] == 0:
            print(f"{cam}: no measurable wire sample (wire_px=0)", file=sys.stderr)
            status = 1
    return status


if __name__ == "__main__":
    sys.exit(main())
