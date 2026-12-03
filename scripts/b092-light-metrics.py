"""Measure B-092 visual-QA PNGs in display sRGB (0–255)."""

import argparse
import csv
import hashlib
import io
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image

LUMA = (0.2126, 0.7152, 0.0722)
PRESETS = {"clear": (200, 0), "overcast": (200, 0), "lowsun": (60, 0.5)}
GROUND_TRANSITIONS = (("off", "ambient"), ("ambient", "baked"))
PAIR_PLAN = {
    (f"ground-{preset}-{start}", f"ground-{preset}-{end}"): (preset, start, end)
    for preset in PRESETS for start, end in GROUND_TRANSITIONS
}
PAIR_PLAN["ground-overcast-ambient", "ground-overcast-wet"] = ("overcast", "ambient", "wet")
PAIR_PLAN["ssao-overcast-0", "ssao-overcast-1"] = ("overcast", "ssao-0", "ssao-1")


def capture(directory, preset, wb, *, wet=0, ssao=0, ground=None):
    rows = (directory / "stats.txt").read_text(encoding="utf-8-sig").splitlines()
    records = [row for row in rows if row.startswith("[LIGHTING] ")]
    if len(records) != 1:
        raise ValueError(f"{directory}: wymagany jeden wpis [LIGHTING], zapisano {len(records)}")
    fields = [item.split("=", 1) for item in records[0].split()[1:]]
    audit = dict(fields)
    if len(audit) != len(fields):
        raise ValueError(f"{directory}: powtórzone pole we wpisie [LIGHTING]")
    active = audit.get("preset", "")
    if active.lower().removeprefix("lp_") != preset:
        raise ValueError(f"{directory}: preset={active or '<brak>'}, oczekiwano {preset}")

    expected = dict(ev=15, wb=wb, wet=wet, ssao=ssao)
    if ground is not None:
        if audit.get("mapScene", "none") == "none":
            raise ValueError(f"{directory}: w scenie nie ma aktywnej mapy gruntu")
        expected.update(gi=int(ground != "off"), sunG=int(preset == "lowsun"),
                        sunB=int(preset in ("clear", "overcast")), farSun=int(ground == "baked"))
    for key, value in expected.items():
        actual = audit.get(key, "nan")
        try:
            matches = math.isclose(float(actual), value, rel_tol=0, abs_tol=0.005 if key == "ev" else 0)
        except ValueError:
            matches = False
        if not matches:
            raise ValueError(f"{directory}: {key}={audit.get(key, '<brak>')}, oczekiwano {value}")
    png = (directory / f"{audit['camera']}.png").read_bytes()
    if hashlib.sha256(png).hexdigest() != audit.get("pngSha256"):
        raise ValueError(f"{directory}: pngSha256 nie odpowiada plikowi PNG")
    with Image.open(io.BytesIO(png)) as image:
        pixels = np.asarray(image.convert("RGB"), dtype=np.float64)
    return audit, pixels


def chroma(pixels):
    r, g, b = pixels.reshape(-1, 3).mean(axis=0)
    return {"r": r, "g": g, "b": b, "y_srgb": float(np.dot((r, g, b), LUMA)),
            "b_minus_r": b - r, "adr0043_margin": r - g - (r - b) / 2}


def sky(root):
    rows = []
    position = None
    for preset, (sun, default_wb) in PRESETS.items():
        offsets = (0, 90, 180, "180-wb0") if preset == "lowsun" else (0, 90, 180)
        for offset in offsets:
            wb = 0 if offset == "180-wb0" else default_wb
            audit, rgb = capture(root / f"sky-{preset}-{offset}", preset, wb)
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
                                 wb=audit["wb"], x=col, y=row, adr0043_pass=accepted, **result))
    for row in rows:
        baseline = next(other for other in rows if other["preset"] == row["preset"]
                        and other["elevation"] == row["elevation"] and other["offset"] == 0)
        row["y_srgb_delta_to_sunward"] = row["y_srgb"] - baseline["y_srgb"]
    writer = csv.DictWriter(sys.stdout, fieldnames=list(rows[0]))
    writer.writeheader()
    writer.writerows(rows)


def pair(before, after, rois):
    plan = PAIR_PLAN.get((before.name, after.name))
    if plan is None:
        raise ValueError(f"Para poza planem B-092: {before.name} → {after.name}")
    preset, start, end = plan
    ssao_trial = start == "ssao-0"
    audits, images = zip(*(capture(path, preset, PRESETS[preset][1], wet=int(variant == "wet"),
                                  ssao=int(variant == "ssao-1"), ground=None if ssao_trial else variant)
                          for path, variant in ((before, start), (after, end))))
    if images[0].shape != images[1].shape or any(audits[0][key] != audits[1][key]
            for key in ("camera", "pos", "dir", "vfov", "mapScene")):
        raise ValueError("Para wymaga tej samej kamery, pozycji, orientacji, mapy i rozdzielczości")
    if ssao_trial and any(audits[0][key] != audits[1][key] for key in ("gi", "sunG", "sunB", "farSun")):
        raise ValueError("Para SSAO wymaga tego samego stanu oświetlenia gruntu")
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
    pair_command = commands.add_parser("pair", help="JSON z porównania planowanej pary -Mode Ground lub Ssao")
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
