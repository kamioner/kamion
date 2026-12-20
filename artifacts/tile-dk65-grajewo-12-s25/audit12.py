import json
import pickle
import sys
from collections import Counter

import shapely
from shapely.geometry import box
from pyproj import Transformer

sys.path.insert(0, "tools/worldgen")

BBOX = (736011, 632063, 738059, 634111)  # EPSG:2180
tile = box(*BBOX)

raw = pickle.loads(open("Data/raw/derived/bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl", "rb").read())
tr = Transformer.from_crs("EPSG:2180", "EPSG:4326", always_xy=True)
xs, ys = tr.transform([BBOX[0], BBOX[2], BBOX[0], BBOX[2]], [BBOX[1], BBOX[1], BBOX[3], BBOX[3]])
tile_ll = box(min(xs), min(ys), max(xs), max(ys))

print("pickle keys:", sorted(raw.keys()))
roads = [r for r in raw["roads"] if r["geometry"].intersects(tile_ll)]
print("OSM roads intersecting tile:", len(roads))
print("by highway:", Counter(r.get("highway") for r in roads))
print("by ref:", Counter(r.get("ref") for r in roads if r.get("ref")))
dk65 = [r for r in roads if r.get("ref") and "65" in str(r.get("ref"))]
print("DK65 ways:", [(r["osm_id"], r.get("ref"), r.get("highway"), r.get("lanes"), r.get("maxspeed"), r.get("maxaxleload")) for r in dk65])
for w in (58807380, 23356619):
    hit = [r for r in roads if r["osm_id"] == w]
    print("way", w, "present:", bool(hit), (hit[0].get("ref"), hit[0].get("highway"), hit[0].get("name")) if hit else "")

print("== HGV/zakazy/bridge/construction/rail on tile roads ==")
for r in roads:
    keys = {k: v for k, v in r.items() if k in (
        "maxweight", "maxheight", "hgv", "goods", "maxaxleload", "bridge", "tunnel",
        "construction", "maxspeed", "lanes", "oneway", "ref", "highway", "name", "railway"
    ) and v not in (None, "")}
    flags = [k for k in ("maxweight", "maxheight", "hgv", "goods", "maxaxleload", "bridge", "construction", "railway") if k in keys]
    print("  w%d" % r["osm_id"], r.get("highway"), r.get("ref"), r.get("name"),
          "lanes=", r.get("lanes"), "bridge=", r.get("bridge"), "maxaxleload=", r.get("maxaxleload"),
          "hgv=", r.get("hgv"), "maxweight=", r.get("maxweight"), "maxheight=", r.get("maxheight"),
          "construction=", r.get("construction"), "maxspeed=", r.get("maxspeed"), "flags=", flags)

if "railways" in raw:
    rails = [r for r in raw["railways"] if r["geometry"].intersects(tile_ll)]
    print("OSM railways intersecting tile:", len(rails), [(r.get("osm_id"), r.get("railway"), r.get("name")) for r in rails[:20]])
elif "rail" in raw:
    rails = [r for r in raw["rail"] if r["geometry"].intersects(tile_ll)]
    print("OSM rail intersecting tile:", len(rails))
else:
    print("no railways/rail layer in pickle")

bld = [r for r in raw["buildings"] if r["geometry"].intersects(tile_ll)]
print("OSM buildings in tile:", len(bld))
lu = [r for r in raw.get("landuse", []) if r["geometry"].intersects(tile_ll)]
print("OSM landuse in tile:", Counter(r.get("landuse") for r in lu))

g = json.load(open("Data/Regions/dk65-grajewo-12/roads.graph.json"))
print("graph nodes:", len(g["nodes"]), "edges:", len(g["edges"]))
for n in g["nodes"]:
    print(" node", n["id"], n["x"], n["y"], "boundary=", n.get("boundary"), "degree=", n.get("degree"), "z=", n.get("z_terrain"))
for e in g["edges"]:
    a = e.get("attrs", {})
    hi = {k: (a[k].get("v") if isinstance(a[k], dict) else a[k]) for k in a}
    print(" edge", e["id"], "way", e.get("osm_way"), "len", e.get("length_m"), hi)

t = json.load(open("Data/Regions/dk65-grajewo-12/terrain.json"))
print("terrain missing", t.get("missing_samples"), "stats", t.get("stats_m"), "manifest", t.get("source_manifest"))
o = json.load(open("Data/Regions/dk65-grajewo-12/ortho.json"))
print("ortho missing", o.get("source_mask"), "size", o.get("size_px"), "manifest", o.get("source_manifest"))
b = json.load(open("Data/Regions/dk65-grajewo-12/buildings.geojson"))
print("buildings.geojson features:", len(b.get("features", [])))
for f in b.get("features", []):
    p = f["properties"]
    print("  bld", f["id"], p.get("function"), p.get("height_m"), p.get("footprint_source"), p.get("height_source"))
