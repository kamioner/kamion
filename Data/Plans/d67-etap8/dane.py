"""Pobiera wejścia GUGiK etapu 8 do wspólnego raw/gugik i przypina ich SHA-256."""
import argparse
import json
import shutil
import subprocess
import sys
import zipfile
from collections import defaultdict
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime, timezone
from pathlib import Path
from urllib.parse import urlsplit

import shapely
from shapely.geometry import Polygon, box

from plan import OUT, PLAN, ROOT, write_csv, write_json

from tools.worldgen import powiaty

sys.path.insert(0, str(ROOT / "tools/worldgen"))
import gugik_index as index
from ingest import sheet_files
from sources import sha256_of

sys.path.insert(0, str(PLAN.with_name("d67-etap7-propozycje")))
from metadane import PACKAGES, get, session

MANIFESTS = ROOT / "Data/SourceManifests"
RAW = ROOT / "Data/raw/gugik"
PRG_AOI = (714000, 571000, 740000, 598000)
KINDS = {"BDOT10k": "bdot10k", "LoD1": "lod1-2024", "LoD2": "lod2-2017"}
MARGIN = 32


def manifest(ident):
    return json.loads((MANIFESTS / f"{ident}.json").read_text(encoding="utf-8"))


def prg():
    x0, y0, x1, y1 = PRG_AOI
    response = get(session(), powiaty.WFS, {
        "SERVICE": "WFS", "VERSION": "2.0.0", "REQUEST": "GetFeature",
        "TYPENAMES": powiaty.LAYER, "SRSNAME": "EPSG:2180",
        "BBOX": f"{y0},{x0},{y1},{x1},urn:ogc:def:crs:EPSG::2180",
    })
    import hashlib
    area = box(*PRG_AOI)
    features = []
    for row in sorted(powiaty.parse_gml(response.content), key=lambda r: r["teryt"]):
        geom = shapely.make_valid(row["geometry"]).intersection(area)
        if geom.area:
            features.append({"type": "Feature", "properties": {"teryt": row["teryt"], "name": row["name"]},
                             "geometry": shapely.geometry.mapping(shapely.set_precision(geom, 0.1))})
    assert features, "Brak granic w odpowiedzi PRG"
    name = "powiaty_prg_s8"
    path = ROOT / f"Data/Admin/{name}.geojson"
    doc = {"type": "FeatureCollection", "crs": {"type": "name", "properties": {"name": "urn:ogc:def:crs:EPSG::2180"}},
           "aoi_epsg2180": PRG_AOI, "features": features}
    path.write_text(json.dumps(doc, ensure_ascii=False, separators=(",", ":")) + "\n",
                    encoding="utf-8", newline="\n")
    template = manifest("gugik-prg-powiaty")
    ident = "gugik-prg-powiaty-s8"
    template.update(id=ident, name="GUGiK PRG — zachodni wycinek S8", aoi_epsg2180=PRG_AOI,
                    request=response.url, processing="clip to AOI; precision 0.1 m",
                    response_sha256=hashlib.sha256(response.content).hexdigest(),
                    files=[dict(local_path=path.relative_to(ROOT).as_posix(), sha256=sha256_of(path),
                                downloaded_utc=datetime.now(timezone.utc).isoformat())],
                    powiaty={f["properties"]["teryt"]: f["properties"]["name"] for f in features})
    write_json(MANIFESTS / f"{ident}.json", template)


def sheet_jobs(tiles, product):
    areas = {t["id"]: box(*t["bbox"]).buffer(MARGIN, join_style=2) for t in tiles}
    remains = areas.copy()
    endpoint, layer, years = index.INDEX_SERVICES[product]
    names = set()
    jobs = []
    coverage = defaultdict(list)
    for year in (2025, 2026, *range(2024, min(years)-1, -1)):
        if not any(a.area > 0.05 for a in remains.values()):
            break
        xml = OUT / f"{product}-{year}.xml"
        if not xml.exists():
            xml.write_bytes(index.get_feature(index._session(), endpoint, layer.format(year=year),
                                              shapely.union_all(list(areas.values())).bounds))
        hits = index.parse_features(product, layer.format(year=year), xml.read_bytes())
        print(product, year, len(hits), flush=True)
        for hit in sorted(hits, key=lambda h: (h.date or "", h.attrs.get("dt_pzgik", ""), h.url or ""), reverse=True):
            a = hit.attrs
            if (not hit.ring or not hit.url or not a.get("godlo") or a["godlo"] in names
                    or a.get("uklad_xy") != "PL-1992"):
                continue
            if product == "NMT":
                if (a.get("char_przestrz"), a.get("uklad_h"), a.get("format")) != (
                        "1.00 m", "PL-EVRF2007-NH", "ARC/INFO ASCII GRID"):
                    continue
            elif (a.get("piksel"), a.get("kolor")) != ("0.25", "RGB"):
                continue
            shape = shapely.make_valid(Polygon(hit.ring))
            users = [tile for tile, area in areas.items() if area.intersection(shape).area > 0.05]
            if not any(remains[tile].intersection(shape).area > 0.05 for tile in users):
                continue
            for tile in users:
                coverage[tile].append(a["godlo"])
                remains[tile] = remains[tile].difference(shape)
            names.add(a["godlo"])
            ident = f"gugik-nmt-{year}-d67-etap8" if product == "NMT" else f"gugik-orto-{year}-rgb-0p25-d67-etap8"
            jobs.append((ident, sheet_files([a])[0]))
    gaps = {tile: round(area.area, 3) for tile, area in remains.items() if area.area > 0.05}
    if gaps:
        raise ValueError(f"{product}: braki obwiedni arkuszy [m²] {gaps}")
    return jobs, dict(coverage)


def county_jobs(packages):
    jobs = []
    for code in sorted({county for _, county, _, _ in packages}):
        for kind in KINDS.values():
            ident = f"gugik-{kind}-{code}"
            path = MANIFESTS / f"{ident}.json"
            if path.exists():
                source = manifest(ident)
                jobs += [(ident, dict(f, name=Path(f["local_path"]).name)) for f in source["files"]]
                continue
            import re
            aoi, county = powiaty.load(powiaty.BOUNDARIES.with_name("powiaty_prg_s8.geojson"))
            x, y = county[code].representative_point().coords[0]
            key = next(k for k, v in KINDS.items() if v == kind)
            endpoint, layer, suffix = PACKAGES[key]
            result = get(session(), f"{index.WSS}/{endpoint}", {
                "SERVICE": "WMS", "VERSION": "1.3.0", "REQUEST": "GetFeatureInfo",
                "LAYERS": layer, "QUERY_LAYERS": layer, "CRS": "EPSG:2180",
                "BBOX": f"{y-100},{x-100},{y+100},{x+100}", "WIDTH": 101, "HEIGHT": 101,
                "I": 50, "J": 50, "INFO_FORMAT": "text/html", "FORMAT": "image/png",
            })
            links = re.findall(r'https://opendata\.geoportal\.gov\.pl/[^"<>\s]+\.zip', result.text)
            url = next(u for u in links if u.endswith(suffix.format(teryt=code)))
            jobs.append((ident, dict(url=url, name=urlsplit(url).path.rsplit("/", 1)[-1])))
    return jobs


def asset_index():
    tiles = json.loads((OUT / "geometria.json").read_text(encoding="utf-8"))["tiles"][1:]
    packages = []
    for t in tiles:
        a, b, c, d = t["bbox"]
        core = powiaty.powiaty_for_bbox(t["bbox"])
        ring = powiaty.powiaty_for_bbox(powiaty.ring_bbox(((a+c)/2, (b+d)/2)))
        packages += [(t["id"], code, "kafel i far_field" if code in core else "far_field", kind)
                     for code in ring for kind in KINDS.values()]
    with ThreadPoolExecutor(2) as pool:
        products = dict(zip(("NMT", "ORTO"), pool.map(lambda p: sheet_jobs(tiles, p), ("NMT", "ORTO"))))
    jobs = [job for files, _ in products.values() for job in files] + county_jobs(packages)
    write_json(OUT / "pobranie.json", dict(jobs=jobs, packages=packages,
                                         coverage={p: c for p, (_, c) in products.items()}))


def download(job, existing):
    ident, record = job
    url = record["url"]
    target_url = urlsplit(url)
    if target_url.scheme != "https" or target_url.netloc != "opendata.geoportal.gov.pl":
        raise ValueError(url)
    record = dict(record)
    name = record.pop("name")
    cached = existing.get(url)
    if cached:
        path = ROOT / cached["local_path"]
    else:
        folder = ident if "-d67-etap8" in ident else ident.removeprefix("gugik-")
        path = RAW / folder / name
        path.parent.mkdir(exist_ok=True)
        if not path.exists():
            part = OUT / (name + ".part")
            subprocess.run(["curl.exe", "-fsS", "--connect-timeout", "20", "--speed-limit", "1024",
                            "--speed-time", "60", "--retry", "4", "--retry-all-errors",
                            "-C", "-", "-o", str(part), url], check=True)
            if path.suffix == ".zip":
                with zipfile.ZipFile(part) as archive:
                    if not archive.infolist() or archive.testzip() is not None:
                        raise ValueError(f"Uszkodzona paczka: {url}")
            # Plik częściowy i cache znajdują się na tym samym woluminie.
            import os
            os.link(part, path)
            part.unlink()
    size = path.stat().st_size
    digest = sha256_of(path)
    if cached and (size, digest) != (cached["size_bytes"], cached["sha256"]):
        raise ValueError(f"Niezgodny cache: {path}")
    if not size:
        raise ValueError(f"Pusty plik: {path}")
    print(ident, name, size, "cache" if cached else "fala26", flush=True)
    record.update(local_path=path.relative_to(ROOT).as_posix(), size_bytes=size, sha256=digest,
                  downloaded_utc=datetime.fromtimestamp(path.stat().st_mtime, timezone.utc).isoformat())
    return ident, record


def acquire():
    doc = json.loads((OUT / "pobranie.json").read_text(encoding="utf-8"))
    existing = {}
    for path in sorted(MANIFESTS.glob("gugik-*.json")):
        for record in json.loads(path.read_text(encoding="utf-8")).get("files", []):
            if {"url", "local_path", "size_bytes", "sha256"} <= record.keys() and (ROOT / record["local_path"]).is_file():
                existing[record["url"]] = record
    if shutil.disk_usage(RAW).free < 10 * 1024**3:
        raise ValueError("Mniej niż 10 GiB wolnego miejsca (WORKING_VALUE) w cache")
    with ThreadPoolExecutor(3) as pool:
        received = list(pool.map(lambda job: download(job, existing), doc["jobs"]))
    grouped = defaultdict(list)
    for ident, record in received:
        grouped[ident].append(record)
    for ident, files in grouped.items():
        dest = MANIFESTS / f"{ident}.json"
        if "-d67-etap8" not in ident and dest.exists():
            continue
        if "-d67-etap8" not in ident:
            template = manifest(ident[:-4] + "2002")
            region = "powiat " + ident[-4:]
        else:
            template = manifest("gugik-nmt-2025-s8-05" if "-nmt-" in ident else
                                "gugik-orto-2024-rgb-0p25-s8-05")
            region = "d67-etap8"
        for key in ("extent", "accuracy", "source_survey", "downloaded_utc"):
            template.pop(key, None)
        template.update(id=ident, name=ident, region=region, used_by=["Data/Plans/d67-etap8"], files=files)
        write_json(dest, template)
    write_csv("cache.csv", ("manifest", "godlo", "local_path", "sha256", "size_bytes"),
              [(i, f.get("godlo", ""), f["local_path"], f["sha256"], f["size_bytes"])
               for i in sorted(grouped) for f in grouped[i]])
    write_csv("arkusze.csv", ("region", "produkt", "godło_1_5000", "status"),
              [(t, p, sheet, "LOKALNIE") for p, coverage in doc["coverage"].items()
               for t, sheets in coverage.items() for sheet in sorted(set(sheets))])
    write_csv("paczki-powiatowe.csv", ("region", "teryt", "zasięg", "paczka", "status"),
              [(*r, "LOKALNIE") for r in doc["packages"]])


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("step", choices=("prg", "index", "download"))
    step = parser.parse_args().step
    {"prg": prg, "index": asset_index, "download": acquire}[step]()
