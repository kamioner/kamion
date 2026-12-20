"""Build side-by-side contact sheets (scene archive | KTLR before | KTLS after) and frame stats."""
import csv
import sys
from pathlib import Path

import numpy as np
from PIL import Image

p = Path(sys.argv[1])
arch = Path("C:/Users/matma/Documents/Claude/kamion/artifacts/codex-ktl-jakosc3-s25/archive")

for mode in ("before", "after"):
    path = p / f"{mode}.csv"
    rows = list(csv.DictReader(path.open(encoding="utf-8")))
    assert len(rows) == 1080, f"{mode}: {len(rows)} rows"
    for cam in ("all", "polna", "fields", "above"):
        vals = [float(r["ms"]) for r in rows if cam == "all" or r["camera"] == cam]
        p50, p95, p99 = np.percentile(vals, [50, 95, 99])
        print(f"{mode:6s} {cam:6s} n={len(vals):4d} p50={p50:.3f} p95={p95:.3f} p99={p99:.3f} fps={1000/np.mean(vals):.1f}")

for weather in ("clear", "overcast"):
    sheet = Image.new("RGB", (960, 540))
    for j, cam in enumerate(("polna", "fields", "above")):
        sources = [
            arch / f"before-{weather}-{cam}.png",
            p / f"before-{weather}-{cam}.png",
            p / f"after-{weather}-{cam}.png",
        ]
        for i, src in enumerate(sources):
            with Image.open(src) as im:
                sheet.paste(im.resize((320, 180), Image.Resampling.LANCZOS), (320 * i, 180 * j))
    out = p / f"{weather}.png"
    sheet.save(out)
    print("saved", out)

# Save zoomed crop of goniadzka_above (before vs after) for sharp inspection
for weather in ("clear", "overcast"):
    crop_sheet = Image.new("RGB", (960, 360))
    box = (300, 260, 1180, 920)
    for i, mode in enumerate(("before", "after")):
        with Image.open(p / f"{mode}-{weather}-above.png") as im:
            crop_sheet.paste(im.crop(box).resize((480, 360), Image.Resampling.LANCZOS), (480 * i, 0))
    out = p / f"zoom-{weather}-above.png"
    crop_sheet.save(out)
    print("saved", out)

# Pixel diff summary
for weather in ("clear", "overcast"):
    for cam in ("polna", "fields", "above"):
        a = np.asarray(Image.open(p / f"before-{weather}-{cam}.png"), dtype=np.int16)
        b = np.asarray(Image.open(p / f"after-{weather}-{cam}.png"), dtype=np.int16)
        d = np.abs(b - a).max(axis=2)
        print(f"diff {weather:8s} {cam:6s} changed_gt8={(d > 8).sum():7d} max={d.max():3d}")
