"""Build contact sheets from existing GUGiK orthophotos and one local reference set."""
import csv
from contextlib import ExitStack
from pathlib import Path

import numpy as np
import rasterio
from PIL import Image, ImageDraw, ImageOps
from rasterio.enums import Resampling
from rasterio.merge import merge
from rasterio.vrt import WarpedVRT

OUT = Path(__file__).resolve().parent
RAW = Path("Data/raw")
TARGETS = {
    2: {"w181135083": "Stadion", "w234836255": "Wiadukt", "w255966663": "Kleosin",
        "w493263246": "Horodnianka", "w516615609": "Niewodnica", "r17915485": "Tolcze",
        "w87573970": "Narew", "n3999685463": "Kapliczka", "n4972497469": "OSP Lupianka"},
    3: {"w176622800": "Monki", "w286988858": "Downary-Plac", "w355196032": "Fort I",
        "n9958981677": "Wieza Osowiec", "w58806560": "Biebrza", "w440562862": "Kanal Rudzki",
        "w301589039": "Goniadz DW670", "w631865670": "Ruda", "w245258079": "Grajewo centrum",
        "w245292970": "Wieza Grajewo"},
}
with (OUT / "osm-kandydaci.csv").open(encoding="utf-8-sig", newline="") as stream:
    positions = {(int(row["etap"]), row["osm"]): (float(row["E"]), float(row["N"]))
                 for row in csv.DictReader(stream)}

rasters = []
gugik = RAW / "gugik"
for pattern in ("gugik-orto-*-d67-etap2", "gugik-orto-*-d67-etap3",
                "gugik-orto-*-bialystok-krywlany", "gugik-orto-*-monki", "gugik-orto-*-d67-etap1"):
    for folder in gugik.glob(pattern):
        rasters.extend(path for path in folder.iterdir() if path.suffix.lower() in {".tif", ".tiff", ".jp2"})
rasters = sorted(set(rasters), key=lambda path: (path.parent.name, path.name), reverse=True)

with ExitStack() as stack, (OUT / "zrodla-ortofoto.csv").open("w", newline="", encoding="utf-8") as stream:
    datasets = []
    for path in rasters:
        source = stack.enter_context(rasterio.open(path))
        grid = source
        if source.crs.to_epsg() != 2180:
            grid = stack.enter_context(WarpedVRT(source, crs="EPSG:2180", nodata=0))
        datasets.append((path, grid))
    writer = csv.writer(stream)
    writer.writerow(["etap", "osm", "ortonazwa", "E", "N", "bok_kadru_m"])
    for stage, targets in TARGETS.items():
        sheet = Image.new("RGB", (960, ((len(targets) + 2) // 3) * 235), "#21252a")
        draw = ImageDraw.Draw(sheet)
        for i, (ident, name) in enumerate(targets.items()):
            x, y = positions[stage, ident]
            half = 145 if ident in {"w355196032", "w181135083", "w234836255"} else 95
            left, top = (i % 3) * 320, (i // 3) * 235
            bounds = (x - half, y - half, x + half, y + half)
            overlaps = [(path, ds) for path, ds in datasets if ds.crs.to_epsg() == 2180
                        and ds.bounds.left < x + half and ds.bounds.right > x - half
                        and ds.bounds.bottom < y + half and ds.bounds.top > y - half]
            source = ""
            if overlaps:
                rgb, _ = merge([ds for _, ds in overlaps], bounds=bounds, res=2 * half / 200,
                               indexes=[1, 2, 3], resampling=Resampling.bilinear, masked=True)
                if (~np.ma.getmaskarray(rgb)[0]).any():
                    sheet.paste(Image.fromarray(rgb.filled(0).transpose(1, 2, 0)), (left + 60, top + 5))
                    source = " | ".join(path.as_posix() for path, _ in overlaps)
                    draw.ellipse((left + 156, top + 101, left + 164, top + 109), outline="#ff762c", width=2)
            draw.text((left + 15, top + 212), f"{name} | {ident}" + ("" if source else " | brak kadru"), fill="white")
            writer.writerow([stage, ident, source, x, y, 2 * half])
        sheet.save(OUT / f"ortofoto-etap{stage}.png")

ref = RAW / "refs/codex-s21/06-region-ring/monki-landmark-round7"
images = sorted(ref.glob("*.jpg"))
if images:
    sheet = Image.new("RGB", (960, 370), "#21252a")
    draw = ImageDraw.Draw(sheet)
    for i, path in enumerate(images):
        with Image.open(path) as src:
            thumb = ImageOps.contain(src, (450, 330))
        sheet.paste(thumb, (i * 480 + (480 - thumb.width) // 2, 5))
        draw.text((i * 480 + 10, 348), path.name, fill="white")
    sheet.save(OUT / "referencje-monki.png")




# Existing GIS outputs are available for the two entry tiles.
import json
from pyproj import Transformer
from shapely.geometry import LineString, Point, shape

summary = {}
for ident, stage, region, ref, radius in [
    ("w181135083", 2, "bialystok-krywlany", "678", 140),
    ("w176622800", 3, "monki", "65", 15),
]:
    tile = Path("Data/Regions") / region
    point = Point(positions[stage, ident])
    graph = json.loads((tile / "roads.graph.json").read_text("utf-8"))
    road_distance = min(point.distance(LineString(edge["geometry"])) for edge in graph["edges"]
                        if ref in str(edge["attrs"].get("ref", {}).get("v", "")).split(";"))
    footprints = json.loads((tile / "buildings.geojson").read_text("utf-8"))["features"]
    hits = []
    for feature in footprints:
        geom = shape(feature["geometry"])
        if geom.distance(point) <= radius:
            props = feature["properties"]
            hits.append({k: props[k] for k in ("id", "function", "area_m2", "height_m", "height_source")})
    summary[ident] = {"region": region, "odleglosc_kotwicy_od_grafu_m": round(road_distance, 1),
                      "bufor_budynkow_m": radius, "budynki": hits}

project = Transformer.from_crs(4326, 2180, always_xy=True).transform
mapillary = []
for manifest in sorted((RAW / "mapillary").glob("*/manifest.jsonl")):
    for line in manifest.read_text(encoding="utf-8-sig").splitlines():
        if line.strip():
            frame = json.loads(line)
            if frame.get("lon") is not None and frame.get("lat") is not None:
                mapillary.append(Point(project(frame["lon"], frame["lat"])))
summary["mapillary"] = {"liczba_kadrow_manif": len(mapillary), "promien_m": 200,
                         "trafienia": {ident: sum(Point(positions[stage, ident]).distance(p) <= 200 for p in mapillary)
                                       for stage, targets in TARGETS.items() for ident in targets}}
(OUT / "kontrola-lokalna.json").write_text(json.dumps(summary, ensure_ascii=False, indent=2) + "\n", "utf-8")

