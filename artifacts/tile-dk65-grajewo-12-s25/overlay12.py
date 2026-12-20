"""Overlay: ortofoto dk65-grajewo-12 + os OSM (czerwona) + BDOT10k SKJZ/SKDR (niebieska)."""
import glob
import json
import sys

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np
import pyogrio
import rasterio
from shapely.geometry import LineString

sys.path.insert(0, "tools/worldgen")

g = json.load(open("Data/Regions/dk65-grajewo-12/roads.graph.json"))

bdot_lines = {}
for gpkg in glob.glob("Data/raw/gugik/bdot10k-2004/gpkg/*OT_SKJZ_L.gpkg") + glob.glob("Data/raw/gugik/bdot10k-2004/gpkg/*OT_SKDR_L.gpkg"):
    df = pyogrio.read_dataframe(gpkg, columns=["LOKALNYID"])
    import geopandas as gpd
    gdf = pyogrio.read_dataframe(gpkg)
    for _, row in gdf.iterrows():
        lid = row.get("LOKALNYID")
        geom = row.geometry
        if lid and geom is not None and geom.geom_type in ("LineString", "MultiLineString"):
            bdot_lines[lid] = geom
print("bdot lines:", len(bdot_lines))

src = rasterio.open("Data/raw/derived/dk65-grajewo-12/ortho_0p25m.tif")
img = src.read()
inv = ~src.transform

fig, axes = plt.subplots(1, 2, figsize=(16, 8))
for ax, way in zip(axes, (58807380, 23356619)):
    e = next(e for e in g["edges"] if e.get("osm_way") == way)
    line = LineString(e["geometry"])
    c = line.centroid
    win = 60.0
    e0, n0 = c.x - win, c.y - win
    e1, n1 = c.x + win, c.y + win
    col0, row0 = inv * (e0, n1)
    col1, row1 = inv * (e1, n0)
    r0, r1 = int(min(row0, row1)), int(max(row0, row1))
    c0, c1 = int(min(col0, col1)), int(max(col0, col1))
    sub = img[:, r0:r1, c0:c1]
    rgb = np.moveaxis(sub, 0, -1)
    ax.imshow(rgb, extent=(e0, e1, n0, n1), origin="upper")
    xs = [p[0] for p in e["geometry"]]
    ys = [p[1] for p in e["geometry"]]
    ax.plot(xs, ys, "r-", lw=2.5, label="OSM way %d" % way)
    lid = e.get("bdot10k", {}).get("lokalny_id")
    if lid and lid in bdot_lines:
        geom = bdot_lines[lid]
        geoms = [geom] if geom.geom_type == "LineString" else list(geom.geoms)
        for gm in geoms:
            bx, by = gm.xy
            ax.plot(bx, by, "b-", lw=2, label="BDOT10k " + str(lid)[:8])
    else:
        # wszystkie BDOT w oknie
        from shapely.geometry import box
        win_box = box(e0, n0, e1, n1).buffer(5)
        for lid2, geom in bdot_lines.items():
            if geom.intersects(win_box):
                geoms = [geom] if geom.geom_type == "LineString" else list(geom.geoms)
                for gm in geoms:
                    bx, by = gm.xy
                    ax.plot(bx, by, "b-", lw=1.2, alpha=0.8)
        ax.plot([], [], "b-", lw=2, label="BDOT10k SKJZ/SKDR w oknie")
    ax.set_title(f"way {way}: czerwony=OSM, niebieski=BDOT10k, okno 120 m")
    ax.legend(loc="upper right", fontsize=8)
    ax.set_xlabel("E EPSG:2180")
    ax.set_ylabel("N EPSG:2180")
fig.suptitle("dk65-grajewo-12: OSM vs BDOT10k na ortofoto 0.25 m 2025 (GUGiK)")
fig.tight_layout()
fig.savefig("artifacts/tile-dk65-grajewo-12-s25/qa960/overlay_osm_bdot.png", dpi=110)
print("saved overlay")
