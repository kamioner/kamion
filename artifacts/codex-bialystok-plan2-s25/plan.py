"""Run from repository root with wgpy.cmd."""
import csv
import hashlib
import sys
from collections import defaultdict
from pathlib import Path

import osmium
import yaml
from shapely import LineString, box, from_wkb, transform, union_all
from shapely.geometry import shape
from pyproj import Transformer

out = Path(__file__).resolve().parent
first = out.with_name("codex-bialystok-plan-s25")
sys.path.insert(0, str(first))
from pokrycie import bbox, read_json

project = Transformer.from_crs(4326, 2180, always_xy=True).transform
prg = first / "prg-bialystok.geojson"
pbf = Path("Data/raw/osm/podlaskie-261108.osm.pbf")
for path in [prg, pbf]:
    with path.open("rb") as f:
        print(path.name, hashlib.file_digest(f, "sha256").hexdigest())
city = transform(shape(read_json(prg)["geometry"]), project, interleaved=False)
regions = {}
for path in sorted(Path("Data/Regions").glob("*/region.yaml")):
    d = yaml.safe_load(path.read_text(encoding="utf-8-sig"))
    assert d["crs"]["horizontal"].startswith("EPSG:2180") and d["id"] == path.parent.name
    regions[d["id"]] = box(*(d["bbox"][k] for k in ("xmin","ymin","xmax","ymax")))
gap = city.difference(union_all(list(regions.values())))
pending = {}
for row in csv.DictReader((first/"plan.csv").read_text(encoding="utf-8-sig").splitlines()):
    rid = row["region"]
    tile = box(*bbox(int(row["i"]), int(row["j"])))
    if rid in regions:
        assert tile.equals(regions[rid])
    else:
        pending[rid] = tile
assert gap.difference(union_all(list(pending.values()))).area == 0
print(len(regions), sum(city.intersection(t).area > 0 for t in regions.values()), city.area, gap.area)
for rid, tile in pending.items():
    print(rid, gap.intersection(tile).area)

areas = {}
roads = []
streets = defaultdict(lambda: defaultdict(float))
factory = osmium.geom.WKBFactory()
major = {"trunk","motorway","primary","secondary","tertiary"}
classes = major | {"unclassified","residential","living_street","service","road","pedestrian","track","busway"}
extent = box(769000,583000,787000,603000)
for obj in osmium.FileProcessor(pbf).with_areas(osmium.filter.KeyFilter("boundary","place")).with_filter(
        osmium.filter.KeyFilter("boundary","place","highway")):
    name = obj.tags.get("name")
    if obj.is_area() and name and (obj.tags.get("admin_level") in {"9","10","11"} or
                                    obj.tags.get("place") in {"suburb","quarter","neighbourhood"}):
        try:
            poly = transform(from_wkb(factory.create_multipolygon(obj)), project, interleaved=False)
        except RuntimeError:
            print("invalid area",obj.id,name)
            continue
        if poly.is_valid and poly.intersects(city):
            areas[name] = poly.intersection(city)
    kind = obj.tags.get("highway","").removesuffix("_link")
    if not obj.is_way() or kind not in classes or obj.tags.get("area") == "yes":
        continue
    pts = [(n.lon,n.lat) for n in obj.nodes if n.location.valid()]
    if len(pts)<2 or not any(22.9<x<23.4 and 52.96<y<53.26 for x,y in pts):
        continue
    line = LineString([project(*pt) for pt in pts])
    if not line.intersects(extent):
        continue
    roads.append((kind in major, line))
    if name and line.intersects(city):
        inside = line.intersection(city)
        if inside.length:
            streets[name]["city"] += inside.length
            for rid,tile in pending.items():
                streets[name][rid] += inside.intersection(tile).intersection(gap).length
print(len(roads),len(streets),len(areas),union_all(list(areas.values())).area)
for rid,tile in pending.items():
    print(rid, [n for n,p in areas.items() if p.intersection(tile).area],sum(v[rid]>0 for v in streets.values()))

