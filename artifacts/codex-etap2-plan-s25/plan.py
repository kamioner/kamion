"""Odtworzenie definicji etapu 2 z lokalnej syntezy, PRG i cache GUGiK."""
import csv
import json
import math
import re
import sys
from pathlib import Path

import rasterio
import yaml
from pyproj import Transformer
from shapely import box, union_all
from shapely.geometry import LineString
from shapely.ops import transform

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root / "tools/worldgen"))
from powiaty import powiaty_for_bbox, package_files, ring_bbox
from regions import REGIONS


plan = root / "Data/Plans/d67-etap2"
regions = root / "Data/Regions"
source = root / "artifacts/codex-road-synthesis-s25/pomiary.json"
route = next(r for r in json.loads(source.read_text(encoding="utf8"))["routes"] if r["label"] == "DW678")
line = LineString(route["point_chain"])
template = yaml.safe_load((regions / "dw669-bacieczki/region.yaml").read_text(encoding="utf8"))
geo = Transformer.from_crs(2180, 4326, always_xy=True).transform
metric = Transformer.from_crs(4326, 2180, always_xy=True).transform


def write_json(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf8")


def table(name, header, rows):
    with (plan / name).open("w", newline="", encoding="utf8") as out:
        writer = csv.writer(out, lineterminator="\n")
        writer.writerow(header.split())
        writer.writerows(rows)


def sheets(area):
    # Podział międzynarodowy: 1:100 000, następnie cztery ćwiartowania.
    west, south, east, north = transform(geo, area).bounds
    for col in range(math.floor(west*32), math.ceil(east*32)):
        for row in range(math.floor(south*48), math.ceil(north*48)):
            lon, lat = col/32, row/48
            footprint = transform(metric, box(lon, lat, lon+1/32, lat+1/48))
            if not area.intersects(footprint):
                continue
            c, r = col % 192, 191 - row % 192
            code = f"{chr(65+row//192)}-{31+col//192}-{1+(r//16)*12+c//16}"
            for bit, alphabet in ((3,"ABCD"),(2,"abcd"),(1,"1234"),(0,"1234")):
                quadrant = 2*((r >> bit) & 1) + ((c >> bit) & 1)
                code += "-" + alphabet[quadrant]
            yield code


cache = {}
covers = {}
for product, suffix in (("NMT","*.asc"),("ORTO","*.tif")):
    rectangles = []
    for folder in (root / "Data/raw/gugik").glob(f"gugik-{product.lower()}-*"):
        for path in folder.rglob(suffix):
            with rasterio.open(path) as ds:
                if ds.crs and ds.crs.to_epsg() not in (2180,9651):
                    from rasterio.warp import transform_bounds
                    bounds = transform_bounds(ds.crs, "EPSG:2180", *ds.bounds)
                else:
                    bounds = ds.bounds
            rectangles.append(box(*bounds))
            match = re.search(r"[A-Z]-\d+-\d+-[A-D]-[a-d]-[1-4]-[1-4]", path.name)
            if match:
                cache[product, match[0]] = True
    covers[product] = union_all(rectangles)

queue, seams, coverage, packages, sheet_rows, entries = [], [], [], [], [], []
ids = ["bialystok-krywlany","dw669-wiadukt"]
for idx, cell in enumerate(route["cells"]):
    i, j = cell["ij"]
    x, y = 776971+i*2048, 595199+j*2048
    area = box(x,y,x+2048,y+2048)
    part = line.intersection(area)
    assert part.geom_type == "LineString"
    a, b = list(part.coords)[0], list(part.coords)[-1]
    if idx >= 2:
        ids.append(f"dw678-{idx-1:02}")
    rid = ids[idx]
    if idx:
        seams.append((ids[idx-1],rid," ".join(f"{n:.6f}" for n in a)))
        assert math.dist(previous_end,a) < 0.00001
    previous_end = b
    if idx < 2:
        continue
    collisions = [r.id for r in REGIONS.values() if r.id != rid and box(*r.bbox).intersection(area).area > 0]
    if collisions:
        raise ValueError(f"{rid} nakłada się na {collisions}")
    counties = powiaty_for_bbox(area.bounds)
    origin = (x+1024,y+1024)
    far = powiaty_for_bbox(ring_bbox(origin))
    queue.append(("DW678",rid,"","","","etap2","",ids[idx-1],"czeka_na_dane"))
    coverage.append((rid," ".join(counties)," ".join(far),*(round(100*area.intersection(g).area/area.area,2) for g in covers.values())))
    for county in far:
        for product in ("bdot10k","lod1-2024","lod2-2017"):
            files = package_files(product,county)
            packages.append((rid,county,"kafel i far_field" if county in counties else "far_field",product,
                             "LOKALNIE" if files and all(p.is_file() for p in files) else "DO_POZYSKANIA"))
    for code in sorted(sheets(area.buffer(32,join_style="mitre"))):
        for product in covers:
            sheet_rows.append((rid,product,code,"LOKALNIE" if (product,code) in cache else "DO_POZYSKANIA"))
    folder = regions / rid
    folder.mkdir(exist_ok=True)
    title = f"DW678 — Krywlany → Łupianka Stara, odcinek {idx-1}"
    status = f"WORKING_ASSUMPTION (etap 2, ADR 0203, komórka ({i},{j}))"
    data = dict(template,id=rid,title=title,status=status,candidate="L_dw678_etap2",
                bbox=dict(zip(template["bbox"],(*area.bounds,2048,2048))),
                origin=dict(template["origin"],x=origin[0],y=origin[1]),teryt_powiat=counties[0],
                rebuild=[s.replace(template["id"],rid) for s in template["rebuild"]])
    if counties[1:]:
        data["teryt_powiat_extra"] = list(counties[1:])
    (folder/"region.yaml").write_text(yaml.safe_dump(data,allow_unicode=True,sort_keys=False,width=160),encoding="utf8")
    write_json(folder/"route_endpoints.json",dict(provenance="authored_override; pomiary.json DW678, © OpenStreetMap contributors, ODbL 1.0",
               start_epsg2180=a,via_epsg2180=[part.interpolate(0.5,normalized=True).coords[0]],end_epsg2180=b,
               confidence="UNVERIFIED — przejazd zestawu po imporcie"))
    entries.append(f'    "{rid}": Region(\n        id="{rid}", title="{title}", candidate="L_dw678_etap2",\n'
                   f'        bbox={area.bounds}, origin={origin},\n        teryt_powiat="{counties[0]}", '
                   f'teryt_powiat_extra={counties[1:]!r},\n        status="{status}",\n    ),\n')

registry = root/"tools/worldgen/regions.py"
contents = registry.read_text(encoding="utf8")
marker = "    # DW678 etap 2\n"
end_marker = "    # Koniec DW678 etap 2\n"
block = marker + "".join(entries) + end_marker
if marker in contents:
    start = contents.index(marker)
    end = contents.index(end_marker,start) + len(end_marker)
    contents = contents[:start] + block + contents[end:]
else:
    contents = contents.replace("\n}\n\nTILE_SIZE_M","\n"+block+"}\n\nTILE_SIZE_M",1)
registry.write_text(contents,encoding="utf8")
write_json(root/"Data/build_regions.d67-etap2.json",dict(schema="truck-sim-pl/build-regions/1",
           note="Korytarz DW678 z wymaganym kaflem etapu 1; po imporcie i rejestracji scen.",regions=["d67-full",*ids[1:]]))
table("queue.csv","chain tile build_s total_s source_wave fala odsloniete_przy_plocie depends_on status",queue)
table("szwy.csv","z do przecięcia_EPSG2180",seams)
table("arkusze.csv","region produkt godło_1_5000 status",sheet_rows)
table("pokrycie.csv","region powiaty_kafel powiaty_far_field NMT_proc_bbox ORTO_proc_bbox",coverage)
table("paczki-powiatowe.csv","region teryt zasięg paczka status",packages)
