"""Zestawia ortofotę z grafem i wybraną trasą kontrolną."""
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
import rasterio
from rasterio.enums import Resampling
from rasterio.windows import from_bounds
from shapely.geometry import LineString, box

RID = "bialystok-starosielce-zachod"
TILE = Path("Data/Regions") / RID
OUT = Path("artifacts") / RID


def read(path):
    return json.loads(path.read_text(encoding="utf-8"))


graph = read(TILE / "roads.graph.json")
checks = read(TILE / "junction_checks.authored.json")["junctions"]
audited = read(OUT / "osm-pinned-audit.json")
route = set(audited["control_graph_edges"])
size_px = 450
pair = Image.new("RGB", (size_px * 2 + 16, (size_px + 32) * 2 + 24), "#1b2028")
draw = ImageDraw.Draw(pair)
selection = {"candidate-215126997", "candidate-196784131", "candidate-339398420", "popieluszki-elewatorska"}

with rasterio.open(read(TILE / "ortho.json")["file"]) as ortho:
    for index, check in enumerate(c for c in checks if c["id"] in selection):
        x, y = check["center_2180"]
        span = check["size_m"]
        west, south, east, north = x - span / 2, y - span / 2, x + span / 2, y + span / 2
        data = ortho.read(window=from_bounds(west, south, east, north, ortho.transform),
                          out_shape=(3, size_px, size_px), boundless=True, resampling=Resampling.bilinear)
        image = Image.fromarray(np.moveaxis(data, 0, -1))
        marks = ImageDraw.Draw(image)
        extent = box(west, south, east, north)

        def pixel(p):
            return ((p[0] - west) * size_px / span, (north - p[1]) * size_px / span)

        visible = [e for e in graph["edges"] if LineString(e["geometry"]).intersects(extent)]
        for edge in sorted(visible, key=lambda e: e["id"] in route):
            highlight = edge["id"] in route
            marks.line([pixel(p) for p in edge["geometry"]], fill="#ffc650" if highlight else "#53ddec",
                       width=3 if highlight else 1)

        xx = (index % 2) * (size_px + 8) + 4
        yy = (index // 2) * (size_px + 32) + 4
        pair.paste(image, (xx, yy + 22))
        draw.text((xx + 3, yy + 4), f"{check['id']}  |  {span} m", fill="#ffffff")
draw.text((8, pair.height - 19), "GUGiK 2024 | OSM (ODbL): zolty = trasa kontrolna, blekit = pozostale osie grafu", fill="#ffffff")
pair.thumbnail((960, 960), Image.Resampling.LANCZOS)
pair.save(OUT / "ortho-graf-kandydaci.png")
