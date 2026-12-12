"""View actual pavement at the three principal seam portals, sector inside this tile."""
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
import rasterio
from shapely.geometry import LineString

OUT = Path(__file__).resolve().parent
RID = "bialystok-dojlidy-stoczni"
GRAPH = json.loads((Path("Data/Regions") / RID / "roads.graph.json").read_text(encoding="utf-8"))
ORTHO = Path("Data/raw/derived") / RID / "ortho_0p25m.tif"
PORTALS = [("W DK19", 210488456, (783115, 589778.492)),
           ("W Stoczni", 347897304, (783115, 589527.51)),
           ("S DK19", 1279979837, (783980.969, 589055))]
WIDTH, HEIGHT = 280, 415
MARGIN = 18
page = Image.new("RGB", (len(PORTALS) * (WIDTH + MARGIN) + MARGIN, HEIGHT + 64), "#202224")
draw = ImageDraw.Draw(page)

with rasterio.open(ORTHO) as src:
    for index, (name, way, xy) in enumerate(PORTALS):
        edge = next(e for e in GRAPH["edges"] if e["osm_way"] == way and xy in
                    (tuple(e["geometry"][0]), tuple(e["geometry"][-1])))
        geometry = edge["geometry"] if tuple(edge["geometry"][0]) == xy else edge["geometry"][::-1]
        line = LineString(geometry)
        tangent = np.asarray(line.interpolate(4).coords[0]) - np.asarray(xy)
        tangent /= np.linalg.norm(tangent)
        normal = np.array([tangent[1], -tangent[0]])
        offsets = np.linspace(-12, 12, WIDTH)
        along = np.linspace(min(40, line.length), 0, HEIGHT)
        base = np.asarray([line.interpolate(s).coords[0] for s in along])
        coords = base[:, None, :] + offsets[None, :, None] * normal
        cols, rows = ~src.transform * (coords[..., 0], coords[..., 1])
        cols, rows = np.floor(cols).astype(int), np.floor(rows).astype(int)
        minr, minc = max(0, rows.min()), max(0, cols.min())
        maxr, maxc = min(src.height, rows.max() + 1), min(src.width, cols.max() + 1)
        chip = src.read(window=((minr, maxr), (minc, maxc)))
        mask = (rows >= 0) & (rows < src.height) & (cols >= 0) & (cols < src.width)
        view = np.zeros((HEIGHT, WIDTH, 3), dtype=np.uint8)
        view[mask] = chip[:, rows[mask] - minr, cols[mask] - minc].T
        x = MARGIN + index * (WIDTH + MARGIN)
        page.paste(Image.fromarray(view), (x, 30))
        draw.text((x, 10), f"{name} | OSM {way}", fill="white")
        for meter in (-10, -5, 0, 5, 10):
            label_x = x + round((meter + 12) / 24 * WIDTH)
            draw.line((label_x, 30, label_x, 35), fill="yellow")
            draw.text((label_x - 8, 448), str(meter), fill="white")
draw.text((MARGIN, 465), "GUGiK 2024. Top: 40 m inside tile. Bottom: graph crossing. Width axis relative to graph.", fill="white")
page.save(OUT / "portale-ortho.png")

