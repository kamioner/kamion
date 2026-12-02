"""Inventory and acquire GUGiK inputs for the nine tiles of stage 7."""
import csv
import json
import sys
from contextlib import ExitStack
from pathlib import Path
from urllib.parse import urlsplit

import numpy as np
import rasterio
from shapely.geometry import Polygon, box

sys.path.insert(0, str(Path("tools/worldgen").resolve()))
import gugik_index as gi
import powiaty
import terrain
from build_region import _as_epsg2180, ortho_mask_coverage
from ingest import covers, pick_latest, sheet_files
from regions import REGIONS
from sources import Downloader, MANIFEST_DIR, REPO_ROOT, load_manifest, save_manifest, sha256_of

PLAN = Path(__file__).parent
TILES = {
    tile: REGIONS[tile].bbox for tile in
    ("s8-02", "s8-01", "dk65-01", "dk8-s8-jeroniki", "dk65-02", "dk65-05", "dk65-06")
}
TILES.update({"s19-krynice-01": (768779, 599295, 770827, 601343),
              "s19-krynice-02": (768779, 601343, 770827, 603391)})
MARGIN = 32


def write_csv(name, fields, records):
    with (PLAN / name).open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fields.split(","), lineterminator="\n")
        writer.writeheader()
        writer.writerows(records)


def expand(bounds):
    x, y, xx, yy = bounds
    return x - MARGIN, y - MARGIN, xx + MARGIN, yy + MARGIN


def records_by_url():
    records = {}
    for path in sorted(MANIFEST_DIR.glob("gugik-*.json")):
        for record in load_manifest(path.stem).get("files", []):
            if {"url", "sha256", "size_bytes", "local_path"} <= record.keys():
                records.setdefault(record["url"], []).append(record)
    return records


def valid(record):
    path = REPO_ROOT / record["local_path"]
    return (path.is_file() and path.stat().st_size == record["size_bytes"]
            and sha256_of(path) == record["sha256"])


def select(product):
    endpoint, layer, _ = gi.INDEX_SERVICES[product]
    expanded = {tile: expand(bounds) for tile, bounds in TILES.items()}
    xmin, ymin, xmax, ymax = zip(*expanded.values())
    extent = (min(xmin), min(ymin), max(xmax), max(ymax))
    selected = {}
    session = gi._session()
    years = (2025,) if product == "NMT" else (2025, 2024, 2023, 2022)
    for year in years:
        name = layer.format(year=year)
        response = gi.get_feature(session, endpoint, name, extent)
        sheets = [dict(hit.attrs, ring=hit.ring) for hit in gi.parse_features(product, name, response)
                  if hit.url and hit.ring and urlsplit(hit.url).hostname == "opendata.geoportal.gov.pl"]
        for tile, bounds in expanded.items():
            if tile in selected:
                continue
            def eligible(row):
                if row.get("uklad_xy") != "PL-1992":
                    return False
                if product == "NMT":
                    return (row.get("char_przestrz") == "1.00 m"
                            and row.get("uklad_h") == "PL-EVRF2007-NH"
                            and row.get("format", "").startswith("ARC/INFO"))
                return row.get("piksel") == "0.25" and row.get("kolor") == "RGB"

            rows = pick_latest(sheets, bounds, eligible, key="akt_rok")
            if rows:
                # The WFS result covers the union extent. Keep only sheets touching this tile.
                selected[tile] = [row for row in rows
                                  if Polygon(row["ring"]).intersection(box(*bounds)).area > 0]
        if len(selected) == len(TILES):
            return selected
    raise ValueError(f"{product}: brak pełnego pokrycia {sorted(TILES.keys() - selected.keys())}")


def acquire():
    cached = records_by_url()
    dl = Downloader()
    inventory, sheets, packages = {}, [], []
    selected = {product: select(product) for product in ("NMT", "ORTO")}
    for product, by_tile in selected.items():
        by_manifest = {}
        for tile, rows in by_tile.items():
            for spec in sheet_files(rows):
                year = spec["akt_rok"]
                ident = (f"gugik-nmt-{year}-d67-etap7" if product == "NMT"
                         else f"gugik-orto-{year}-rgb-0p25-d67-etap7")
                url = spec["url"]
                records = by_manifest.setdefault(ident, {})
                if url not in records:
                    record = next((rec for rec in cached.get(url, []) if valid(rec)), None)
                    if record is None:
                        local = Path("Data/raw/gugik") / ident / spec["name"]
                        result = dl.fetch(url, REPO_ROOT / local, None)
                        record = dict(result, local_path=local.as_posix())
                    records[url] = {**{k: v for k, v in spec.items() if k != "name"},
                                    **{k: record[k] for k in ("local_path", "size_bytes", "sha256", "downloaded_utc")}}
                sheets.append(dict(region=tile, produkt=product, godło_1_5000=spec["godlo"],
                                   status="LOKALNIE", data=spec["akt_data"]))
        for ident, records in by_manifest.items():
            template = load_manifest("gugik-nmt-2025-d67-etap5" if product == "NMT"
                                     else "gugik-orto-2024-rgb-0p25-d67-etap6")
            template.update(id=ident, name=ident, region="d67-etap7",
                            used_by=["Data/Plans/d67-etap7"], files=list(records.values()))
            save_manifest(template)
            inventory.update((r["url"], (ident, r)) for r in records.values())

    for tile, bounds in TILES.items():
        core = set(powiaty.powiaty_for_bbox(bounds))
        origin = box(*bounds).centroid
        ring = set(powiaty.powiaty_for_bbox(powiaty.ring_bbox((origin.x, origin.y))))
        for county in sorted(core | ring):
            for kind in ("bdot10k", "lod1-2024", "lod2-2017"):
                ident = f"gugik-{kind}-{county}"
                for record in load_manifest(ident)["files"]:
                    if record["url"] not in inventory:
                        if not valid(record):
                            raise ValueError(f"Brak przypiętej paczki: {ident}")
                        inventory[record["url"]] = (ident, record)
                scope = "kafel i far_field" if county in core else "far_field"
                packages.append(dict(region=tile, teryt=county, zasięg=scope, paczka=kind, status="LOKALNIE"))

    write_csv("arkusze.csv", "region,produkt,godło_1_5000,status,data", sheets)
    write_csv("paczki-powiatowe.csv", "region,teryt,zasięg,paczka,status", packages)
    fields = "manifest,godlo,local_path,sha256,size_bytes,url"
    write_csv("cache.csv", fields, [
        {"manifest": ident, **{key: rec.get(key, "") for key in fields.split(",")[1:]}}
        for ident, rec in sorted(inventory.values(), key=lambda item: (item[0], item[1]["url"]))
    ])

    coverage = []
    for tile, bounds in TILES.items():
        nmt, orto = (selected[product][tile] for product in ("NMT", "ORTO"))
        paths = [[REPO_ROOT / inventory[row["url_do_pobrania"]][1]["local_path"] for row in rows]
                 for rows in (nmt, orto)]
        height = terrain.mosaic_nodes(paths[0], expand(bounds))
        with ExitStack() as stack:
            sources = [stack.enter_context(rasterio.open(path)) for path in paths[1]]
            vrts = []
            aligned = _as_epsg2180(sources, vrts)
            for vrt in vrts:
                stack.enter_context(vrt)
            missing, _ = ortho_mask_coverage(aligned, bounds)
        row = dict(region=tile, nmt_index_pct=round(100 * covers(nmt, expand(bounds)), 6),
                   orto_index_pct=round(100 * covers(orto, expand(bounds)), 6),
                   nmt_nodata_32m=int(np.isnan(height).sum()),
                   nmt_nodata_rdzen=int(np.isnan(height[MARGIN:-MARGIN, MARGIN:-MARGIN]).sum()),
                   orto_nodata_rdzen=missing)
        print(row, flush=True)
        coverage.append(row)
    write_csv("pokrycie.csv", ",".join(coverage[0]), coverage)
    print(json.dumps(dl.stats), flush=True)


if __name__ == "__main__":
    acquire()
