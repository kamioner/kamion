"""Audit local wave 24 inputs on copies of the planned DW670 bounds."""

import argparse
from contextlib import ExitStack
import csv
from functools import lru_cache
import json
from pathlib import Path
import re
import sys

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import Rectangle
import numpy as np
import rasterio
from rasterio.merge import merge
from rasterio.transform import from_origin
from rasterio.warp import reproject, Resampling
from shapely import box, Polygon, union_all
import yaml

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "tools/worldgen"))
from build_region import _as_epsg2180, ortho_mask_coverage
from gugik_index import parse_features
import powiaty
from sources import sha256_of
from terrain import mosaic_nodes
from wave_inputs import rows

PLAN = ROOT / "Data/Plans/d67-etap6"
MANIFESTS = ROOT / "Data/SourceManifests"
TILES = ("dw670-07", "dw670-08", "dw670-09")
MARGIN = 32
PACKAGES = ("bdot10k", "lod1-2024", "lod2-2017")


@lru_cache(maxsize=None)
def manifest(name):
    return json.loads((MANIFESTS / f"{name}.json").read_text(encoding="utf-8"))


@lru_cache(maxsize=None)
def verified_file(local_path, sha256, size_bytes=None):
    path = ROOT / local_path
    if (size_bytes is not None and path.stat().st_size != int(size_bytes)) or sha256_of(path) != sha256:
        raise ValueError(f"Niezgodny cache: {path}")
    return path


def verify(record):
    return verified_file(record["local_path"], record["sha256"], record.get("size_bytes"))


def plan_copies():
    patch = (PLAN / "szew-07-08.patch").read_text(encoding="utf-8")
    for tile in TILES:
        config = yaml.safe_load((ROOT / "Data/Regions" / tile / "region.yaml").read_text(encoding="utf-8"))
        keys = ("xmin", "ymin", "xmax", "ymax")
        base = tuple(int(config["bbox"][key]) for key in keys)
        origin = tuple(int(config["origin"][key]) for key in ("x", "y"))
        diff = patch.split(f"+++ b/Data/Regions/{tile}/region.yaml\n", 1)[1].split("\n--- a/", 1)[0]
        changed = []
        for key, old in zip(("xmin", "xmax", "x"), (base[0], base[2], origin[0])):
            before, after = (re.search(rf"^{sign}  {key}: ([\d.]+)$", diff, re.M)[1] for sign in ("-", r"\+"))
            if float(before) != old:
                raise ValueError(f"{tile}: {key} różni się od podstawy patcha")
            value = float(after)
            if not value.is_integer():
                raise ValueError(f"{tile}: {key} opuszcza siatkę całkowitą")
            changed.append(int(value))
        xmin, xmax, ox = changed
        yield tile, (("przed", base, origin), ("po", (xmin, base[1], xmax, base[3]), (ox, origin[1])))


def sheet_index(index_dir):
    paths = sorted(index_dir.glob("NMT-*.xml"))
    if not paths:
        raise ValueError(f"Brak zapisanych XML skorowidza NMT w {index_dir}")
    by_godlo = {}
    for path in paths:
        for sheet in parse_features("NMT", path.stem, path.read_bytes()):
            if sheet.ring:
                by_godlo[sheet.attrs["godlo"]] = Polygon(sheet.ring)
    return by_godlo


def inputs_for(product, codes, pins):
    for code in codes:
        pin = pins.get((product, code))
        if pin is None:
            yield code, None, "BRAK_PRZYPIĘCIA"
            continue
        record, = (r for r in manifest(pin["manifest"])["files"]
                   if all(r[key] == pin[key] for key in ("godlo", "local_path", "sha256")))
        yield code, verify(record), pin["manifest"]


def nmpt_masks(bounds, codes, models, blocks):
    xmin, ymin, xmax, ymax = bounds
    size = (ymax - ymin, xmax - xmin)
    transform = from_origin(xmin, ymax, 1, 1)
    valid = np.zeros(size, dtype=bool)
    used = []
    for code in codes:
        if code not in models:
            continue
        path = verify(models[code])
        heights = np.full(size, np.nan, dtype=np.float32)
        with rasterio.open(path) as src:
            reproject(rasterio.band(src, 1), heights, src_crs="EPSG:2180", dst_crs="EPSG:2180",
                      dst_transform=transform, dst_nodata=np.nan, resampling=Resampling.nearest)
        valid |= np.isfinite(heights) & (heights != 0)
        used.append(path.name)
    for record in blocks:
        x0, y0, x1, y1 = record["bbox"]
        left, right = max(xmin, x0), min(xmax, x1)
        bottom, top = max(ymin, y0), min(ymax, y1)
        if left >= right or bottom >= top:
            continue
        path = verify(record)
        with np.load(path) as data:
            heights = data["dsm"]
            if heights.shape != (y1 - y0, x1 - x0):
                raise ValueError(f"Niezgodna siatka WCS: {path}")
            window = heights[y1 - top:y1 - bottom, left - x0:right - x0]
            valid[ymax - top:ymax - bottom, left - xmin:right - xmin] |= np.isfinite(window) & (window != 0)
        used.append(path.name)
    return valid, used


def county_inventory(bounds):
    area = box(*bounds)
    aoi, base = powiaty.load()
    aoi = box(*aoi)
    _, extension = powiaty._bdot_extension()
    remainder = area.difference(aoi)
    if not remainder.difference(extension.buffer(powiaty.SIMPLIFY_M)).is_empty:
        extension = extension.union(union_all(list(powiaty._sokolka_extension().values())))
    covered = union_all(list(base.values())).union(extension.difference(aoi))
    missing = area.difference(covered)
    beyond_tolerance = remainder.difference(aoi.union(extension).buffer(powiaty.SIMPLIFY_M))
    try:
        shares = powiaty.powiat_shares(bounds)
    except ValueError as exc:
        return {}, missing.area, beyond_tolerance.area, str(exc)
    return shares, missing.area, beyond_tolerance.area, ""


def write_rows(path, records):
    with path.open("w", newline="", encoding="utf-8") as file:
        writer = csv.DictWriter(file, records[0], lineterminator="\n")
        writer.writeheader()
        writer.writerows(records)


def render(variant, panels, output):
    fig, axes = plt.subplots(1, len(TILES), figsize=(9.6, 3.8), dpi=100)
    for ax, (tile, base, core, outer, ortho, evrf, title) in zip(axes, panels):
        x0, y0, x1, y1 = outer
        extent = (x0, x1, y0, y1)
        ax.imshow(np.moveaxis(ortho, 0, -1), extent=extent)
        # A red cell in this preview represents a 4 m block with at least one EVRF gap.
        height, width = evrf.shape
        gaps = (~evrf).reshape(height // 4, 4, width // 4, 4).any(axis=(1, 3))
        tint = np.zeros((*gaps.shape, 4))
        tint[gaps] = (1, 0.12, 0.1, 0.8)
        ax.imshow(tint, extent=extent, interpolation="nearest")
        ax.add_patch(Rectangle(base[:2], base[2] - base[0], base[3] - base[1],
                               fill=False, ls="--", lw=1, edgecolor="#e8e1c0"))
        ax.add_patch(Rectangle(core[:2], core[2] - core[0], core[3] - core[1],
                               fill=False, lw=1, edgecolor="#63dded"))
        ax.set_title(f"{tile}\n{title}", fontsize=8)
        ax.set_xticks([])
        ax.set_yticks([])
    fig.suptitle(f"DW670 · {variant.upper()}\nRdzeń (błękit), obrys bazowy (kreski), luka NMPT EVRF (czerwień)\n"
                 "Liczby braków obejmują rdzeń i margines 32 m", fontsize=10)
    fig.text(0.5, 0.02, "EPSG:2180 · północ u góry · Źródło danych: GUGiK (geoportal.gov.pl)", ha="center", fontsize=8)
    fig.subplots_adjust(left=0.02, right=0.98, bottom=0.07, top=0.68, wspace=0.06)
    fig.savefig(output / f"{variant}.png")
    plt.close(fig)


def audit(index_dir, output):
    footprints = sheet_index(index_dir)
    pins = {(p["manifest"].split("-")[1].upper(), p["godlo"]): p for p in rows(PLAN / "cache.csv")}
    old_sheets = {(r["region"], r["produkt"], r["godło_1_5000"]) for r in rows(PLAN / "arkusze.csv")}
    old_packages = {(r["region"], r["teryt"], r["paczka"], r["zasięg"])
                    for r in rows(PLAN / "paczki-powiatowe.csv")}
    models = {r["godlo"]: r for r in manifest("gugik-nmpt-2025-d67-etap6")["files"]}
    evrf_blocks = manifest("gugik-nmpt-wcs-d67-etap6")["files"]
    kron_blocks = manifest("gugik-nmpt-wcs-kron86-d67-etap6")["files"]
    masks, counties, inventory, nmpt_sources = [], [], [], []
    copies = {}
    panels = {"przed": [], "po": []}
    for tile, variants in plan_copies():
        base = variants[0][1]
        copies[tile] = {}
        for variant, core, origin in variants:
            print(tile, variant, flush=True)
            outer = tuple(int(v) for v in box(*core).buffer(MARGIN, join_style="mitre").bounds)
            copies[tile][variant] = dict(bbox=core, origin=origin, with_margin=outer)
            area = box(*outer)
            codes = sorted(code for code, footprint in footprints.items()
                           if footprint.intersection(area).area > 0)
            inputs = {}
            for product in ("NMT", "ORTO"):
                selected = list(inputs_for(product, codes, pins))
                inputs[product] = [path for _, path, _ in selected if path is not None]
                for code, _, source in selected:
                    inventory.append(dict(tile=tile, variant=variant, scope="z marginesem", product=product, id=code,
                                          source=source, in_plan=(tile, product, code) in old_sheets))
            for product, records, asc in (("NMPT_EVRF", evrf_blocks, models), ("NMPT_KRON86", kron_blocks, {})):
                valid, used = nmpt_masks(outer, codes, asc, records)
                nmpt_sources.append(dict(tile=tile, variant=variant, product=product,
                                         count=len(used), files=" ".join(used)))
                if product == "NMPT_EVRF":
                    evrf = valid
                    evrf_sources = len(used)
                else:
                    kron = valid
                    kron_sources = len(used)
            nmt = np.isfinite(mosaic_nodes(inputs["NMT"], outer))
            window = np.s_[MARGIN:-MARGIN, MARGIN:-MARGIN]
            title = []
            with ExitStack() as stack:
                ortho = [stack.enter_context(rasterio.open(path)) for path in inputs["ORTO"]]
                vrts = []
                aligned = _as_epsg2180(ortho, vrts)
                for vrt in vrts:
                    stack.callback(vrt.close)
                thumb, _ = merge(aligned, indexes=[1, 2, 3], bounds=outer, res=4)
                for scope, bounds, part in (("rdzeń", core, window), ("z marginesem", outer, np.s_[:, :])):
                    ortho_missing, ortho_total = ortho_mask_coverage(aligned, bounds)
                    products = (("NMT", nmt[part], len(inputs["NMT"])), ("ORTO", None, len(ortho)),
                                ("NMPT_EVRF", evrf[part], evrf_sources), ("NMPT_KRON86", kron[part], kron_sources))
                    for product, valid, source_count in products:
                        missing = ortho_missing if valid is None else valid.size - np.count_nonzero(valid)
                        total = ortho_total if valid is None else valid.size
                        status = "ZMIERZONO" if source_count else "BRAK_LOKALNEGO_ŹRÓDŁA"
                        masks.append(dict(tile=tile, variant=variant, scope=scope, product=product,
                                          missing=missing, total=total, coverage_pct=round(100 * (total - missing) / total, 6),
                                          status=status))
                        if scope == "z marginesem":
                            count = f"{missing:,}".replace(",", " ") if source_count else "brak danych"
                            title.append(f"{product.replace('_', ' ')}: {count}")
            panels[variant].append((tile, base, core, outer, thumb, evrf, "\n".join((" · ".join(title[:2]), " · ".join(title[2:])))))
            selected_counties = {}
            for scope, bounds in (("kafel", core), ("far_field", powiaty.ring_bbox(origin))):
                shares, gap, outside, error = county_inventory(bounds)
                selected_counties[scope] = set(shares)
                counties.append(dict(tile=tile, variant=variant, scope=scope, bbox=bounds, teryt=" ".join(shares),
                                     shares=shares, gap_m2=round(gap, 3), beyond_tolerance_m2=round(outside, 3), error=error))
            for code in sorted(set.union(*selected_counties.values())):
                scope = " i ".join(scope for scope, selected in selected_counties.items() if code in selected)
                for package in PACKAGES:
                    source = f"gugik-{package}-{code}"
                    status = "BRAK_MANIFESTU"
                    if (MANIFESTS / f"{source}.json").is_file():
                        files = manifest(source)["files"]
                        for record in files:
                            verify(record)
                        status = source if files else "PUSTY_MANIFEST"
                    inventory.append(dict(tile=tile, variant=variant, scope=scope, product=package, id=code,
                                          source=status, in_plan=(tile, code, package, scope) in old_packages))
    (output / "kopie-planu.json").write_text(json.dumps(copies, indent=2) + "\n", encoding="utf-8")
    tables = (("maski", masks), ("prg", counties), ("inwentarz", inventory), ("nmpt-zrodla", nmpt_sources))
    for table, records in tables:
        write_rows(output / f"{table}.csv", records)
    differences = {}
    for tile in TILES:
        groups = {}
        for variant in ("przed", "po"):
            groups[variant] = {f"{r['product']} {r['id']} {r['source']} ({r['scope']})" for r in inventory
                               if r["tile"] == tile and r["variant"] == variant}
            groups[variant].update(f"{r['product']} {name}" for r in nmpt_sources
                                   if r["tile"] == tile and r["variant"] == variant for name in r["files"].split())
        differences[tile] = dict(dodano=sorted(groups["po"] - groups["przed"]),
                                 usunięto=sorted(groups["przed"] - groups["po"]))
    (output / "roznice.json").write_text(json.dumps(differences, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    for variant, subset in panels.items():
        render(variant, subset, output)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--index-dir", required=True, type=Path, help="Local NMT WFS XML snapshots from stage 6")
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    audit(args.index_dir, args.output)
