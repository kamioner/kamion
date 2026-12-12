"""Render the planned QA windows as georeferenced orthophoto with graph axes."""
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
import rasterio
from rasterio.windows import from_bounds

evidence = Path(__file__).resolve().parent
repo = evidence.parents[1]
rid = evidence.name
tile = repo / "Data" / "Regions" / rid
graph = json.loads((tile / "roads.graph.json").read_text(encoding="utf-8"))
checks = json.loads((tile / "junction_checks.authored.json").read_text(encoding="utf-8"))
ortho = json.loads((tile / "ortho.json").read_text(encoding="utf-8"))
px = 430
margin = 22

with rasterio.open(repo / ortho["file"]) as dataset:
    assert tuple(dataset.bounds) == tuple(ortho["bounds"])
    assert dataset.crs.to_epsg() == 2180
    assert (dataset.height, dataset.width, dataset.count) == (8192, 8192, 3)
    for check in checks["junctions"]:
        out = evidence / "orto-graf"
        out.mkdir(exist_ok=True)
        x, y = check["center_2180"]
        size = check["size_m"]
        west, south, east, north = x-size/2, y-size/2, x+size/2, y+size/2
        raw = dataset.read(
            window=from_bounds(west, south, east, north, dataset.transform),
            out_shape=(3, px, px), boundless=True, resampling=rasterio.enums.Resampling.bilinear,
        )
        photo = Image.fromarray(np.moveaxis(raw, 0, -1)).convert("RGB")
        overlay = photo.copy()
        draw = ImageDraw.Draw(overlay)

        def project(coordinates):
            e, n = coordinates
            return (e - west) * px / size, (north - n) * px / size

        for edge in graph["edges"]:
            ref = edge["attrs"].get("ref", {}).get("v")
            way = edge["osm_way"]
            color = "#ffcc33" if ref == "676" else "#50d7ff" if way in (
                674080048, 81710297, 305071598) else "#c997fa"
            draw.line([project(p) for p in edge["geometry"]], fill=color, width=2)
        board = Image.new("RGB", (px * 2 + 8, px + margin), "#171717")
        board.paste(photo, (0, margin))
        board.paste(overlay, (px + 8, margin))
        labels = ImageDraw.Draw(board)
        labels.text((6, 4), f'{check["id"]}  |  GUGiK 2024  |  {size} m', fill="white")
        labels.text((px + 14, 4), "OSM 261108  |  zolty DW676, blekit drogi kontrolne", fill="white")
        board.save(out / f'{check["id"]}.png')
