"""Pozyskanie i odbiór źródeł fali 27. Uruchamiać przez wgpy.cmd z katalogu repo."""
import argparse
import csv
import json
import shutil
import subprocess
import sys
import time
from concurrent.futures import ThreadPoolExecutor
from contextlib import ExitStack
from pathlib import Path
from urllib.parse import urlsplit

import numpy as np
import rasterio
from shapely import box, union_all
from shapely.geometry import Polygon

PLAN = Path(__file__).resolve().parent
ROOT = PLAN.parents[2]
sys.path.insert(0, str(ROOT / "tools/worldgen"))
import gugik_index as gi
from ingest import sheet_files
from build_region import _as_epsg2180, ortho_mask_coverage
from regions import REGIONS
from sources import USER_AGENT, load_manifest, now_utc, save_manifest, sha256_of
from terrain import mosaic_nodes

MARGIN = 32  # WORKING_VALUE: spójnie z falą 24
TEMPLATES = {
    "NMT": "gugik-nmt-2025-d67-etap6",
    "ORTO": "gugik-orto-2025-rgb-0p25-d67-etap6",
}


def write_rows(name, fields, records):
    with (PLAN / name).open("w", encoding="utf-8", newline="") as stream:
        writer = csv.writer(stream, lineterminator="\n")
        writer.writerow(fields)
        writer.writerows(records)


def rows(name):
    with (PLAN / name).open(encoding="utf-8", newline="") as stream:
        return list(csv.DictReader(stream))


def approved(url, host):
    parts = urlsplit(url)
    if parts.scheme != "https" or parts.netloc != host:
        raise ValueError(f"Adres spoza oficjalnej usługi GUGiK: {url}")


def select(product, area, out):
    bounds = area.bounds
    index, template, _ = gi.INDEX_SERVICES[product]
    approved(index, "mapy.geoportal.gov.pl")
    selected = {}
    years = [2025] if product == "NMT" else [2025, 2024, 2023, 2022]
    for year in years:
        layer = template.format(year=year)
        path = out / f"{product}-{year}.xml"
        if not path.exists():
            path.write_bytes(gi.get_feature(gi._session(), index, layer, bounds))
        for sheet in sorted(gi.parse_features(product, layer, path.read_bytes()),
                            key=lambda sheet: sheet.date or "", reverse=True):
            attrs = sheet.attrs
            if not sheet.ring or not sheet.url or attrs.get("uklad_xy") != "PL-1992":
                continue
            if product == "NMT" and (attrs.get("char_przestrz") != "1.00 m"
                                     or attrs.get("uklad_h") != "PL-EVRF2007-NH"
                                     or not attrs.get("format", "").startswith("ARC/INFO")):
                continue
            if product == "ORTO" and (attrs.get("piksel") != "0.25" or attrs.get("kolor") != "RGB"):
                continue
            polygon = Polygon(sheet.ring)
            if polygon.intersection(area).area > 0:
                approved(sheet.url, "opendata.geoportal.gov.pl")
                selected.setdefault(attrs["godlo"], (polygon, sheet_files([attrs])[0]))
        if area.difference(union_all([g for g, _ in selected.values()])).area <= 1:
            break
    print(f"{product}: {len(selected)} arkuszy w obwiedni zapytania {bounds}", flush=True)
    return selected


def areas():
    tiles = [row["tile"] for row in rows("queue.csv")]
    core = {tile: box(*REGIONS[tile].bbox) for tile in tiles}
    padded = {tile: area.buffer(MARGIN, cap_style="square", join_style="mitre")
              for tile, area in core.items()}
    return core, padded


def raster_cache():
    cache = {}
    for path in sorted((ROOT / "Data/SourceManifests").glob("gugik-*.json")):
        if path.name.startswith(("gugik-nmt-", "gugik-orto-")):
            for record in load_manifest(path.stem)["files"]:
                if (ROOT / record["local_path"]).is_file():
                    cache.setdefault(record["url"], record)
    return cache


def transfer(meta, files, cache):
    dest = ROOT / "Data/raw/gugik" / meta["id"]
    dest.mkdir(exist_ok=True)

    def fetch(item):
        order, spec = item
        url = spec["url"]
        previous = cache.get(url)
        if previous:
            path = ROOT / previous["local_path"]
            if path.stat().st_size != previous["size_bytes"] or sha256_of(path) != previous["sha256"]:
                raise ValueError(f"Niezgodny cache: {path}")
            return previous, "reused"
        path = dest / spec["name"]
        state = "adopted"
        if not path.exists():
            tmp = path.with_suffix(path.suffix + ".part")
            print(f"[get] {url}", flush=True)
            if order < 3:
                time.sleep(order)
            subprocess.run(["curl.exe", "-fsS", "--user-agent", USER_AGENT, "--connect-timeout", "20",
                            "--speed-limit", "1024", "--speed-time", "45", "--max-time", "240",
                            "--retry", "2", "--retry-all-errors", "-o", str(tmp), url], check=True)
            for attempt in range(6):
                try:
                    tmp.replace(path)
                    break
                except PermissionError as error:
                    if getattr(error, "winerror", None) != 32 or attempt == 5:
                        raise
                    time.sleep(attempt + 1)
            state = "downloaded"
        record = {k: v for k, v in spec.items() if k != "name"}
        record.update(local_path=path.relative_to(ROOT).as_posix(), sha256=sha256_of(path),
                      size_bytes=path.stat().st_size, downloaded_utc=now_utc())
        print(f"[{state}] {path.name} {record['size_bytes']} B", flush=True)
        return record, state

    with ThreadPoolExecutor(max_workers=3) as pool:
        verified = list(pool.map(fetch, enumerate(files)))
    save_manifest({**meta, "files": [record for record, _ in verified]})
    return verified


def acquire(out):
    core, padded = areas()
    footprint = union_all(list(padded.values()))
    if (ROOT / "Data/raw/gugik").resolve() != (out.parent.parent / "Data/raw/gugik").resolve():
        raise ValueError("Oczekiwano współdzielonego Data/raw/gugik obok głównego katalogu artifacts")
    if shutil.disk_usage(ROOT / "Data/raw/gugik").free < 10 * 1024**3:
        raise ValueError("WORKING_VALUE: wymagane 10 GiB wolnego miejsca na cache rastrów")
    existing = raster_cache()
    stats = {kind: {"files": 0, "bytes": 0} for kind in ("reused", "adopted", "downloaded")}
    inventory, pins, cover, references = [], [], {}, {}
    for product, template in TEMPLATES.items():
        selected = select(product, footprint, out)
        by_tile = {
            tile: [key for key, (poly, _) in sorted(selected.items()) if poly.intersection(area).area > 0]
            for tile, area in padded.items()
        }
        for tile, keys in by_tile.items():
            geometry = union_all([selected[key][0] for key in keys])
            cover[tile, product] = 100 * geometry.intersection(core[tile]).area / core[tile].area
            missing = padded[tile].difference(geometry).area
            if missing > 1:
                raise ValueError(f"{tile}: {product} brakuje {missing:.2f} m² w skorowidzu z marginesem")
        chosen = sorted({key for keys in by_tile.values() for key in keys})
        records = {}
        for year in sorted({selected[key][1]["akt_rok"] for key in chosen}):
            meta = load_manifest(template)
            ident = template.replace("2025", year, 1).replace("etap6", "etap9")
            meta.update(id=ident, name=ident, region=PLAN.name, used_by=[f"Data/Plans/{PLAN.name}"])
            files = [selected[key][1] for key in chosen if selected[key][1]["akt_rok"] == year]
            for record, state in transfer(meta, files, existing):
                stats[state]["files"] += 1
                stats[state]["bytes"] += record["size_bytes"]
                key = record["godlo"]
                records[key] = record
                pins.append((ident, key, record["local_path"], record["sha256"]))
                references[record["local_path"]] = record
        for tile, keys in by_tile.items():
            for key in keys:
                record = records[key]
                inventory.append((tile, product, key, "LOKALNIE", record["akt_rok"], record["akt_data"]))
    packages = set()
    for row in rows("paczki-powiatowe.csv"):
        packages.add(f"gugik-{row['paczka']}-{row['teryt']}")
    for ident in sorted(packages):
        manifest = load_manifest(ident)
        if not manifest or not manifest["files"]:
            raise ValueError(f"Brak istniejącego manifestu {ident}")
        for record in manifest["files"]:
            approved(record["url"], "opendata.geoportal.gov.pl")
            path = ROOT / record["local_path"]
            if not path.is_file() or path.stat().st_size != record["size_bytes"] or sha256_of(path) != record["sha256"]:
                raise ValueError(f"Niezgodny cache {path}")
            pins.append((ident, ident.rsplit("-", 1)[-1], record["local_path"], record["sha256"]))
            references[record["local_path"]] = record
    write_rows("arkusze.csv", ("region", "produkt", "godło_1_5000", "status", "rok", "data"), inventory)
    write_rows("cache.csv", ("manifest", "godlo", "local_path", "sha256"), sorted(pins))
    stats["bytes_in_inventory"] = sum(r["size_bytes"] for r in references.values())
    print(json.dumps(stats), flush=True)
    (out / "transfer.json").write_text(json.dumps(stats, indent=2) + "\n", encoding="utf8")
    return cover


def audit(cover):
    pins = rows("cache.csv")
    files = {(p["manifest"].split("-")[1].upper(), p["godlo"]): ROOT / p["local_path"] for p in pins}
    index = rows("arkusze.csv")
    output = []
    for row in rows("queue.csv"):
        tile = row["tile"]
        x, y, east, north = REGIONS[tile].bbox
        bounds = x - MARGIN, y - MARGIN, east + MARGIN, north + MARGIN
        chosen = [files["NMT", r["godło_1_5000"]] for r in index if r["region"] == tile and r["produkt"] == "NMT"]
        missing = ~np.isfinite(mosaic_nodes(chosen, bounds))
        bad = int(missing.sum())
        core_bad = int(missing[MARGIN:-MARGIN, MARGIN:-MARGIN].sum())
        with ExitStack() as stack:
            srcs = [stack.enter_context(rasterio.open(files["ORTO", r["godło_1_5000"]]))
                    for r in index if r["region"] == tile and r["produkt"] == "ORTO"]
            vrts = []
            aligned = _as_epsg2180(srcs, vrts)
            for vrt in vrts:
                stack.enter_context(vrt)
            if any((image.crs.to_epsg(), image.res, image.count) != (2180, (0.25, 0.25), 3) for image in aligned):
                raise ValueError(f"{tile}: nieoczekiwany CRS, piksel lub liczba pasm ORTO")
            ortho_bad, _ = ortho_mask_coverage(aligned, (x, y, east, north))
        print(f"{tile}: NoData NMT {core_bad} w rdzeniu, {bad} z marginesem, ORTO {ortho_bad} w rdzeniu", flush=True)
        output.append((tile, f"{cover[tile, 'NMT']:.6f}", f"{cover[tile, 'ORTO']:.6f}",
                       core_bad, bad, ortho_bad, MARGIN))
    write_rows("pokrycie.csv", ("region", "NMT_proc_bbox", "ORTO_proc_bbox",
                               "NMT_NoData_rdzen", "NMT_NoData_z_marginesem", "ORTO_NoData_rdzen", "margines_m"), output)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dowody", type=Path)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--skorowidze", action="store_true", help="Pobierz tylko odpowiedzi WFS do dowodów")
    mode.add_argument("--odbior", action="store_true", help="Zweryfikuj istniejące rastry bez transferu i zmiany manifestów")
    args = parser.parse_args()
    args.dowody.mkdir(parents=True, exist_ok=True)
    if args.skorowidze:
        footprint = union_all(list(areas()[1].values()))
        for product in TEMPLATES:
            select(product, footprint, args.dowody)
    elif args.odbior:
        core, padded = areas()
        footprint = union_all(list(padded.values()))
        cover = {}
        inventory = rows("arkusze.csv")
        for product in TEMPLATES:
            selected = select(product, footprint, args.dowody)
            for tile, area in core.items():
                geometry = union_all([selected[r["godło_1_5000"]][0] for r in inventory
                                      if r["region"] == tile and r["produkt"] == product])
                cover[tile, product] = 100 * geometry.intersection(area).area / area.area
        audit(cover)
    else:
        audit(acquire(args.dowody.resolve()))
