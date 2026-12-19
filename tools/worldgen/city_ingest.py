"""Prepare and receive the shared Białystok source queue in plan order."""
import argparse
import csv
import hashlib
import msvcrt
import os
import shutil
import subprocess
import sys
import time
from collections import defaultdict
from contextlib import ExitStack, contextmanager
from pathlib import Path
from urllib.parse import urlsplit
import json
import math

import numpy as np
import rasterio
import shapely

from . import gugik_index as gi
from .powiaty import powiaty_for_bbox, ring_bbox
from .sources import (CHUNK, MANIFEST_DIR, REPO_ROOT, Downloader, atomic_output,
                      load_manifest, now_utc, sha256_of)
from .terrain import fill_nmt_from_sheets, mosaic_nodes, repair_nmt
from .regions import REGIONS, authored_sources, source_pins
from . import podlasie_gaps as gaps
from .wave_inputs import regional_inputs, rows

sys.path.insert(0, str(Path(__file__).parent))
from build_region import _as_epsg2180, ortho_mask_coverage
from ingest import LIC_GUGIK, sheet_files

EVIDENCE = REPO_ROOT / "artifacts/codex-bialystok-ingest-s25"
PLAN = REPO_ROOT / "artifacts/codex-bialystok-prep-s25/wejscia"
CITY = REPO_ROOT / "artifacts/codex-bialystok-plan-s25/plan.csv"
NMT_YEAR = "2025"
ORTO_YEARS = ("2024", "2025", "2022")
WEST_YEAR = "2022"
WEST = {"bialystok-starosielce-zachod", "bialystok-starosielce-klepacze"}
CACHE_ROOT = Path("C:/Users/matma/Documents/Claude/kamion")
PACKAGE_TYPES = ("bdot10k", "lod1-2024", "lod2-2017")
MARGIN = 32


def write_json(path, value):
    with atomic_output(path) as temp:
        temp.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def city_tiles():
    return [REGIONS[entry["region"]] for entry in rows(CITY)]


def padded(region):
    x0, y0, x1, y1 = region.bbox
    return shapely.box(x0 - MARGIN, y0 - MARGIN, x1 + MARGIN, y1 + MARGIN)


def index():
    path = EVIDENCE / "skorowidz.json"
    snapshot = json.loads(path.read_text(encoding="utf-8")) if path.exists() else {}
    bbox = shapely.union_all([padded(tile) for tile in city_tiles()]).bounds
    with gi._session() as session:
        for product, years in (("NMT", (NMT_YEAR, "2022", "2024")), ("ORTO", ORTO_YEARS)):
            endpoint, template, _ = gi.INDEX_SERVICES[product]
            for year in years:
                layer = template.format(year=year)
                if layer in snapshot:
                    continue
                print(product, layer, bbox, flush=True)
                xml = gi.get_feature(session, endpoint, layer, bbox)
                features = gi.parse_features(product, layer, xml)
                records = [dict(record, ring=feature.ring)
                           for record, feature in zip(gi.summarise(features), features)]
                if not records:
                    raise ValueError(f"{layer}: pusta odpowiedź skorowidza")
                snapshot[layer] = {"url": endpoint, "bbox": bbox, "retrieved_utc": now_utc(),
                                   "records": records}
                write_json(path, snapshot)
                print(f"{layer}: {len(records)} rekordów", flush=True)


TABLES = {
    "queue.csv": ("tile",),
    "arkusze.csv": ("region", "produkt", "godło_1_5000", "status"),
    "cache.csv": ("manifest", "godlo", "local_path", "sha256"),
    "paczki-powiatowe.csv": ("region", "teryt", "paczka", "status", "zasięg"),
}


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def write_csv(path, columns, records):
    with atomic_output(path) as temp, temp.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, columns, lineterminator="\n")
        writer.writeheader()
        writer.writerows(records)


def folder_for(tile):
    return PLAN / "nmt-2022" if tile in WEST else PLAN


def nmt_year(tile):
    return WEST_YEAR if tile in WEST else NMT_YEAR


def chosen_sheets(snapshot, product, year, footprint):
    _, template, _ = gi.INDEX_SERVICES[product]
    records = snapshot[template.format(year=year)]["records"]
    footprints = {}
    selected = []
    for record in records:
        if record.get("uklad_xy") != "PL-1992" or not record.get("ring"):
            continue
        if product == "NMT":
            if (record.get("char_przestrz") != "1.00 m"
                    or record.get("uklad_h") != "PL-EVRF2007-NH"
                    or not record.get("format", "").startswith("ARC/INFO")):
                continue
        elif record.get("piksel") != "0.25" or record.get("kolor") != "RGB":
            continue
        shape = shapely.Polygon(record["ring"])
        if shape.intersection(footprint).area > 0:
            godlo = record["godlo"]
            if godlo in footprints or not record.get("url_do_pobrania"):
                raise ValueError(f"{product} {year}: niejednoznaczne źródło godła {godlo}")
            footprints[godlo] = shape
            selected.append(record)
    if footprint.difference(shapely.union_all(list(footprints.values()))).area > 0.01:
        raise ValueError(f"{product} {year}: skorowidz nie pokrywa całego bbox")
    return sorted(sheet_files(selected), key=lambda record: record["godlo"])


def plan():
    snapshot = read_json(EVIDENCE / "skorowidz.json")
    selections = {}
    for region in city_tiles():
        if region.id == "bialystok-bagnowka":
            continue
        prod = {
            "NMT": chosen_sheets(snapshot, "NMT", nmt_year(region.id), padded(region)),
            "ORTO": chosen_sheets(snapshot, "ORTO", "2024", shapely.box(*region.bbox)),
        }
        core = set(powiaty_for_bbox(region.bbox))
        counties = {teryt: "kafel i far_field" if teryt in core else "far_field"
                    for teryt in powiaty_for_bbox(ring_bbox(region.origin))}
        selections[region.id] = {"products": prod, "counties": counties}
    write_json(EVIDENCE / "wybor.json", selections)
    for folder in (PLAN, PLAN / "nmt-2022"):
        folder.mkdir(exist_ok=True)
        tables = {name: rows(folder / name) if (folder / name).exists() else []
                  for name in TABLES}
        for tile, spec in selections.items():
            if folder_for(tile) != folder or any(r["tile"] == tile for r in tables["queue.csv"]):
                continue
            tables["queue.csv"].append({"tile": tile})
            for product, records in spec["products"].items():
                tables["arkusze.csv"].extend(
                    {"region": tile, "produkt": product, "godło_1_5000": rec["godlo"], "status": "DO_ODBIORU"}
                    for rec in records
                )
            tables["paczki-powiatowe.csv"].extend(
                {"region": tile, "teryt": teryt, "paczka": package, "status": "DO_ODBIORU", "zasięg": extent}
                for teryt, extent in spec["counties"].items() for package in PACKAGE_TYPES
            )
        for name, records in tables.items():
            write_csv(folder / name, TABLES[name], records)


@contextmanager
def lock(path):
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("a+b") as handle:
        while True:
            handle.seek(0)
            try:
                msvcrt.locking(handle.fileno(), msvcrt.LK_NBLCK, 1)
                break
            except OSError as error:
                if error.errno != 13:
                    raise
                time.sleep(1)
        try:
            yield
        finally:
            handle.seek(0)
            msvcrt.locking(handle.fileno(), msvcrt.LK_UNLCK, 1)


def cache_matches(path, record):
    return (path.is_file() and path.stat().st_size == record["size_bytes"]
            and sha256_of(path) == record["sha256"])


def cache_record(record):
    path = REPO_ROOT / record["local_path"]
    if not cache_matches(path, record):
        raise ValueError(f"Brak zgodności rozmiaru lub SHA-256: {path}")
    return path


def file_catalog():
    records = defaultdict(list)
    for path in sorted(MANIFEST_DIR.glob("gugik-*.json")):
        for record in read_json(path).get("files", ()):
            if all(key in record for key in ("url", "local_path", "sha256", "size_bytes")):
                records[record["url"]].append((path.stem, record))
    return records


def manifest_id(product, year):
    return (f"gugik-nmt-{year}-bialystok-ingest-s25" if product == "NMT"
            else f"gugik-orto-{year}-rgb-0p25-bialystok-ingest-s25")


def download(dl, url, path, expected=None, validate=None):
    if urlsplit(url).hostname != "opendata.geoportal.gov.pl" or urlsplit(url).scheme != "https":
        raise ValueError(f"URL poza oficjalnym serwisem GUGiK: {url}")
    path.parent.mkdir(parents=True, exist_ok=True)
    for attempt in range(3):
        try:
            with atomic_output(path) as temp:
                dl._pace()
                print(f"[pobierz] {url}", flush=True)
                with dl.s.get(url, stream=True, timeout=(30, 120)) as response, temp.open("wb") as stream:
                    response.raise_for_status()
                    for chunk in response.iter_content(CHUNK):
                        stream.write(chunk)
                size = temp.stat().st_size
                digest = sha256_of(temp)
                if not size or expected and (size, digest) != (expected["size_bytes"], expected["sha256"]):
                    raise ValueError(f"Nieprawidłowa zawartość pobrania {url}")
                if validate:
                    validate(temp)
            print(f"[odebrano] {size} B {digest}", flush=True)
            return {"size_bytes": size, "sha256": digest, "downloaded_utc": now_utc()}
        except (OSError, ValueError) as error:
            if attempt == 2:
                raise
            print(f"[ponów] {type(error).__name__}: {error}", flush=True)
            time.sleep(5 * (attempt + 1))


def check_raster(path, product):
    with rasterio.open(path) as src:
        resolution, bands = (1, 1) if product == "NMT" else (0.25, 3)
        if not all(math.isclose(value, resolution, rel_tol=0, abs_tol=1e-8) for value in src.res) or src.count < bands:
            raise ValueError(f"Nieoczekiwany raster {path}: {src.res}, {src.count} kanałów")
        src.read(1, window=rasterio.windows.Window(0, 0, 1, 1))


def receive_sheet(dl, catalog, product, spec, pinned):
    url = spec["url"]
    key = hashlib.sha256(url.encode("utf-8")).hexdigest()
    stats = CACHE_ROOT / "artifacts/locks/gugik-city"
    if pinned:
        manifest = load_manifest(pinned["manifest"])
        record, = (r for r in manifest["files"] if all(r.get(k) == pinned[k]
                   for k in ("godlo", "local_path", "sha256")))
        if record["url"] != url:
            raise ValueError(f"Konflikt wersji arkusza {product} {spec['godlo']}")
    with lock(stats / f"{key}.lock"):
        candidates = [(pinned["manifest"], record)] if pinned else catalog.get(url, [])
        for ident, record in candidates:
            if cache_matches(REPO_ROOT / record["local_path"], record):
                return ident, record
        if pinned:
            download(dl, url, REPO_ROOT / record["local_path"], expected=record,
                     validate=lambda path: check_raster(path, product))
            return pinned["manifest"], record
        ident = manifest_id(product, spec["akt_rok"])
        rel = f"Data/raw/gugik/{ident}/{spec['name']}"
        path = REPO_ROOT / rel
        receipt = stats / f"{key}.json"
        data = read_json(receipt) if receipt.exists() else {}
        if data.get("local_path") != rel or not cache_matches(path, data):
            if path.exists():
                raise ValueError(f"Brak zweryfikowanego pokwitowania dla {path}")
            data = download(dl, url, path, validate=lambda path: check_raster(path, product))
            data["local_path"] = rel
            write_json(receipt, data)
        record = {k: v for k, v in spec.items() if k != "name"} | data
        manifest = load_manifest(ident) or {
            "id": ident, "provider": "Główny Urząd Geodezji i Kartografii", "product": product,
            "index_service": gi.INDEX_SERVICES[product][0], "crs": "EPSG:2180 (PL-1992)",
            "format": "ARC/INFO ASCII GRID" if product == "NMT" else "GeoTIFF",
            "resolution_m": 1 if product == "NMT" else 0.25,
            **LIC_GUGIK, "in_git": False, "files": [],
        }
        if product == "NMT":
            manifest["vertical_crs"] = "PL-EVRF2007-NH"
        else:
            manifest["usage_restriction"] = "visual reference + alignment QA only"
        manifest["files"] = sorted([r for r in manifest["files"] if r["url"] != url] + [record],
                                   key=lambda r: r["godlo"])
        write_json(MANIFEST_DIR / f"{ident}.json", manifest)
        catalog[url].append((ident, record))
        return ident, record


def receive_packages(dl, packages):
    for package in packages:
        ident = f"gugik-{package['paczka']}-{package['teryt']}"
        for record in load_manifest(ident)["files"]:
            url = record["url"]
            key = hashlib.sha256(url.encode("utf-8")).hexdigest()
            with lock(CACHE_ROOT / "artifacts/locks/gugik-city" / f"{key}.lock"):
                path = REPO_ROOT / record["local_path"]
                if not cache_matches(path, record):
                    download(dl, url, path, expected=record)


def audit_masks(region, records):
    nmt_bounds = padded(region).bounds
    z = mosaic_nodes([REPO_ROOT / r["local_path"] for r in records["NMT"]], nmt_bounds)
    nmt_missing = int(z.size - np.count_nonzero(np.isfinite(z)))
    fallback_id = authored_sources(region.id).get("nmt_fallback_manifest") or source_pins(region.id).get("nmt_fallback_manifest")
    fallback_fills = 0
    if fallback_id:
        paths = [cache_record(record) for record in load_manifest(fallback_id)["files"]]
        fallback_fills = fill_nmt_from_sheets(z, nmt_bounds, paths)
    spec = gaps.policy(region.id)
    if spec:
        gaps.apply(z, nmt_bounds, spec)
        fallback_fills = nmt_missing
    remaining = nmt_missing - fallback_fills
    with ExitStack() as stack:
        sources = [stack.enter_context(rasterio.open(REPO_ROOT / r["local_path"])) for r in records["ORTO"]]
        vrts = []
        try:
            orto_missing, orto_total = ortho_mask_coverage(_as_epsg2180(sources, vrts), region.bbox,
                                                            country=gaps.boundary(spec))
        finally:
            for vrt in vrts:
                vrt.close()
    singleton_fills = []
    if remaining:
        from scipy import ndimage

        _, count = ndimage.label(~np.isfinite(z), structure=np.ones((3, 3), dtype=bool))
        if count == remaining:
            # The production repair accepts enclosed singletons even inside road footprints.
            try:
                repairs = repair_nmt(z, nmt_bounds, {r["godlo"] for r in records["NMT"]},
                                     lambda: shapely.STRtree([]))
            except ValueError as error:
                print(f"[maska NMT] {error}", flush=True)
            else:
                singleton_fills = [r["bbox_epsg2180"][:2] for r in repairs]
    return dict(nmt_missing=nmt_missing, nmt_total=int(z.size), nmt_fallback_fills=fallback_fills,
                nmt_singleton_fills=singleton_fills,
                orto_missing=orto_missing, orto_total=orto_total)


def run(*args, capture=False):
    return subprocess.run(args, cwd=REPO_ROOT, check=True, text=True, encoding="utf-8",
                          capture_output=capture).stdout


def publish():
    target = CACHE_ROOT / EVIDENCE.relative_to(REPO_ROOT)
    target.mkdir(exist_ok=True)
    for path in EVIDENCE.glob("*"):
        if path.is_file():
            with atomic_output(target / path.name) as temp:
                shutil.copyfile(path, temp)


def receive():
    selection = read_json(EVIDENCE / "wybor.json")
    catalog = file_catalog()
    cache_record(load_manifest("osm-geofabrik-podlaskie"))
    reports = EVIDENCE / "odbior.json"
    audits = read_json(reports) if reports.exists() else {}
    staged = EVIDENCE / "stage.csv"
    checks = rows(staged) if staged.exists() else []
    dl = Downloader()
    blocked = []
    for region in city_tiles():
        tile = region.id
        if tile not in selection or any(check["Region"] == tile for check in checks):
            continue
        print(f"[kafel] {tile}", flush=True)
        folder = folder_for(tile)
        packages = rows(folder / "paczki-powiatowe.csv")
        receive_packages(dl, [p for p in packages if p["region"] == tile])
        pins = rows(folder / "cache.csv")
        records = defaultdict(list)
        for product, specs in selection[tile]["products"].items():
            for spec in specs:
                pin = next((p for p in pins if p["godlo"] == spec["godlo"]
                            and p["manifest"].startswith(f"gugik-{product.lower()}-")), None)
                ident, record = receive_sheet(dl, catalog, product, spec, pin)
                if pin is None:
                    pins.append({"manifest": ident, **{k: record[k] for k in ("godlo", "local_path", "sha256")}})
                records[product].append(record)
        audit = audit_masks(region, records)
        audits[tile] = audit
        write_json(reports, audits)
        if (audit["nmt_missing"] != audit["nmt_fallback_fills"] + len(audit["nmt_singleton_fills"])
                or audit["orto_missing"]):
            print(f"[wstrzymano] {tile}: luki maski {audit}", flush=True)
            blocked.append(tile)
            continue
        write_csv(folder / "cache.csv", TABLES["cache.csv"], pins)
        for name, data in (("paczki-powiatowe.csv", packages), ("arkusze.csv", rows(folder / "arkusze.csv"))):
            for entry in data:
                if entry["region"] == tile:
                    entry["status"] = "LOKALNIE"
            write_csv(folder / name, TABLES[name], data)
        path = REPO_ROOT / "Data/Regions" / tile / "sources.authored.json"
        if not path.exists():
            path.parent.mkdir(exist_ok=True)
            write_json(path, {"provenance": "authored_override (ADR 0209/0212), ingest Białegostoku",
                              "pins": {"nmt_year": nmt_year(tile)},
                              "reason": "Wspólny rocznik w planie wejść. Zestaw arkuszy wskazuje cache.csv.",
                              "verify": "Szwy z istniejącymi światami według raportu ingestu."})
        regional_inputs(REPO_ROOT, folder, write=True, tiles=(tile,))
        stage = PLAN.parent / "stage-tile.ps1"
        result = run("pwsh", "-NoProfile", "-Command",
                     f"& '{stage.as_posix()}' -Root . -Region {tile} -CheckOnly | ConvertTo-Json -Compress",
                     capture=True)
        check = json.loads(result)
        checks.append(check)
        write_csv(staged, tuple(check), checks)
        for path in (EVIDENCE / "WYNIKI.md", REPO_ROOT / "STATUS.md"):
            with path.open("a", encoding="utf-8") as stream:
                stream.write(f"\n- GOTOWE: {tile}. NMT {nmt_year(tile)}, {check['Files']} plików, "
                             f"{check['Bytes']} B, CheckOnly OK.\n")
                if path.name == "STATUS.md":
                    stream.write("  Następny krok: `C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/"
                                 "wgpy.cmd -u -m tools.worldgen.city_ingest receive`.\n")
        run("git", "add", "--", "STATUS.md", "Data/SourceManifests", f"Data/Regions/{tile}")
        run("git", "add", "-f", "--", *(str((folder / name).relative_to(REPO_ROOT)) for name in TABLES))
        run("git", "add", "-f", "--", *(str(path.relative_to(REPO_ROOT)) for path in (EVIDENCE / "WYNIKI.md", reports, staged)))
        run("git", "commit", "-m", f"wip(bialystok): GOTOWE {tile}")
        publish()
        print(f"GOTOWE: {tile}", flush=True)
    if blocked:
        raise ValueError(f"Nieodebrane maski: {blocked}")


def seam_sources(tile):
    manifest = load_manifest(f"wave-offline-nmt-{tile}")
    terrain_path = REPO_ROOT / "Data/Regions" / tile / "terrain.json"
    if terrain_path.exists():
        manifest = load_manifest(read_json(terrain_path)["source_manifest"])
    return manifest["files"] if manifest else []


def audit_seams():
    audits = read_json(EVIDENCE / "odbior.json")
    city = {region.id for region in city_tiles()}
    pairs = []
    borders = defaultdict(dict)
    for tile in sorted(city):
        for other, region in REGIONS.items():
            if other == tile or other in city and other < tile:
                continue
            edge = shapely.box(*REGIONS[tile].bbox).intersection(shapely.box(*region.bbox))
            if edge.geom_type != "LineString" or edge.is_empty:
                continue
            pairs.append((tile, other, edge.bounds))
            for side in (tile, other):
                borders[side][edge.bounds] = None
    years = {}
    verified = {}
    for tile, edges in borders.items():
        records = seam_sources(tile)
        if not records:
            continue
        region = REGIONS[tile]
        bounds = padded(region).bounds if tile in audits or gaps.policy(tile) else region.bbox

        def verify(record):
            path = record["local_path"]
            key = path, record["sha256"]
            if key not in verified:
                try:
                    verified[key] = cache_record(record)
                except ValueError:
                    verified[key] = None
            return verified[key]

        paths = [verify(record) for record in records]
        if None in paths:
            print(f"[szwy] {tile}: źródło niezweryfikowane", flush=True)
            continue
        print(f"[szwy] {tile}", flush=True)
        heights = mosaic_nodes(paths, bounds)
        fallback_id = authored_sources(tile).get("nmt_fallback_manifest") or source_pins(tile).get("nmt_fallback_manifest")
        if fallback_id:
            fallback = [verify(record) for record in load_manifest(fallback_id)["files"]]
            if None in fallback:
                continue
            fill_nmt_from_sheets(heights, bounds, fallback)
        spec = gaps.policy(tile)
        if spec:
            gaps.apply(heights, bounds, spec)
        if audits.get(tile, {}).get("nmt_singleton_fills"):
            repair_nmt(heights, bounds, {r["godlo"] for r in records}, lambda: shapely.STRtree([]))
        years[tile] = "+".join(sorted({str(r.get("akt_rok", "UNVERIFIED")) for r in records}))
        for x0, y0, x1, y1 in edges:
            x_start, x_stop = int(x0 - bounds[0]), int(x1 - bounds[0]) + 1
            y_start, y_stop = int(bounds[3] - y1), int(bounds[3] - y0) + 1
            edges[(x0, y0, x1, y1)] = heights[y_start:y_stop, x_start:x_stop].ravel().copy()
    output = []
    for tile, other, edge in pairs:
        left, right = borders[tile][edge], borders[other][edge]
        total = int(max(edge[2] - edge[0], edge[3] - edge[1])) + 1
        row = dict(region=tile, sasiad=other, wewnetrzny=other in city,
                   bbox_epsg2180=" ".join(str(int(v)) for v in edge),
                   nmt_region=years.get(tile, ""), nmt_sasiad=years.get(other, ""),
                   proby=total, porownane=0, rozne="", mediana_m="", p95_m="", maks_m="",
                   status="UNVERIFIED")
        if left is not None and right is not None:
            diff = np.abs(left - right)
            diff = diff[np.isfinite(diff)]
            if diff.size:
                different = int(np.count_nonzero(diff))
                row.update(porownane=int(diff.size), rozne=different,
                           mediana_m=round(float(np.median(diff)), 4),
                           p95_m=round(float(np.percentile(diff, 95)), 4),
                           maks_m=round(float(diff.max()), 4),
                           status="ROZNICA" if different else "ZGODNE" if diff.size == total else "UNVERIFIED")
        output.append(row)
    write_csv(EVIDENCE / "szwy-nmt.csv", tuple(output[0]), output)

if __name__ == "__main__":
    steps = {"index": index, "plan": plan, "receive": receive, "seams": audit_seams}
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("step", choices=steps)
    args = parser.parse_args()
    if args.step == "receive":
        if run("git", "branch", "--show-current", capture=True).strip() != "codex-bialystok-ingest-s25":
            raise ValueError("Uruchom odbiór w worktree codex-bialystok-ingest-s25")
        if not os.path.samefile(REPO_ROOT / "Data/raw/gugik", CACHE_ROOT / "Data/raw/gugik"):
            raise ValueError("Data/raw/gugik musi wskazywać wspólny cache")
        with lock(CACHE_ROOT / "artifacts/locks/gugik-city/queue.lock"):
            receive()
    else:
        steps[args.step]()
