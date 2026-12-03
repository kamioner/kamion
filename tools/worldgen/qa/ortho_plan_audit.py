"""Recount source-mask coverage of a D67 plan without generating world data."""
import argparse
import csv
import sys
from contextlib import ExitStack
from functools import cache
from pathlib import Path

import rasterio

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from build_region import _as_epsg2180, ortho_mask_coverage
from regions import get
from sources import REPO_ROOT, load_manifest, sha256_of
from wave_inputs import rows


@cache
def verify_source(local_path, sha256, size_bytes):
    path = REPO_ROOT / local_path
    if path.stat().st_size != size_bytes or sha256_of(path) != sha256:
        raise ValueError(f"Niezgodny plik ORTO: {local_path}")
    return path


def audit(plan):
    pins = {
        row["godlo"]: (row["local_path"], row["sha256"])
        for row in rows(plan / "cache.csv")
        if row["manifest"].startswith("gugik-orto-")
    }
    sheets = rows(plan / "arkusze.csv")
    for row in rows(plan / "pokrycie.csv"):
        tile = row["region"]
        bounds = get(tile).bbox
        manifest = load_manifest(f"wave-offline-orto-{tile}")
        planned = {
            sheet["godło_1_5000"] for sheet in sheets
            if sheet["region"] == tile and sheet["produkt"] == "ORTO" and sheet["status"] == "LOKALNIE"
        }
        files = manifest["files"]
        actual = {f["godlo"]: (f["local_path"], f["sha256"]) for f in files}
        if not planned or len(files) != len(planned) or actual != {sheet: pins[sheet] for sheet in planned}:
            raise ValueError(f"{tile}: regionalny manifest ORTO nie zgadza się z planem")
        paths = sorted(verify_source(f["local_path"], f["sha256"], f["size_bytes"]) for f in files)
        with ExitStack() as stack:
            sources = [stack.enter_context(rasterio.open(path)) for path in paths]
            vrts = []
            try:
                aligned = _as_epsg2180(sources, vrts)
                if any(source.crs.to_epsg() != 2180 for source in aligned):
                    raise ValueError(f"{tile}: niezgodny CRS arkusza ORTO")
                missing, total = ortho_mask_coverage(aligned, bounds)
            finally:
                for vrt in vrts:
                    vrt.close()
        yield [tile, *bounds, len(files), row["ORTO_proc_bbox"], missing, total]


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("plans", type=Path, nargs="+")
    args = parser.parse_args()
    writer = csv.writer(sys.stdout, lineterminator="\n")
    writer.writerow(["region", "xmin", "ymin", "xmax", "ymax", "sheets",
                     "bbox_percent", "missing_pixels", "total_pixels"])
    for plan in args.plans:
        for result in audit(plan):
            writer.writerow(result)
