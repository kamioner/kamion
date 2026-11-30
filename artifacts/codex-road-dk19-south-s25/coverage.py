"""Inventory local source files and historic timings for the proposed corridor."""

import csv
import json
import statistics as stats
from pathlib import Path
from zipfile import ZipFile

import numpy as np
import rasterio
from pyproj import CRS, Transformer
from rasterio.warp import transform_bounds
from shapely import LineString, box, union_all

OUT = Path(__file__).resolve().parent
GUGIK = Path("Data/raw/gugik")
QUEUE = Path("C:/Users/matma/Documents/Claude/kamion/artifacts/regen-wave-18-s25/queue-full.csv")
KINDS = {"NMT": "*.asc", "NMPT": "*.npz", "ORTO": "*.tif"}
CODES = ("2061", "2002", "2003")


def footprints():
    results = {}
    with rasterio.Env(GDAL_PAM_ENABLED="NO"):
        for kind, glob in KINDS.items():
            records = []
            for path in sorted(GUGIK.rglob(glob)):
                if kind == "NMT" and "-nmt-" in path.parent.name:
                    with rasterio.open(path) as ds:
                        bounds = tuple(ds.bounds)
                elif kind == "NMPT" and "-nmpt-" in path.parent.name:
                    with np.load(path, allow_pickle=False) as sample:
                        bounds = tuple(map(float, sample["bbox"]))
                elif kind == "ORTO" and "-orto-" in path.parent.name:
                    with rasterio.open(path) as ds:
                        crs = CRS.from_wkt(ds.crs.to_wkt())
                        pl92 = CRS.from_epsg(2180)
                        if crs.equals(pl92, ignore_axis_order=True):
                            bounds = tuple(ds.bounds)
                        else:
                            bounds = transform_bounds(ds.crs, "EPSG:2180", *ds.bounds)
                else:
                    continue
                records.append({"path": path.relative_to(GUGIK).as_posix(), "bbox": list(bounds)})
            results[kind] = records
    return results


def bundles():
    records = {}
    for code in CODES:
        records[code] = {}
        for kind, dirname in (("BDOT10k", f"bdot10k-{code}"), ("LoD2", f"lod2-2017-{code}")):
            entries = []
            for path in (GUGIK / dirname).glob("*.zip"):
                with ZipFile(path) as archive:
                    files = [it.filename for it in archive.infolist() if not it.is_dir()]
                    entries.append({"path": path.relative_to(GUGIK).as_posix(), "bytes": path.stat().st_size,
                                    "members": len(files),
                                    "by_suffix": {s: sum(f.lower().endswith(s) for f in files)
                                                  for s in {Path(f).suffix.lower() for f in files}}})
            records[code][kind] = entries
    return records


def timing():
    with QUEUE.open(encoding="utf-8-sig", newline="") as stream:
        queue = list(csv.DictReader(stream))
    rural = [r for r in queue if r["tile"].startswith(("dk65-", "s8-", "dw671-", "dk8-"))]
    samples = [int(r["total_s"]) for r in rural]
    return {
        "rows": len(queue), "rural_n": len(rural),
        "rural_total_s": {"min": min(samples), "median": stats.median(samples), "max": max(samples),
                          "q1": stats.quantiles(samples, method="inclusive")[0],
                          "q3": stats.quantiles(samples, method="inclusive")[2]},
        "rural_build_median_s": stats.median(int(r["build_s"]) for r in rural),
        "city_examples": [r for r in queue if r["tile"] in {
            "bialystok-dojlidy", "bialystok-krywlany", "bialystok-porosly", "bialystok-mickiewicza",
            "monki-e", "knyszyn", "monki",
        }],
    }


def main():
    route = json.loads((OUT / "pomiary-osm.json").read_text(encoding="utf-8"))
    rasters = footprints()
    shapes = {kind: union_all([box(*r["bbox"]) for r in records]) for kind, records in rasters.items()}
    parts = {k: LineString(v) for k, v in route["route_xy"].items()}
    line_coverage = {kind: {key: round(line.intersection(geom).length, 2) for key, line in parts.items()}
                     for kind, geom in shapes.items()}
    raster_hits = {kind: [r for r in rows if any(box(*r["bbox"]).intersection(line).length > 0
                                                 for line in parts.values())]
                   for kind, rows in rasters.items()}
    rows = []
    for tile in route["tiles"]:
        geom = box(*tile["bbox"])
        cover = {f"{kind}_bbox_pct": round(100 * footprint.intersection(geom).area / geom.area, 2)
                 for kind, footprint in shapes.items()}
        rows.append({**tile, "bbox": " ".join(str(int(v)) for v in tile["bbox"]), **cover})
    with (OUT / "kafle-i-pokrycie.csv").open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)
    inverse = Transformer.from_crs(2180, 4326, always_xy=True)
    result = {"counts": {k: len(v) for k, v in rasters.items()}, "line_coverage_m": line_coverage,
              "raster_hits": raster_hits, "bundles": bundles(), "timing": timing(),
              "seams_wgs84": {k: inverse.transform(*v) for k, v in route["seams"].items() if isinstance(v, list)}}
    (OUT / "zrodla-i-czasy.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({k: result[k] for k in ("counts", "line_coverage_m", "timing", "seams_wgs84")}, indent=2))


if __name__ == "__main__":
    main()


