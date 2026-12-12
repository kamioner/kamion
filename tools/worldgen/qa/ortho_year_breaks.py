"""B-208. Axis and polygon JSON use XY metres in EPSG:2180 unless a CRS is declared."""
import argparse
import csv
import json
from collections import defaultdict
from pathlib import Path

import rasterio
from rasterio.enums import MaskFlags
from rasterio.features import shapes
from shapely.geometry import LineString, Point, shape
from shapely.ops import unary_union

INDEX = Path(__file__).resolve().parents[3] / "Data/Plans/d67-etap4/arkusze.csv"
GRID = rasterio.crs.CRS.from_epsg(2180)


def years(path):
    result = defaultdict(set)
    with path.open(encoding="utf-8-sig", newline="") as stream:
        for row in csv.DictReader(stream):
            if row["produkt"] == "ORTO":
                result[row["godło_1_5000"]].update(map(int, row["lata_lokalne"].split()))
    return result


def vector(path, types):
    obj = json.loads(path.read_text(encoding="utf-8-sig"))
    if "crs" in obj:
        name = obj["crs"]["properties"]["name"]
        if rasterio.crs.CRS.from_string(name) != GRID:
            raise ValueError(f"{path}: expected EPSG:2180")
    geom = shape(obj["geometry"] if obj["type"] == "Feature" else obj)
    if geom.geom_type not in types or geom.is_empty or not geom.is_valid:
        raise ValueError(f"{path}: expected valid {types}")
    return geom


def coverage(path):
    if path.suffix.lower() in (".json", ".geojson"):
        return vector(path, ("Polygon", "MultiPolygon"))
    with rasterio.open(path) as src:
        if not src.crs or src.crs.to_dict() != GRID.to_dict():
            raise ValueError(f"{path}: expected EPSG:2180")
        valid = src.dataset_mask() != 0
        # A standalone binary mask can lack nodata metadata.
        if src.count == 1 and MaskFlags.all_valid in src.mask_flag_enums[0]:
            valid &= src.read(1) != 0
        return unary_union([shape(g) for g, _ in shapes(
            valid.astype("uint8"), mask=valid, transform=src.transform
        )])


def load_masks(specs, index):
    masks = {}
    for spec in specs:
        tag, filename = spec.split("=", 1)
        sheet, _, selected = tag.partition("@")
        options = index.get(sheet, set())
        if not options or sheet in masks:
            raise ValueError(f"unknown or duplicate ORTO sheet: {sheet}")
        if selected:
            options = options.intersection({int(selected)})
        if len(options) != 1:
            raise ValueError(f"{sheet}: specify @YEAR from {sorted(index[sheet])}")
        masks[sheet] = (next(iter(options)), coverage(Path(filename)))
    return masks


def points(geom):
    if hasattr(geom, "geoms"):
        for part in geom.geoms:
            yield from points(part)
    elif not geom.is_empty:
        yield from geom.coords


def analyse(axis, masks):
    # Project locally so a return trip through the same point retains its chainage.
    spans = []
    offset = 0.0
    coords = list(axis.coords)
    for a, b in zip(coords, coords[1:]):
        line = LineString([a, b])
        if not line.length:
            continue
        cuts = {0.0, line.length}
        for _, poly in masks.values():
            if not poly.is_empty:
                cuts.update(line.project(Point(p)) for p in points(line.intersection(poly.boundary)))
        ordered = sorted(cuts)
        for start, end in zip(ordered, ordered[1:]):
            mid = line.interpolate((start + end) / 2)
            active = sorted(k for k, (_, poly) in masks.items() if poly.covers(mid))
            if spans and spans[-1]["sheets"] == active:
                spans[-1]["end_m"] = offset + end
                continue
            status = "gap" if not active else "ok" if len(active) == 1 else "overlap"
            spans.append(dict(start_m=offset + start, end_m=offset + end,
                              status=status, sheets=active,
                              year=masks[active[0]][0] if status == "ok" else None))
        offset += line.length
    changes = [
        dict(distance_m=b["start_m"], from_sheet=a["sheets"][0], to_sheet=b["sheets"][0],
             from_year=a["year"], to_year=b["year"])
        for a, b in zip(spans, spans[1:])
        if a["status"] == b["status"] == "ok" and a["year"] != b["year"]
    ]
    return dict(crs="EPSG:2180", changes=changes, spans=spans)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--axis", required=True, type=Path, help="LineString geometry or Feature")
    parser.add_argument("--mask", action="append", required=True, metavar="SHEET[@YEAR]=PATH",
                        help="Polygon/MultiPolygon JSON, binary GeoTIFF or ORTO dataset mask")
    parser.add_argument("--csv", type=Path, default=INDEX)
    args = parser.parse_args(argv)
    try:
        axis = vector(args.axis, ("LineString",))
        result = analyse(axis, load_masks(args.mask, years(args.csv)))
    except (ValueError, KeyError, TypeError, OSError, rasterio.errors.RasterioError) as exc:
        parser.error(str(exc))
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()

