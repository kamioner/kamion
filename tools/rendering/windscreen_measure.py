"""Compare before/after visual-qa PNGs from the ADR 0341 cab control cameras.

uv run --no-project --with numpy --with pillow python tools/rendering/windscreen_measure.py <before_dir> <after_dir> <out_dir>
For acceptance, append --tier High --lighting clear overcast --cameras cab-driver cab-dash.
With these options every selected weather must have both PNGs for every selected
camera, and all selected frames must be fully opaque and have the same
dimensions. For 16-bit PNGs other than plain grayscale, add --with rasterio
before python in the uv command. Native 16-bit color samples are rounded to the
nearest 8-bit value using (v + 128) // 257 for fingerprints, metrics and previews.
Grayscale is expanded to three identical channels. Identical normalized RGB
frames may appear on both sides only within the same weather and camera pair.
Without the options, the tool discovers available pairs,
including a single pair stored under matching <Tier>-<lighting> directories.
Each dir holds <Tier>-<lighting>/<camera>.png. A pair must have identical
dimensions, camera pose and framing. Supported frame aspects are exactly
13:6 (e.g. 2340x1080) and 16:9 (e.g. 1920x1080 or 960x540), with height
at least 10 px so the smallest region (10% of frame height) has samples.
Regions use frame fractions. The 7 px high-pass window is in input pixels
and repeats the ROI edge pixels, so compare high-pass within one resolution.
The contrast ratio is undefined when before has zero high-pass sigma.
  road  - the road seen through the lower windscreen (readability: high-pass contrast must survive),
  sky   - sky through the upper windscreen,
  pane  - the whole windscreen above the dash (added light statistics).
Output: measure.txt (luma in sRGB %, linear added light), diff_<id>.jpg
(|after - before| x8, aspect preserved), pair_<id>.jpg (native-pixel crops).
Invalid input exits with status 2 before writing output files.
All selected inputs must be decodable PNGs with valid chunk CRCs and a complete IEND.
"""
import argparse
from hashlib import sha256
from pathlib import Path
import struct
import sys
from zlib import crc32

import numpy as np
from PIL import Image

if not __package__:
    sys.path.insert(0, str(Path(__file__).resolve().parents[2]))

from scripts.png_opacity import has_transparent_pixels, is_16bit_png, read_native_rgb16

REFERENCE_WIDTH, REFERENCE_HEIGHT = 2340, 1080

REGIONS = {
    "cab-driver": {"road": (0.28, 0.43, 0.90, 0.72), "sky": (0.30, 0.05, 0.70, 0.40), "pane": (0.26, 0.0, 1.0, 0.74),
                   "crop": (1100, 560, 1600, 820)},
    "cab-dash": {"road": (0.20, 0.25, 0.75, 0.45), "sky": (0.25, 0.0, 0.60, 0.10), "pane": (0.10, 0.0, 1.0, 0.48),
                 "crop": (900, 250, 1400, 510)},
}


def comparison_rgb(image, path, native_16bit):
    if not native_16bit:
        return np.asarray(image.convert("RGB"))
    if image.mode == "I;16":
        native = np.asarray(image)[..., None]
    else:
        native = read_native_rgb16(path).transpose(1, 2, 0)
    # Promote before adding 128 to avoid overflowing the brightest samples.
    rgb = ((native.astype(np.uint32) + 128) // 257).astype(np.uint8)
    return np.broadcast_to(rgb, (*rgb.shape[:2], 3))


def load(p):
    with p.open("rb") as stream:
        native_16bit = is_16bit_png(stream)
        with Image.open(stream, formats=("PNG",)) as image:
            return comparison_rgb(image, p, native_16bit).astype(np.float32) / 255.0


def lin(a):
    return np.where(a <= 0.04045, a / 12.92, ((a + 0.055) / 1.055) ** 2.4)


def luma(a):
    return a @ np.array([0.2126, 0.7152, 0.0722], np.float32)


def box(a, r):
    k = 2 * r + 1
    # Center before accumulating so a flat ROI has an exact zero residual.
    baseline = float(a[0, 0])
    centered = a.astype(np.float64) - baseline
    c = np.cumsum(np.cumsum(np.pad(centered, ((r + 1, r), (r + 1, r)), mode="edge"), 0), 1)
    return baseline + (c[k:, k:] - c[:-k, k:] - c[k:, :-k] + c[:-k, :-k]) / (k * k)


def reg(img, f):
    h, w = img.shape[:2]
    x0, y0, x1, y1 = f
    return img[int(y0 * h):int(y1 * h), int(x0 * w):int(x1 * w)]


def validate_png_chunks(stream):
    """Check chunk framing and CRCs, including the terminal IEND."""
    if stream.read(8) != b"\x89PNG\r\n\x1a\n":
        raise ValueError("expected a PNG image (invalid signature)")

    previous = None
    has_idat = False
    while True:
        header = stream.read(8)
        if not header:
            raise ValueError("missing PNG IEND chunk")
        if len(header) != 8:
            raise ValueError("incomplete PNG chunk header (expected complete IEND)")
        length, kind = struct.unpack(">I4s", header)
        if not kind.isalpha() or not kind[2:3].isupper() or length >= 2**31:
            raise ValueError(f"invalid PNG chunk header ({kind!r}, length {length})")
        name = kind.decode("ascii")
        if previous is None and (kind != b"IHDR" or length != 13):
            raise ValueError("PNG must start with a 13-byte IHDR chunk")
        if previous is not None and kind == b"IHDR":
            raise ValueError("duplicate PNG IHDR chunk")
        if kind == b"IDAT" and has_idat and previous != b"IDAT":
            raise ValueError("PNG IDAT chunks must be consecutive")
        if kind == b"IEND" and (length != 0 or not has_idat):
            raise ValueError("PNG IEND must be empty and follow image data")

        checksum = crc32(kind)
        remaining = length
        while remaining:
            block = stream.read(min(remaining, 64 * 1024))
            if not block:
                raise ValueError(f"incomplete PNG {name} chunk payload")
            checksum = crc32(block, checksum)
            remaining -= len(block)
        stored = stream.read(4)
        if len(stored) != 4:
            raise ValueError(f"incomplete PNG {name} chunk CRC")
        if checksum != int.from_bytes(stored, "big"):
            raise ValueError(f"PNG {name} chunk CRC mismatch")
        if kind == b"IEND":
            if stream.read(1):
                raise ValueError("unexpected data after PNG IEND chunk")
            return
        has_idat |= kind == b"IDAT"
        previous = kind


def png_info(path, *, fingerprint_pixels, require_opaque):
    try:
        with path.open("rb") as stream:
            validate_png_chunks(stream)
            stream.seek(0)
            native_16bit = is_16bit_png(stream)
            with Image.open(stream, formats=("PNG",)) as image:
                image.load()
                if require_opaque and has_transparent_pixels(image, stream, path):
                    raise ValueError("PNG must be fully opaque")
                fingerprint = None
                if fingerprint_pixels or native_16bit:
                    rgb = comparison_rgb(image, path, native_16bit)
                    if fingerprint_pixels:
                        fingerprint = sha256(rgb.tobytes()).digest()
                return image.size, fingerprint
    except (OSError, SyntaxError, Image.DecompressionBombError) as error:
        raise ValueError(f"cannot read PNG ({error})") from error
    except ImportError as error:
        raise ValueError("native 16-bit PNG decoding requires rasterio") from error


def validated_pairs(before, after, *, expected_cases=None, cameras=REGIONS):
    discover = expected_cases is None
    cases = (
        {path.name for root in (before, after) for path in root.iterdir() if path.is_dir()}
        if discover else expected_cases
    )
    pairs = []
    missing = []
    for case in sorted(cases):
        for cam in cameras:
            pb, pa = (root / case / f"{cam}.png" for root in (before, after))
            if discover and not (pb.exists() or pa.exists()):
                continue
            for side, path in (("before", pb), ("after", pa)):
                if not path.is_file():
                    missing.append(f"{case}/{cam}: missing paired PNG ({side}): {path}")
            pairs.append((case, cam, pb, pa))
    if missing:
        raise ValueError("\n".join(missing))
    if not pairs:
        raise ValueError(f"no cab-driver or cab-dash PNG pairs in {before} and {after}")
    fingerprint_pixels = not discover and len(pairs) > 1
    reference = None
    seen = {}
    for case, cam, pb, pa in pairs:
        frames = []
        for side, path in (("before", pb), ("after", pa)):
            try:
                frames.append(png_info(path, fingerprint_pixels=fingerprint_pixels, require_opaque=not discover))
            except ValueError as error:
                raise ValueError(f"{case}/{cam}: {error} ({side}): {path}") from error
        (before_size, before_pixels), (after_size, after_pixels) = frames
        bw, bh = before_size
        aw, ah = after_size
        if (bw, bh) != (aw, ah):
            raise ValueError(f"{case}/{cam}: size mismatch (before {bw}x{bh}, after {aw}x{ah})")
        if bw * 6 != bh * 13 and bw * 9 != bh * 16:
            raise ValueError(f"{case}/{cam}: unsupported aspect ratio ({bw}x{bh}); expected 13:6 or 16:9")
        if bh < 10:
            raise ValueError(f"{case}/{cam}: image too small ({bw}x{bh}); expected height >= 10 px")
        if not discover:
            if reference is None:
                reference = (before_size, case, cam, pb)
            elif before_size != reference[0]:
                (rw, rh), ref_case, ref_cam, ref_path = reference
                raise ValueError(
                    f"size mismatch across acceptance frames: "
                    f"{ref_case}/{ref_cam} ({rw}x{rh}): {ref_path} and "
                    f"{case}/{cam} ({bw}x{bh}): {pb}"
                )
        if fingerprint_pixels:
            for side, path, pixels in (("before", pb, before_pixels), ("after", pa, after_pixels)):
                key = (before_size, pixels)
                previous_case, previous_cam, sources = seen.setdefault(key, (case, cam, {}))
                if (previous_case, previous_cam) != (case, cam):
                    previous_side = side if side in sources else next(iter(sources))
                    previous_path = sources[previous_side]
                    sides = side if previous_side == side else f"{previous_side} and {side}"
                    if previous_cam == cam:
                        raise ValueError(
                            f"duplicate RGB frame across lighting presets ({sides}, {cam}): "
                            f"{previous_path} and {path}"
                        )
                    raise ValueError(
                        f"duplicate RGB frame across cameras ({sides}): "
                        f"{previous_case}/{previous_cam}: {previous_path} and {case}/{cam}: {path}"
                    )
                sources[side] = path
    return pairs


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    parser.add_argument("out", type=Path)
    parser.add_argument("--tier", choices=("Low", "Medium", "High", "Ultra"),
                        help="quality tier for acceptance")
    parser.add_argument("--lighting", nargs="+", choices=("clear", "overcast", "lowsun", "dusk", "night"),
                        help="required lighting presets for acceptance")
    parser.add_argument("--cameras", nargs="+", choices=tuple(REGIONS),
                        help="required cameras for every selected lighting preset")
    args = parser.parse_args()
    acceptance = (args.tier, args.lighting, args.cameras)
    if any(acceptance) and not all(acceptance):
        parser.error("acceptance requires --tier, --lighting and --cameras together")
    expected_cases = {f"{args.tier}-{light}" for light in args.lighting} if args.lighting else None
    cameras = tuple(cam for cam in REGIONS if args.cameras is None or cam in args.cameras)
    try:
        pairs = validated_pairs(args.before, args.after, expected_cases=expected_cases, cameras=cameras)
    except (OSError, ValueError) as error:
        parser.error(str(error))

    args.out.mkdir(parents=True, exist_ok=True)
    lines = ["ADR 0341 windscreen layer - before vs after (luma sRGB %, added = linear after - before, x100)"]
    for case, cam, pb, pa in pairs:
        regions = REGIONS[cam]
        a, b = load(pa), load(pb)
        height, width = a.shape[:2]
        ya, yb = luma(a), luma(b)
        la, lb = luma(lin(a)), luma(lin(b))
        res = []
        for name in ("road", "sky"):
            ra, rb = reg(ya, regions[name]), reg(yb, regions[name])
            sigma_before = (rb - box(rb, 3)).std()
            sigma_after = (ra - box(ra, 3)).std()
            ratio = f"x{sigma_after / sigma_before:.2f}" if sigma_before else "ratio undefined, zero baseline"
            res.append(f"{name} mean {rb.mean() * 100:.1f}->{ra.mean() * 100:.1f} "
                       f"hp-sigma {sigma_before * 100:.2f}->{sigma_after * 100:.2f} ({ratio})")
        d = reg(la, regions["pane"]) - reg(lb, regions["pane"])
        res.append(f"pane added p50 {np.percentile(d, 50) * 100:.2f} p95 {np.percentile(d, 95) * 100:.2f} "
                   f"p99 {np.percentile(d, 99) * 100:.2f} max {d.max() * 100:.2f}")
        lines.append(f"{case:16s} {cam:10s} " + " | ".join(res))
        tag = f"{case}_{cam}"
        diff = np.clip(np.abs(a - b) * 8.0, 0, 1)
        preview = Image.fromarray((diff * 255).astype(np.uint8))
        preview.resize((960, round(960 * height / width))).save(args.out / f"diff_{tag}.jpg", quality=88)
        x0, y0, x1, y1 = regions["crop"]
        xs = slice(x0 * width // REFERENCE_WIDTH, x1 * width // REFERENCE_WIDTH)
        ys = slice(y0 * height // REFERENCE_HEIGHT, y1 * height // REFERENCE_HEIGHT)
        crop_before, crop_after = b[ys, xs], a[ys, xs]
        separator = np.ones((crop_before.shape[0], 6, 3), np.float32)
        pair = np.concatenate([crop_before, separator, crop_after], axis=1)
        Image.fromarray((pair * 255).astype(np.uint8)).save(args.out / f"pair_{tag}.jpg", quality=90)
    txt = "\n".join(lines)
    (args.out / "measure.txt").write_text(txt + "\n", encoding="utf-8")
    print(txt)


if __name__ == "__main__":
    main()
