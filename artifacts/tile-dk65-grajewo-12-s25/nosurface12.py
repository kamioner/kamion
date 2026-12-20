"""Lokalizacja próbek no-surface na trasie dk65-grajewo-12."""
import glob
import json
import sys

import numpy as np
import shapely

sys.path.insert(0, "tools/worldgen")
from qa import route_obstacles as ro  # noqa: E402

tile = "dk65-grajewo-12"
files = sorted(f for f in glob.glob(f"Data/raw/derived/{tile}/world/chunk_*_*.glb") if not f.endswith(".low.glb"))
prims = [p for f in files for p in ro.read_glb(f)]
S, _obst = ro.classify(prims)
pts = np.array(json.load(open(f"Data/Regions/{tile}/route_start.json", encoding="utf-8"))["points_en"], float)
stree = shapely.STRtree(shapely.polygons(np.concatenate([S[:, :, :2], S[:, :1, :2]], axis=1))) if len(S) else None
z_prev = None
miss = []
s = 0.0
for i, p in enumerate(pts):
    if i:
        s += float(np.hypot(*(pts[i] - pts[i - 1])))
    z = ro._surface_z(S, stree, p, z_prev) if stree is not None else None
    if z is None:
        miss.append((i, round(s, 1), round(float(p[0]), 2), round(float(p[1]), 2)))
    else:
        z_prev = z
print("no_surface", len(miss))
for row in miss:
    print(" ", row)
print("route_len", round(s, 1), "samples", len(pts))
