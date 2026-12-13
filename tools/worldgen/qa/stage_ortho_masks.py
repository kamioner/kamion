"""B-138: union of pinned ORTO dataset masks on the D67 quarter-metre grid."""
import argparse
import csv
import hashlib
import json
from pathlib import Path

import numpy as np
import rasterio
import yaml
from rasterio.enums import MaskFlags
from rasterio.features import shapes
from rasterio.transform import from_origin
from rasterio.windows import Window

STEP = 0.25


def rows(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def grid(value):
    index = round(value / STEP)
    # WORKING_VALUE: tolerate 1 mm of GeoTIFF coordinate roundoff.
    if abs(index * STEP - value) > 0.001:
        raise ValueError(f"off grid: {value}")
    return index


def overlay(coverage, origin, src):
    t = src.transform
    # Some GUGiK WKT variants have identical PROJ parameters but no inferred code.
    expected = rasterio.crs.CRS.from_epsg(2180)
    if not src.crs or src.crs.to_dict() != expected.to_dict() or t.b or t.d or t.a <= 0 or t.e >= 0:
        raise ValueError("expected north-up EPSG:2180")
    left, bottom, right, top = map(grid, src.bounds)
    if (right - left, top - bottom) != src.shape[::-1]:
        raise ValueError("expected 25 cm pixels")
    x, y = left - origin[0], origin[1] - top
    i, j = max(x, 0), max(y, 0)
    target = coverage[j:max(0, y + src.height), i:max(0, x + src.width)]
    if not target.size:
        return
    # 0 outside all sheets, 1 bbox only, 2 valid in at least one sheet.
    if all(MaskFlags.all_valid in flags for flags in src.mask_flag_enums):
        target[:] = 2
    else:
        mask = src.dataset_mask(window=Window(i - x, j - y, *target.shape[::-1]))
        np.maximum(target, (mask != 0).astype(np.uint8) + 1, out=target)


def audit_region(name, bounds, sheets):
    left, bottom, right, top = map(grid, bounds)
    data = np.zeros((top - bottom, right - left), dtype=np.uint8)
    missing = {}
    for key, path in sorted(sheets.items()):
        if path is None:
            missing[key] = "missing or rejected pin"
            continue
        try:
            with rasterio.open(path) as src:
                overlay(data, (left, top), src)
        except (OSError, ValueError, rasterio.errors.RasterioError) as error:
            missing[key] = str(error)

    bbox = int(np.count_nonzero(data))
    valid = int(np.count_nonzero(data == 2))
    gaps = []
    if not missing and valid < data.size:
        transform = from_origin(left * STEP, top * STEP, STEP, STEP)
        for geom, value in shapes(data, mask=data < 2, transform=transform):
            gaps.append(dict(id=f"{name}-{len(gaps)+1}", geometry_2180=geom,
                             kind="nodata" if value else "outside_bbox"))
    return dict(region=name, sheets=sorted(sheets), missing=missing, pixels=data.size,
                bbox_pixels=None if missing else bbox, valid_pixels=None if missing else valid,
                gaps=gaps)


def audit_stage(root, number):
    plan = root / "Data/Plans" / f"d67-etap{number}"
    assignments = {r["region"]: set() for r in rows(plan / "pokrycie.csv")}
    for row in rows(plan / "arkusze.csv"):
        if row["produkt"] == "ORTO":
            assignments[row["region"]].add(row["godło_1_5000"])
    pins, errors, implicit = {}, {}, []
    for row in rows(plan / "cache.csv"):
        if "-orto-" not in row["manifest"]:
            continue
        key = row["godlo"]
        path = root / row["local_path"]
        try:
            if key in pins or key in errors:
                pins.pop(key, None)
                raise ValueError("duplicate pin")
            with path.open("rb") as stream:
                if hashlib.file_digest(stream, "sha256").hexdigest() != row["sha256"]:
                    raise ValueError("SHA-256 mismatch")
            with rasterio.open(path) as src:
                if all(MaskFlags.all_valid in flags for flags in src.mask_flag_enums):
                    implicit.append(key)
            pins[key] = path
        except (OSError, ValueError, rasterio.errors.RasterioError) as error:
            errors[key] = str(error)

    regions = []
    for name, keys in assignments.items():
        spec = root / "Data/Regions" / name / "region.yaml"
        box = yaml.safe_load(spec.read_text(encoding="utf-8"))["bbox"]
        bounds = [box[k] for k in ("xmin", "ymin", "xmax", "ymax")]
        regions.append(audit_region(name, bounds, {k: pins.get(k) for k in keys}
                                    or {"no ORTO assignments": None}))
    total = sum(r["pixels"] for r in regions)
    incomplete = errors or any(r["missing"] for r in regions)
    result = dict(stage=number, pixels=total, rejected=errors, all_valid_flags=implicit,
                  status="UNVERIFIED" if incomplete else
                  "GAPS" if any(r["gaps"] for r in regions) else "COVERED",
                  regions=regions)
    for field in ("bbox_pixels", "valid_pixels"):
        result[field] = None if incomplete else sum(r[field] for r in regions)
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    reports = [audit_stage(Path.cwd(), n) for n in (2, 3)]
    args.output.write_text(json.dumps(reports, indent=2, ensure_ascii=False), encoding="utf-8")
    for report in reports:
        print(report["stage"], report["status"], report["bbox_pixels"],
              report["valid_pixels"], report["pixels"], len(report["all_valid_flags"]))
    return int(any(r["status"] != "COVERED" for r in reports))


if __name__ == "__main__":
    raise SystemExit(main())
