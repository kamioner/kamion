"""REVIEW r6 W-P0 acceptance: power-line continuity in the control renders.

Three renders of the same cameras (scripts/visual-qa.ps1 -Wires on|off|solid):
  expected path E = off - solid luminance > max(12, 0.2 * off)      (where a wire is in the frame)
  drawn wire    D = off - on luminance >= 3 levels (8-bit)          (what the player sees)
Luminance thresholds use the Rec.709 weights on the 8-bit RGB values.
16-bit grayscale samples are rounded to the nearest 8-bit level for measurement.
Per 8-connected run of E, ordered along its major axis: a step (column or row) of the run where E exists is covered
when D has a pixel of that run there; a gap = > 2 consecutive uncovered steps. Runs with fewer than 12 pixels
are ignored. Touching traces (including crossings) share a run, so this measures projected continuity.
Reports gaps per 100 px of wire, coverage and contrast (levels darker than the frame without wires). A second count
(gaps_alpha) uses D = drawn darkening >= 10 % of the solid wire's darkening, i.e. the line is drawn with >= 10 % of
full opacity: it separates rendering breaks from a continuous wire that is merely < 3 levels over a dark background;
gaps_bright_bg projects only pixels over light background (>= 100 levels) on the same qualified run's axis.
A step with no bright pixels ends a bright-background gap. Only bright pixels can cover a bright step.
The sample_status is measured or no_wire_sample. A zero wire_px means the continuity,
coverage and contrast metrics are null. A zero bright_bg_wire_px means gaps_bright_bg is null.
With explicit camera IDs, only those cameras are checked. Otherwise, cameras are discovered in all three directories.
Each camera needs all three complete PNGs with valid chunk CRCs, matching pixel dimensions and fully opaque native pixels.
Missing, unreadable, transparent or mismatched frames are reported to stderr and the affected camera is skipped.
The command exits with status 1 if any camera fails validation or no cameras are discovered.
--require-wire also returns status 1 if any checked camera has no measurable wire sample.
In that mode, identity uses native RGB samples, with exact RGB8 expansions treated as RGB8.
Identical on and solid frames invalidate the camera before measurement. Identical on frames across
camera IDs invalidate every camera in the group, including copies of complete triples.
Valid triples are reported even when their sample is empty.
Usage: uv run --project tools/worldgen --with scipy python scripts/wire_gaps.py [--require-wire] <dir_on> <dir_off> <dir_solid> [cam ...]
"""
import argparse
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage as ndi

try:
    from png_opacity import has_transparent_pixels, is_16bit_png, native_rgb_signature
    from png_structure import validate_png_chunks
except ModuleNotFoundError:
    from scripts.png_opacity import has_transparent_pixels, is_16bit_png, native_rgb_signature
    from scripts.png_structure import validate_png_chunks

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
    frames = {}
    signatures = {}
    for role, path in {"on": on, "off": off, "solid": solid}.items():
        try:
            with path.open("rb") as stream:
                validate_png_chunks(stream)
                stream.seek(0)
                with Image.open(stream, formats=("PNG",)) as frame:
                    frame.load()
                    transparent = has_transparent_pixels(frame, stream, path)
                    if not transparent:
                        native_16bit = require_wire and is_16bit_png(stream)
                        if frame.mode == "I;16":
                            # Pillow clips grayscale samples when converting directly to RGB.
                            native = np.asarray(frame, dtype=np.uint32)
                            gray = ((native + 128) // 257).astype(np.uint8)
                            frame = Image.fromarray(gray)
                        elif frame.mode == "P" and "transparency" in frame.info:
                            # Pillow expects palette transparency to go through RGBA.
                            frame = frame.convert("RGBA")
                        rgb = frame.convert("RGB")
                        if require_wire:
                            signatures[role] = native_rgb_signature(rgb, path, native_16bit)
                        frames[role] = rgb
        except (OSError, EOFError, SyntaxError, ValueError, Image.DecompressionBombError) as error:
            raise FrameReadError(f"cannot read {role} PNG: {path}: {error}") from error
        if transparent:
            raise FrameReadError(f"non-opaque {role} PNG: {path} (expected a fully opaque frame)")
    if not (frames["on"].size == frames["off"].size == frames["solid"].size):
        sizes = ", ".join(f"{role}={frame.width}x{frame.height}" for role, frame in frames.items())
        raise FrameSizeMismatch(f"frame dimensions differ: {sizes}")
    if require_wire and signatures["on"] == signatures["solid"]:
        raise DuplicateWireFrames(f"identical decoded RGB in on PNG: {on} and solid PNG: {solid}")
    return frames, signatures


def measure(on, off, solid, *, require_wire=False):
    frames, _ = _read_frames(on, off, solid, require_wire=require_wire)
    return _measure_frames(frames)


def _measure_frames(frames):
    lo, lf, ls = map(luminance_units, frames.values())
    solid_darkening = lf - ls
    darkening = lf - lo
    expected = (solid_darkening > 12 * LUMA_SCALE) & (5 * solid_darkening > lf)
    return _wire_metrics(expected, darkening, solid_darkening, lf)


def _count_gaps(missing):
    edges = np.flatnonzero(np.diff(missing, prepend=False, append=False))
    return int(np.count_nonzero(edges[1::2] - edges[::2] > 2))


def _wire_metrics(expected, darkening, solid_darkening, background):
    # Keep the original mask topology: dilation lets a parallel wire cover a gap in its neighbour.
    labels, _ = ndi.label(expected, structure=np.ones((3, 3)))
    wire_px = bright_px = gaps = alpha_gaps = bright_gaps = 0
    contrast = []
    for label, bounds in enumerate(ndi.find_objects(labels), start=1):
        ys, xs = np.nonzero(labels[bounds] == label)
        if len(xs) < 12:
            continue
        axis = xs if np.ptp(xs) >= np.ptp(ys) else ys
        steps = axis - axis.min()
        span = int(steps.max()) + 1
        dark = darkening[bounds][ys, xs]
        drawn = dark >= DRAWN_MIN
        alpha_drawn = 10 * dark >= solid_darkening[bounds][ys, xs]
        bright = background[bounds][ys, xs] >= 100 * LUMA_SCALE

        present = np.zeros(span, bool)
        covered = np.zeros_like(present)
        alpha_covered = np.zeros_like(present)
        bright_present = np.zeros_like(present)
        bright_covered = np.zeros_like(present)
        present[steps] = True
        covered[steps[drawn]] = True
        alpha_covered[steps[alpha_drawn]] = True
        bright_present[steps[bright]] = True
        bright_covered[steps[bright & drawn]] = True

        wire_px += int(present.sum())
        bright_px += int(bright_present.sum())
        gaps += _count_gaps(present & ~covered)
        alpha_gaps += _count_gaps(present & ~alpha_covered)
        bright_gaps += _count_gaps(bright_present & ~bright_covered)
        contrast.append(dark)

    if wire_px == 0:
        return {"wire_px": 0, "gaps_gt2px": None, "gaps_per_100px": None,
                "coverage_pct": None, "contrast_p50": None, "contrast_p10": None,
                "sample_status": "no_wire_sample", "gaps_alpha": None,
                "bright_bg_wire_px": 0, "gaps_bright_bg": None}
    samples = np.concatenate(contrast)
    return {"wire_px": wire_px, "gaps_gt2px": gaps, "gaps_per_100px": round(100.0 * gaps / wire_px, 3),
            "coverage_pct": round(100.0 * float((samples >= DRAWN_MIN).mean()), 1),
            "contrast_p50": round(float(np.median(samples)) / LUMA_SCALE, 1),
            "contrast_p10": round(float(np.percentile(samples, 10)) / LUMA_SCALE, 1),
            "sample_status": "measured", "gaps_alpha": alpha_gaps,
            "bright_bg_wire_px": bright_px, "gaps_bright_bg": bright_gaps if bright_px else None}


def main():
    parser = argparse.ArgumentParser(description="Measure wire continuity in on/off/solid renders.")
    parser.add_argument(
        "--require-wire", action="store_true",
        help="require a measurable wire sample, distinct on/solid RGB pixels, and unique on frames across cameras",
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
    on_groups = {}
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
            images, signatures = _read_frames(*frames.values(), require_wire=args.require_wire)
        except (FrameReadError, FrameSizeMismatch, DuplicateWireFrames) as error:
            print(f"{cam}: {error}", file=sys.stderr)
            status = 1
            continue
        if args.require_wire:
            triple = tuple(signatures[role] for role in directories)
            on_groups.setdefault(signatures["on"], {})[cam] = (triple, frames)
        results.append((cam, _measure_frames(images)))

    duplicates = set()
    for group in on_groups.values():
        if len(group) < 2:
            continue
        duplicates.update(group)
        # Preserve the detailed diagnostic when the entire group shares one triple.
        same_triple = len({signature for signature, _ in group.values()}) == 1
        roles = directories if same_triple else ("on",)
        details = "; ".join(
            f"{cam}: " + ", ".join(f"{role} PNG: {paths[role]}" for role in roles)
            for cam, (_, paths) in group.items()
        )
        subject = "on/off/solid triple" if same_triple else "on frame"
        print(f"duplicate decoded RGB {subject} across cameras: {details}", file=sys.stderr)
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
