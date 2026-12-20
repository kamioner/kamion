"""Profil prostopadly przez DK65 na ortofoto 0.25 m: gdzie jest asfalt wobec osi OSM."""
import json
import sys

import numpy as np

sys.path.insert(0, "tools/worldgen")
import rasterio  # noqa: E402

g = json.load(open("Data/Regions/dk65-grajewo-12/roads.graph.json"))
edge = next(e for e in g["edges"] if e.get("osm_way") == 58807380)
geom = edge["geometry"]  # [[E,N],...]

src = rasterio.open("Data/raw/derived/dk65-grajewo-12/ortho_0p25m.tif")
arr = src.read()  # 3 x H x W
transform = src.transform


def sample(e, n):
    col, row = ~transform * (e, n)
    c, r = int(round(col)), int(round(row))
    if 0 <= r < arr.shape[1] and 0 <= c < arr.shape[2]:
        return arr[:, r, c].astype(float).mean()
    return np.nan


# stacje co ~200 m wzdluz geometrii
pts = [np.array(p, float) for p in geom]
seg_len = [float(np.hypot(*(pts[i + 1] - pts[i]))) for i in range(len(pts) - 1)]
total = sum(seg_len)
print("edge len", round(total, 1), "m")
stations = np.arange(100, total - 100, 200.0)
for s in stations:
    # znajdz punkt na s
    acc = 0.0
    for i in range(len(seg_len)):
        if acc + seg_len[i] >= s:
            t = (s - acc) / seg_len[i] if seg_len[i] else 0.0
            p = pts[i] + t * (pts[i + 1] - pts[i])
            d = pts[i + 1] - pts[i]
            break
        acc += seg_len[i]
    else:
        continue
    L = float(np.hypot(*d))
    ux, uy = d / L
    nx, ny = -uy, ux  # normalna (lewa)
    offs = np.arange(-15, 15.01, 0.25)
    prof = [sample(p[0] + o * nx, p[1] + o * ny) for o in offs]
    prof = np.array(prof)
    # asfalt = ciemniejszy (srednia RGB nisza); znajdz pas < prog
    thresh = np.nanmean(prof) - 12
    dark = np.where(prof < thresh)[0]
    if len(dark):
        lo, hi = offs[dark[0]], offs[dark[-1]]
        print(f"s={s:7.1f} E={p[0]:.1f} N={p[1]:.1f} asphalt band [{lo:+.2f}..{hi:+.2f}] m szer {hi-lo:.2f} center {(lo+hi)/2:+.2f} m (0 = os OSM)")
    else:
        print(f"s={s:7.1f} no dark band found; prof min {np.nanmin(prof):.0f} mean {np.nanmean(prof):.0f}")
