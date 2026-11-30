"""Odtworzenie definicji etapu 6 z lokalnej syntezy, PRG i cache GUGiK."""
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


plan = root / "Data/Plans/d67-etap6"
regions = root / "Data/Regions"
source = root / "artifacts/codex-road-synthesis-s25/pomiary.json"
route = next(r for r in json.loads(source.read_text(encoding="utf8"))["routes"] if r["label"] == "DW670")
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

import numpy as np
nmpt_extents = []
for path in (root/"Data/raw/gugik").glob("gugik-nmpt-*/dsm_1m.npz"):
    with np.load(path) as dsm:
        nmpt_extents.append(box(*dsm["bbox"]))
nmpt_cover = union_all(nmpt_extents)

queue, seams, coverage, packages, sheet_rows, entries = [], [], [], [], [], []
from shapely import from_wkb
from shapely.ops import substring

fallback = {k: from_wkb(v) for k,v in json.loads(Path(__file__).with_name("granice.json").read_text()).items()}
def counties_for(bounds):
    try:
        return powiaty_for_bbox(bounds)
    except ValueError:
        area = box(*bounds)
        assert area.difference(union_all(list(fallback.values()))).area < 1
        return powiaty_for_bbox(bounds, fallback)

# Każdy punkt przecięcia z linią siatki dzieli oś na kolejne wizyty.
points = list(line.coords)
cuts = [0.]
distance = 0.
for a,b in zip(points,points[1:]):
    length = math.dist(a,b)
    for axis, offset in enumerate((776971,595199)):
        low, high = sorted((a[axis],b[axis]))
        for k in range(math.floor((low-offset)/2048)+1, math.floor((high-offset)/2048)+1):
            cuts.append(distance + length*(offset+2048*k-a[axis])/(b[axis]-a[axis]))
    distance += length
cuts.append(distance)
cuts = sorted(set(cuts))
occupied = {r.bbox[:2]:r.id for r in REGIONS.values() if not r.id.startswith("dw670-")}
visits = []
tiles = {}
new_ids = []
for start,end in zip(cuts,cuts[1:]):
    if end-start < 1e-6:
        continue
    p = line.interpolate((start+end)/2)
    i,j = math.floor((p.x-776971)/2048),math.floor((p.y-595199)/2048)
    x,y = 776971+i*2048,595199+j*2048
    if (i,j) not in tiles:
        rid = occupied.get((x,y))
        if rid is None:
            rid = f"dw670-{len(new_ids)+1:02}"
            new_ids.append(rid)
        tiles[i,j] = rid
    rid = tiles[i,j]
    if visits and visits[-1][0] == rid:
        visits[-1] = (rid,visits[-1][1],end)
    else:
        visits.append((rid,start,end))
ids = list(dict.fromkeys(r for r,_,_ in visits))
for prev,(rid,start,end) in zip(visits,visits[1:]):
    seams.append((prev[0],rid," ".join(f"{n:.6f}" for n in line.interpolate(start).coords[0])))
for (i,j),rid in tiles.items():
    if rid not in new_ids:
        continue
    x,y = 776971+i*2048,595199+j*2048
    area = box(x,y,x+2048,y+2048)
    idx = ids.index(rid)
    _,start,end = next(v for v in visits if v[0]==rid)
    part = substring(line,start,end)
    a,b = part.coords[0],part.coords[-1]
    counties = counties_for(area.bounds)
    origin = (x+1024,y+1024)
    far = counties_for(ring_bbox(origin))
    queue.append(("DW670",rid,"","","","etap6","",next(s[0] for s in seams if s[1]==rid),"czeka_na_dane"))
    coverage.append((rid," ".join(counties)," ".join(far),*(round(100*area.intersection(g).area/area.area,2) for g in (*covers.values(), nmpt_cover))))
    for county in far:
        for product in ("bdot10k","lod1-2024","lod2-2017"):
            files = package_files(product,county)
            packages.append((rid,county,"kafel i far_field" if county in counties else "far_field",product,
                             "LOKALNIE" if files and all(p.is_file() for p in files) else "DO_POZYSKANIA"))
    for code in sorted(sheets(area.buffer(32,join_style="mitre"))):
        for product in (*covers, "NMPT"):
            sheet_rows.append((rid,product,code,"LOKALNIE" if (product,code) in cache else ("SPRAWDZ_WCS" if product=="NMPT" else "DO_POZYSKANIA")))
    folder = regions / rid
    folder.mkdir(exist_ok=True)
    title = f"DW670 — Goniądz → okolice Suchowoli, odcinek {new_ids.index(rid)+1}"
    status = f"WORKING_ASSUMPTION (etap 6, ADR 0203, komórka ({i},{j}))"
    data = dict(template,id=rid,title=title,status=status,candidate="L_dw670_etap6",
                bbox=dict(zip(template["bbox"],(*area.bounds,2048,2048))),
                origin=dict(template["origin"],x=origin[0],y=origin[1]),teryt_powiat=counties[0],
                rebuild=[f"wgpy.cmd tools/worldgen/{tool}.py --region {rid}" for tool in ("ingest","build_region")])
    if counties[1:]:
        data["teryt_powiat_extra"] = list(counties[1:])
    (folder/"region.yaml").write_text(yaml.safe_dump(data,allow_unicode=True,sort_keys=False,width=160),encoding="utf8")
    write_json(folder/"route_endpoints.json",dict(description=title,provenance="authored_override; pomiary.json DW670, © OpenStreetMap contributors, ODbL 1.0",
               start_epsg2180=a,via_epsg2180=[part.interpolate(0.5,normalized=True).coords[0]],end_epsg2180=b,
               confidence="UNVERIFIED — przejazd zestawu po imporcie",
               **({"no_standalone_start": True, "no_standalone_start_note": "ADR 0231 — krótki odcinek, tylko streaming"} if part.length < 173 else {})))
    entries.append(f'    "{rid}": Region(\n        id="{rid}", title="{title}", candidate="L_dw670_etap6",\n'
                   f'        bbox={area.bounds}, origin={origin},\n        teryt_powiat="{counties[0]}", '
                   f'teryt_powiat_extra={counties[1:]!r},\n        status="{status}",\n    ),\n')

registry = root/"tools/worldgen/regions.py"
contents = registry.read_text(encoding="utf8")
marker = "    # DW670 etap 6\n"
end_marker = "    # Koniec DW670 etap 6\n"
block = marker + "".join(entries) + end_marker
if marker in contents:
    start = contents.index(marker)
    end = contents.index(end_marker,start) + len(end_marker)
    contents = contents[:start] + block + contents[end:]
else:
    contents = contents.replace("\n}\n\nTILE_SIZE_M","\n"+block+"}\n\nTILE_SIZE_M",1)
registry.write_text(contents,encoding="utf8")
write_json(root/"Data/build_regions.d67-etap6.json",dict(schema="truck-sim-pl/build-regions/1",
           note="Korytarz DW670 z dojazdem DK65 etapu 3; po imporcie i rejestracji scen.",regions=["d67-full",*ids[1:]]))
table("queue.csv","chain tile build_s total_s source_wave fala odsloniete_przy_plocie depends_on status",queue)
table("szwy.csv","z do przecięcia_EPSG2180",seams)
table("arkusze.csv","region produkt godło_1_5000 status",sheet_rows)
table("pokrycie.csv","region powiaty_kafel powiaty_far_field NMT_proc_bbox ORTO_proc_bbox NMPT_proc_bbox",coverage)
table("paczki-powiatowe.csv","region teryt zasięg paczka status",packages)

table("cache.csv","produkt lokalne_arkusze_w_planie brakujace_arkusze_w_planie do_sprawdzenia_WCS",[
    (p,*(len({code for _,product,code,s in sheet_rows if product==p and s==status})
          for status in ("LOKALNIE","DO_POZYSKANIA","SPRAWDZ_WCS"))) for p in ("NMT","ORTO","NMPT")])
print("Kafle, kolejno:", ids, "wizyty:", len(visits))


table("przejazd.csv","region od_m do_m start_E start_N via_E via_N koniec_E koniec_N",[
    (rid,round(start,3),round(end,3),*(round(v,5) for d in (start,(start+end)/2,end)
                                       for v in line.interpolate(d).coords[0]))
    for rid,start,end in visits])

neighbors = []
for (i,j),rid in tiles.items():
    if rid not in new_ids:
        continue
    for side,di,dj in (("W",-1,0),("E",1,0),("S",0,-1),("N",0,1)):
        other = occupied.get((776971+2048*(i+di),595199+2048*(j+dj)))
        if other:
            crosses = any({a,b}=={rid,other} for a,b,_ in seams)
            neighbors.append((rid,side,other,"TAK" if crosses else "NIE"))
table("styki.csv","region bok sasiad przejazd",neighbors)
