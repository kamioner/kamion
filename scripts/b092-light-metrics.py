"""Measure B-092 visual-QA PNGs in display sRGB (0–255)."""

import argparse
import csv
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image

LUMA = (0.2126, 0.7152, 0.0722)


def capture(directory):
    rows = (directory / "stats.txt").read_text(encoding="utf-8-sig").splitlines()
    audit, = (dict(item.split("=", 1) for item in row.split()[1:])
              for row in rows if row.startswith("[LIGHTING] "))
    if not math.isclose(float(audit["ev"]), 15, abs_tol=0.005):
        raise ValueError(f"{directory}: oczekiwano EV100 15, zapisano {audit['ev']}")
    with Image.open(directory / f"{audit['camera']}.png") as image:
        pixels = np.asarray(image.convert("RGB"), dtype=np.float64)
    return audit, pixels


def chroma(pixels):
    r, g, b = pixels.reshape(-1, 3).mean(axis=0)
    return {"r": r, "g": g, "b": b, "y_srgb": float(np.dot((r, g, b), LUMA)),
            "b_minus_r": b - r, "adr0043_margin": r - g - (r - b) / 2}


def sky(root):
    rows = []
    position = None
    for preset, sun in (("clear", 200), ("overcast", 200), ("lowsun", 60)):
        offsets = (0, 90, 180, "180-wb0") if preset == "lowsun" else (0, 90, 180)
        for offset in offsets:
            audit, rgb = capture(root / f"sky-{preset}-{offset}")
            pose = (audit["camera"], audit["pos"], audit["vfov"], rgb.shape)
            if position is None:
                position = pose
            if position != pose:
                raise ValueError(f"{preset}: kamera, pozycja lub rozdzielczość zmieniły się")
            dx, dy, dz = map(float, audit["dir"].split(","))
            yaw = (sun + int(str(offset).split("-")[0])) % 360
            measured_yaw = math.degrees(math.atan2(dx, dz))
            elevation = math.degrees(math.atan2(dy, math.hypot(dx, dz)))
            if abs(math.remainder(measured_yaw - yaw, 360)) > 0.01 or abs(elevation - 5) > 0.01:
                raise ValueError(f"{preset} {offset}: niepoprawny kierunek {audit['dir']}")
            h, w, _ = rgb.shape
            tan_half = math.tan(math.radians(float(audit["vfov"]) / 2))
            for angle in (1, 3, 5, 10, 20):
                row = int(h * (1 - math.tan(math.radians(angle - elevation)) / tan_half) / 2)
                col = w // 2
                if not (2 <= row < h - 2 and 2 <= col < w - 2):
                    raise ValueError(f"{preset} {offset}: próbka {angle}° poza kadrem")
                region = rgb[row - 2:row + 3, col - 2:col + 3]
                result = chroma(region)
                if result["y_srgb"] <= 1:
                    raise ValueError(f"{preset} {offset}: czarna próbka {angle}°, sprawdź render nieba")
                accepted = ""
                if preset == "lowsun" and yaw == 240 and angle <= 10:
                    accepted = result["b_minus_r"] >= 0 or result["adr0043_margin"] >= 0
                rows.append(dict(preset=preset, offset=offset, yaw=yaw, elevation=angle, ev=audit["ev"],
                                 x=col, y=row, adr0043_pass=accepted, **result))
    for row in rows:
        baseline = next(other for other in rows if other["preset"] == row["preset"]
                        and other["elevation"] == row["elevation"] and other["offset"] == 0)
        row["y_srgb_delta_to_sunward"] = row["y_srgb"] - baseline["y_srgb"]
    writer = csv.DictWriter(sys.stdout, fieldnames=list(rows[0]))
    writer.writeheader()
    writer.writerows(rows)


def pair(before, after, rois):
    audits, images = zip(capture(before), capture(after))
    if images[0].shape != images[1].shape or any(audits[0][key] != audits[1][key]
            for key in ("camera", "pos", "dir", "vfov", "mapScene")):
        raise ValueError("Para wymaga tej samej kamery, pozycji, orientacji, mapy i rozdzielczości")
    for path, audit in zip((before, after), audits):
        if path.name.startswith("ground-"):
            if audit["mapScene"] == "none":
                raise ValueError(f"{path}: w scenie nie ma aktywnej mapy gruntu")
            _, preset, variant = path.name.split("-")
            expected = (0 if variant == "off" else 1, int(preset == "lowsun"),
                        int(preset in ("clear", "overcast")), int(variant == "baked"))
            actual = tuple(float(audit[key]) for key in ("gi", "sunG", "sunB", "farSun"))
            if expected != actual:
                raise ValueError(f"{path}: gi/G/B/farSun = {actual}, oczekiwano {expected}")
    height, width, _ = images[0].shape
    results = {}
    for roi in rois:
        name, bounds = roi.split("=", 1)
        x, y, w, h = map(int, bounds.split(","))
        if name in results or not (0 <= x < x + w <= width and 0 <= y < y + h <= height):
            raise ValueError(f"Niepoprawny lub powtórzony obszar {roi}")
        a, b = (rgb[y:y + h, x:x + w] for rgb in images)
        delta = (b - a) @ LUMA
        results[name] = {"pixels": w * h, "before": chroma(a), "after": chroma(b),
                         "y_srgb_delta": float(delta.mean()), "y_srgb_mean_abs": float(np.abs(delta).mean()),
                         "fraction_abs_y_srgb_above_3": float((np.abs(delta) > 3).mean())}
    print(json.dumps({"before": audits[0], "after": audits[1], "rois": results}, indent=2))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    sky_command = commands.add_parser("sky", help="CSV z pełnej serii -Mode Sky")
    sky_command.add_argument("root", type=Path)
    pair_command = commands.add_parser("pair", help="JSON z porównania dwóch kadrów i tych samych pól")
    pair_command.add_argument("before", type=Path)
    pair_command.add_argument("after", type=Path)
    pair_command.add_argument("--roi", action="append", required=True, metavar="NAME=X,Y,W,H")
    args = parser.parse_args()
    if args.command == "sky":
        sky(args.root)
    else:
        pair(args.before, args.after, args.roi)


if __name__ == "__main__":
    main()
