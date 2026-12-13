"""Compare the OSM graph and parcel candidates with the accepted orthophoto."""
import json
from pathlib import Path
import sys

import numpy as np
from PIL import Image, ImageDraw
import rasterio
from rasterio.enums import Resampling
from rasterio.windows import from_bounds
from shapely.geometry import LineString, Point, box

ROOT = Path.cwd()
sys.path.insert(0, str(ROOT / "tools/worldgen"))
import osm_extract

TILE = "bialystok-pieczurki-grabowka"
folder = ROOT / "Data/Regions" / TILE
raw = ROOT / "Data/raw/derived" / TILE
out = ROOT / "artifacts" / TILE
graph = json.loads((folder / "roads.graph.json").read_text(encoding="utf-8"))
checks = json.loads((folder / "junction_checks.authored.json").read_text(encoding="utf-8"))
edges = [(edge, LineString(edge["geometry"])) for edge in graph["edges"]]
parcels = osm_extract.load_layers()["landuse"]
colours = {"tertiary": (255, 202, 65), "residential": (79, 212, 255), "service": (255, 135, 205),
           "unclassified": (112, 218, 172)}
obs = {}

def lines(geometry):
    if geometry.geom_type == "LineString":
        yield list(geometry.coords)
    elif hasattr(geometry, "geoms"):
        for part in geometry.geoms:
            yield from lines(part)

with rasterio.open(raw / "ortho_0p25m.tif") as raster:
    assert raster.crs.to_epsg() == 2180
    assert (raster.width, raster.height) == (8192, 8192)
    assert tuple(raster.bounds) == (783115, 593151, 785163, 595199)
    tile = box(*raster.bounds)
    for check in checks["junctions"]:
        ident = check["id"]
        e, n = check["center_2180"]
        half = check["size_m"] / 2
        crop = tile.intersection(box(e - half, n - half, e + half, n + half))
        left, bottom, right, top = crop.bounds
        size = (round(460 * (top - bottom) / (right - left)), 460)
        size = (min(size[0], 880), size[1])
        shape = (3, *size)
        rgb = raster.read((1, 2, 3), window=from_bounds(*crop.bounds, raster.transform),
                          out_shape=shape, resampling=Resampling.bilinear)
        image = Image.fromarray(np.moveaxis(rgb, 0, -1))
        overlay = image.copy()
        draw = ImageDraw.Draw(overlay)
        def pixel(x, y):
            return ((x - left) / (right - left) * size[1], (top - y) / (top - bottom) * size[0])
        for edge, line in edges:
            if not crop.intersects(line):
                continue
            cls = edge["attrs"]["highway"]["v"]
            for coords in lines(crop.intersection(line)):
                draw.line([pixel(*point) for point in coords], fill=colours.get(cls, (221, 221, 221)), width=2)
        draw.ellipse((pixel(e, n)[0] - 3, pixel(e, n)[1] - 3, pixel(e, n)[0] + 3, pixel(e, n)[1] + 3),
                     outline="white")
        if ident.startswith("plac_"):
            way = int(ident.removeprefix("plac_"))
            features = parcels[parcels.osm_id == way]
            outline = features.geometry.union_all().intersection(tile)
            if not outline.is_empty:
                for coords in lines(outline.boundary.intersection(crop)):
                    draw.line([pixel(*point) for point in coords], fill=(231, 255, 85), width=3)
            nearest = sorted(
                ((line.distance(outline if not outline.is_empty else Point(e, n)), edge["id"], edge["attrs"])
                 for edge, line in edges), key=lambda row: row[:2])[:10]
            def tags(attrs):
                return {k: v["v"] for k, v in attrs.items() if k in
                        {"name", "highway", "surface", "width", "oneway", "service", "access", "hgv", "maxheight",
                         "maxweight", "maxlength", "maxaxleload", "hgv:conditional", "goods"}}
            obs[ident] = {"area_m2": round(outline.area, 1) if not outline.is_empty else None,
                          "nearby_edges": [{"distance_m": round(d, 1), "id": way_id, "tags": tags(attrs)}
                                           for d, way_id, attrs in nearest]}
        sheet = Image.new("RGB", (920, size[0] + 28), "#20272b")
        sheet.paste(image, (0, 28))
        sheet.paste(overlay, (460, 28))
        label = ImageDraw.Draw(sheet)
        label.text((8, 8), "GUGiK 2024 | " + ident, fill="white")
        label.text((468, 8), "Graf OSM | tertiary / residential / service / obrys placu", fill="white")
        sheet.save(out / "przed" / (ident + ".png"))
(out / "place-candidates.json").write_text(json.dumps(obs, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
