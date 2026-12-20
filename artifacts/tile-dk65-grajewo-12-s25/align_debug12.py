"""Debug: per-station pavement runs for DK65 edges of dk65-grajewo-12 (detector jak w qa_report)."""
import json
import math
import sys

import numpy as np
import rasterio
from shapely.geometry import LineString

sys.path.insert(0, "tools/worldgen")
from qa_report import PAV_SAT_MAX, PAV_VAL, GAP_PX  # noqa: E402

g = json.load(open("Data/Regions/dk65-grajewo-12/roads.graph.json"))
with rasterio.open("Data/raw/derived/dk65-grajewo-12/ortho_0p25m.tif") as src:
    img = src.read()
    inv = ~src.transform
    H, W = img.shape[1:]

for e in g["edges"]:
    if e["attrs"]["highway"]["v"] not in ("primary", "trunk") :
        continue
    line = LineString(e["geometry"])
    L = line.length
    print("== edge", e["id"], "way", e.get("osm_way"), "len", round(L, 1), "chord/len", round(math.dist(e["geometry"][0], e["geometry"][-1]) / L, 4))
    n = 0
    for s in np.arange(10.0, L - 10.0, 40.0):
        p = line.interpolate(s)
        a = line.interpolate(max(0, s - 2))
        b = line.interpolate(min(L, s + 2))
        tx, ty = (b.x - a.x), (b.y - a.y)
        tn = math.hypot(tx, ty)
        nx_, ny_ = -ty / tn, tx / tn
        ts = np.arange(-20.0, 20.0001, 0.25)
        xs, ys = p.x + ts * nx_, p.y + ts * ny_
        cols, rows = inv * (xs, ys)
        ci, ri = np.floor(cols).astype(int), np.floor(rows).astype(int)
        ok = (ci >= 0) & (ci < W) & (ri >= 0) & (ri < H)
        if not ok.all():
            continue
        rgb = img[:, ri, ci].astype(int)
        sat = rgb.max(0) - rgb.min(0)
        val = rgb.mean(0)
        pav = (sat <= PAV_SAT_MAX) & (val >= PAV_VAL[0]) & (val <= PAV_VAL[1])
        pav2 = pav.copy()
        idx = np.where(pav)[0]
        for i0, i1 in zip(idx, idx[1:]):
            if 1 < i1 - i0 <= GAP_PX:
                pav2[i0:i1] = True
        runs, i = [], 0
        while i < len(pav2):
            if pav2[i]:
                j = i
                while j + 1 < len(pav2) and pav2[j + 1]:
                    j += 1
                runs.append((round(ts[i], 2), round(ts[j], 2)))
                i = j + 1
            else:
                i += 1
        runs = [r for r in runs if r[1] - r[0] >= 5.0]
        if runs:
            n += 1
            print(f"  s={s:7.1f} runs={runs}")
    print("  stations with runs:", n)
