"""Render the pinned GUGiK orthophoto and graph at the industrial site."""
import json
from pathlib import Path
import sys

import numpy as np
from PIL import Image, ImageDraw
import rasterio
from rasterio.windows import from_bounds
from shapely.geometry import LineString, box

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/worldgen"))
import osm_extract

RID = "bialystok-dojlidy-stoczni"
REGION = ROOT / "Data/Regions" / RID
OUT = Path(__file__).resolve().parent
LEFT, BOTTOM, RIGHT, TOP = (783174, 589610, 783431, 589787)
FRAME = box(LEFT, BOTTOM, RIGHT, TOP)
PX = 480
HEIGHT = round(PX * (TOP - BOTTOM) / (RIGHT - LEFT))


def xy(e, n):
    return ((e - LEFT) * PX / (RIGHT - LEFT), (TOP - n) * HEIGHT / (TOP - BOTTOM))


def lines(geometry):
    if geometry.is_empty:
        return
    if geometry.geom_type == "LineString":
        yield geometry
    elif hasattr(geometry, "geoms"):
        for member in geometry.geoms:
            yield from lines(member)


with rasterio.open(ROOT / "Data/raw/derived" / RID / "ortho_0p25m.tif") as raster:
    values = raster.read(window=from_bounds(*FRAME.bounds, raster.transform), out_shape=(3, HEIGHT, PX),
                         resampling=rasterio.enums.Resampling.bilinear)
base = Image.fromarray(np.moveaxis(values, 0, -1)).convert("RGB")
marked = base.copy()
draw = ImageDraw.Draw(marked)
graph = json.loads((REGION / "roads.graph.json").read_text(encoding="utf-8"))
landuse = osm_extract.load_layers()["landuse"]
plot = landuse[(landuse.osm_type == "way") & (landuse.osm_id == 197347294)].geometry.iloc[0]
for line in lines(plot.boundary.intersection(FRAME)):
    draw.line([xy(*point) for point in line.coords], fill="#e7c452", width=2)
for edge in graph["edges"]:
    road_class = edge["attrs"]["highway"]["v"]
    color = {"trunk": "#53d7e8", "tertiary": "#eee", "service": "#ee7d68"}.get(road_class, "#9fdd89")
    for line in lines(LineString(edge["geometry"]).intersection(FRAME)):
        draw.line([xy(*point) for point in line.coords], fill=color, width=2)
sheet = Image.new("RGB", (PX * 2, HEIGHT + 31), "#202224")
sheet.paste(base, (0, 25))
sheet.paste(marked, (PX, 25))
draw = ImageDraw.Draw(sheet)
draw.text((8, 6), "GUGiK RGB 2024 | 0.25 m | north up", fill="white")
draw.text((PX + 8, 6), "OSM: industry (yellow), DK19 (cyan), service (salmon)", fill="white")
sheet.save(OUT / "przemyslowy-ortho-graf.png")
