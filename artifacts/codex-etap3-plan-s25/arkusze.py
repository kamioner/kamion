"""Offline inventory of stage 3 sheets and county packages, without raster pixel reads."""
from collections import defaultdict
import csv
import json
from pathlib import Path
import re
import sys
from urllib.parse import unquote

from pyproj import Transformer
import rasterio
from shapely import transform, union_all
from shapely.geometry import Polygon, box

sys.path.insert(0, "tools/worldgen")
from powiaty import package_files, powiaty_for_bbox, ring_bbox
from regions import REGIONS

ROOT = Path("Data/raw/gugik")
INDEX = Path("Data/SourceManifests")
TO_GRID = Transformer.from_crs(4326, 2180, always_xy=True).transform
HEAD = re.compile(r"N-34-\d{1,3}-[A-D]-[a-d]-[1-4]-[1-4]")
SET = Path("Data/build_regions.d67-etap3.json")
MARGIN = 32  # WORKING_VALUE: request an extra strip on all sides of the tile.
PAD = 2  # WORKING_VALUE: conservative tolerance for rounded/local index boundaries.


def designation(ix, iy):
    """N-34 spans 18–24 E, 52–56 N. ix/iy index 1:5000 sheets from NW."""
    major = 1 + 12*(iy//16) + ix//16
    subdivisions = (2*((iy >> bit) & 1) + ((ix >> bit) & 1) for bit in (3, 2, 1, 0))
    upper, lower, third, fourth = subdivisions
    return f"N-34-{major}-{'ABCD'[upper]}-{'abcd'[lower]}-{third+1}-{fourth+1}"


def nominal_sheets():
    for ix in range(138, 192):  # 22.3125 E to 24 E
        for iy in range(105, 160):  # includes Grajewo and the reference sheets to the south
            west, north = 18 + ix/32, 56 - iy/48
            lonlat = box(west, north - 1/48, west + 1/32, north).segmentize(1/240)
            yield designation(ix, iy), transform(lonlat, TO_GRID, interleaved=False)


def indexed_sheets():
    records = defaultdict(dict)
    for file in INDEX.glob("*.gugik-availability.json"):
        for product, candidates in json.loads(file.read_text(encoding="utf8"))["products"].items():
            if product not in ("NMT", "ORTO"):
                continue
            for row in candidates:
                name = row.get("godlo", "")
                if HEAD.fullmatch(name) and row.get("ring"):
                    poly = Polygon(row["ring"])
                    if poly.is_valid:
                        records[name][product] = poly
    return records


def local_rasters():
    products = {}
    for product, prefix, ext in [("NMT", "gugik-nmt-", "*.asc"), ("ORTO", "gugik-orto-", "*.tif")]:
        extents = []
        files = defaultdict(list)
        for directory in ROOT.glob(prefix+"*"):
            for path in sorted(directory.glob(ext)):
                match = HEAD.search(unquote(path.name))
                if not match:
                    continue
                with rasterio.open(path) as raster:
                    if raster.crs is not None and raster.crs.to_epsg() != 2180:
                        continue
                    if product == "ORTO" and (raster.crs is None or raster.count < 3 or
                                               any(abs(cell-0.25) > 1e-5 for cell in raster.res)):
                        continue
                    if product == "NMT" and tuple(raster.res) != (1, 1):
                        continue
                    extent = box(*raster.bounds)
                if not box(710000, 550000, 820000, 660000).covers(extent):
                    continue
                files[match[0]].append(directory.name.split("-")[2])
                extents.append(extent)
        products[product] = (files, union_all(extents))
    return products


def write_csv(path, rows):
    with path.open("w", encoding="utf8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0]), lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


def main(out):
    indexed = indexed_sheets()
    sheets = dict(nominal_sheets())
    reference = {g: next(iter(data.values())) for g, data in indexed.items() if g in sheets}
    offsets = {g: shape.hausdorff_distance(sheets[g]) for g, shape in reference.items()}
    agreement = {g: d for g, d in offsets.items() if d <= PAD}
    print(f"Skorowidz: {len(agreement)}/{len(offsets)} godeł w tolerancji {PAD} m.")
    print("Poza tolerancją:", sorted((g, round(d, 1)) for g, d in offsets.items() if d > PAD))
    assert len(agreement) >= 20
    local = local_rasters()
    stage = json.loads(SET.read_text(encoding="utf8"))["regions"][1:]
    sheet_rows, summary, county_rows = [], [], []
    for rid in stage:
        reg = REGIONS[rid]
        core = box(*reg.bbox)
        aoi = box(*(v + (MARGIN if idx >= 2 else -MARGIN) for idx, v in enumerate(reg.bbox)))
        county_core = reg.powiaty
        try:
            county_ring = powiaty_for_bbox(ring_bbox(reg.origin))
            ring_source = "PRG"
        except ValueError:
            # Outside the clipped PRG, list known core packages; ring is an open gate.
            county_ring = county_core
            ring_source = "UNVERIFIED (lista minimalna, rozszerzyć PRG)"
        row = {"region": rid, "weryfikacja_far_field": ring_source, "powiaty_kafel": " ".join(county_core), "powiaty_far_field": " ".join(county_ring)}
        for code in county_ring:
            for package in ("bdot10k", "lod1-2024", "lod2-2017"):
                files = package_files(package, code)
                county_rows.append({"region": rid, "teryt": code, "zasięg": "kafel i far_field" if code in county_core else "far_field",
                                    "paczka": package,
                                    "status": "LOKALNIE" if files and all(f.is_file() for f in files) else "BRAK"})
        for product, (cached, extent) in local.items():
            row[product + "_proc_bbox"] = round(100*core.intersection(extent).area/core.area, 2)
            for name, nominal in sorted(sheets.items()):
                exact = indexed.get(name, {}).get(product)
                geometry = exact if exact is not None and name in agreement else nominal.buffer(PAD)
                if not geometry.intersects(aoi) or geometry.intersection(aoi).area <= 0:
                    continue
                years = sorted(set(cached.get(name, [])))
                sheet_rows.append({
                    "region": rid, "produkt": product, "godło_1_5000": name,
                    "strefa": "kafel" if core.intersection(geometry).area > 0 else "margines",
                    "geometria": "lokalny_skorowidz" if geometry is exact else "siatka_nominalna",
                    "lata_lokalne": " ".join(years),
                    "status": "LOKALNIE" if years else "DO_POZYSKANIA",
                })
        summary.append(row)
    write_csv(out / "arkusze.csv", sheet_rows)
    write_csv(out / "pokrycie.csv", summary)
    write_csv(out / "paczki-powiatowe.csv", county_rows)
    print({product: {status: len({r["godło_1_5000"] for r in sheet_rows if r["produkt"] == product and r["status"] == status})
          for status in ("LOKALNIE", "DO_POZYSKANIA")} for product in local})


if __name__ == "__main__":
    main(Path("Data/Plans/d67-etap3"))
