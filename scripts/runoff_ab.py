"""Parapet run-off A/B on the control renders (visual-qa.ps1 -Runoff on|off, same cameras).

diff = luminance(off) - luminance(on) (> 0 where the streak layer darkens the wall). Per frame:
  px_ge3        pixels darkened by >= 3 levels (8-bit), i.e. visible streak area
  p99_dark      99th percentile of the darkening over those pixels (levels)
  vert_ratio    horizontal / vertical energy of the diff over all adjacent pairs within the frame
                (vertical energy floored at 1e-6; > 1 indicates vertical structures)
  top_share     share of thresholded darkening in the upper half of each contiguous vertical run,
                including the middle pixel of odd-length runs
  visible_horizontal_energy, visible_vertical_energy
                sums of absolute differences along X and Y in 8-bit levels after zeroing
                pixels outside px_ge3, over all adjacent pairs within the frame
  visible_vert_ratio
                horizontal / vertical energy in that masked field (> 1 indicates vertical
                structures). A zero vertical energy yields null. The horizontal energy
                distinguishes no directional variation (0) from exclusively vertical structures (> 0).
Usage: uv run --project tools/worldgen python scripts/runoff_ab.py <dir_on> <dir_off> [cam ...]
Without camera IDs, PNGs on either side determine which cameras to check.
If neither directory contains camera PNGs, the command reports both paths and exits with status 1.
Missing, unreadable or non-opaque PNGs and pairs with different dimensions are reported on stderr.
Both roles must pass PNG chunk validation before decoding.
Both roles must be opaque at the native PNG bit depth. RGB samples are measured on
a common 16-bit scale, with 8-bit values expanded exactly.
Among valid pairs, matching dimensions and RGB samples under distinct camera IDs
are reported on stderr within or across roles, and all affected pairs are rejected.
Valid pairs still produce metrics, and the command exits with status 1 if any pair
was rejected.
"""
import json
import sys
from hashlib import sha256
from pathlib import Path

import numpy as np
from PIL import Image

try:
    from png_opacity import has_transparent_pixels, is_16bit_png, read_native_rgb16
    from png_structure import validate_png_chunks
except ModuleNotFoundError:
    from scripts.png_opacity import has_transparent_pixels, is_16bit_png, read_native_rgb16
    from scripts.png_structure import validate_png_chunks


RGB8_TO_RGB16 = 257
LUMA_SCALE = 10_000 * RGB8_TO_RGB16  # Integer Rec.709 units per sRGB8 level.


def read_rgb(p, role):
    try:
        with p.open("rb") as stream:
            validate_png_chunks(stream)
            stream.seek(0)
            with Image.open(stream, formats=("PNG",)) as image:
                image.load()
                if not has_transparent_pixels(image, stream, p):
                    if is_16bit_png(stream):
                        return read_native_rgb16(p)
                    if image.mode == "P" and "transparency" in image.info:
                        # Pillow expects palette transparency to go through RGBA.
                        image = image.convert("RGBA")
                    rgb = np.asarray(image.convert("RGB"), dtype=np.uint16)
                    return rgb.transpose(2, 0, 1) * RGB8_TO_RGB16
    except (OSError, EOFError, SyntaxError, ValueError, Image.DecompressionBombError) as exc:
        raise ValueError(f"cannot read {role} PNG {p}: {exc}") from exc
    raise ValueError(f"non-opaque {role} PNG {p}: expected a fully opaque frame")


def luminance_units(rgb):
    r, g, b = rgb.astype(np.int32)
    return 2126 * r + 7152 * g + 722 * b


def measure(on, off):
    darkening_units = luminance_units(off) - luminance_units(on)
    m = darkening_units >= 3 * LUMA_SCALE
    d = darkening_units / LUMA_SCALE
    gx = np.abs(np.diff(d, axis=1)).sum()
    gy = np.abs(np.diff(d, axis=0)).sum()
    vr = float(gx / max(gy, 1e-6))
    visible = np.where(m, darkening_units, 0)
    visible_horizontal = int(np.abs(np.diff(visible, axis=1)).sum(dtype=np.int64))
    visible_vertical = int(np.abs(np.diff(visible, axis=0)).sum(dtype=np.int64))
    top, tot = 0.0, 0.0
    for x in np.nonzero(m.any(0))[0]:
        ys = np.nonzero(m[:, x])[0]
        weights = d[ys, x]
        breaks = np.flatnonzero(np.diff(ys) > 1) + 1
        for run in np.split(weights, breaks):
            top += float(run[: (len(run) + 1) // 2].sum())
        tot += float(weights.sum())
    return {
        "px_ge3": int(m.sum()),
        "p99_dark": round(float(np.percentile(d[m], 99)), 1) if m.any() else 0.0,
        "vert_ratio": round(vr, 2),
        "top_share": round(top / max(tot, 1e-6), 2),
        "visible_horizontal_energy": visible_horizontal / LUMA_SCALE,
        "visible_vertical_energy": visible_vertical / LUMA_SCALE,
        "visible_vert_ratio": round(visible_horizontal / visible_vertical, 2) if visible_vertical else None,
    }


def main():
    d_on, d_off = Path(sys.argv[1]), Path(sys.argv[2])
    cams = sys.argv[3:] or sorted({p.stem for directory in (d_on, d_off)
                                  for p in directory.glob("*.png") if p.is_file()})
    if not cams:
        print(f"no camera PNGs found in on directory '{d_on}' or off directory '{d_off}'",
              file=sys.stderr)
        return 1
    status = 0
    metrics_by_camera = {}
    frames_by_side = {"on": {}, "off": {}}
    for cam in dict.fromkeys(cams):
        a, b = d_on / f"{cam}.png", d_off / f"{cam}.png"
        missing = [side for side, path in (("on", a), ("off", b)) if not path.is_file()]
        if missing:
            suffix = "PNGs" if len(missing) == 2 else "PNG"
            print(f"{cam}: missing {' and '.join(missing)} {suffix}", file=sys.stderr)
            status = 1
            continue
        try:
            on, off = read_rgb(a, "on"), read_rgb(b, "off")
            if on.shape != off.shape:
                _, on_height, on_width = on.shape
                _, off_height, off_width = off.shape
                raise ValueError(
                    f"image dimensions differ (on {on_width}x{on_height}, off {off_width}x{off_height})"
                )
        except ValueError as exc:
            print(f"{cam}: {exc}", file=sys.stderr)
            status = 1
            continue
        metrics_by_camera[cam] = measure(on, off)
        for side, path, frame in (("on", a, on), ("off", b, off)):
            key = (frame.shape, sha256(frame.tobytes()).digest())
            frames_by_side[side].setdefault(key, []).append((cam, path))

    duplicates = set()
    for side, groups in frames_by_side.items():
        for members in groups.values():
            if len(members) > 1:
                duplicates.update(cam for cam, _ in members)
                details = ", ".join(f"{cam} ({path})" for cam, path in members)
                print(f"duplicate {side} RGB frames: {details}", file=sys.stderr)
                status = 1

    for key, on_members in frames_by_side["on"].items():
        off_members = frames_by_side["off"].get(key)
        if not off_members:
            continue
        cameras = {cam for cam, _ in on_members + off_members}
        if len(cameras) > 1:
            duplicates.update(cameras)
            details = ", ".join(
                f"{side} {cam} ({path})"
                for side, members in (("on", on_members), ("off", off_members))
                for cam, path in members
            )
            print(f"duplicate RGB frames across roles: {details}", file=sys.stderr)
            status = 1

    for cam in cams:
        if cam in metrics_by_camera and cam not in duplicates:
            print(cam, json.dumps(metrics_by_camera[cam]))
    return status


if __name__ == "__main__":
    sys.exit(main())
