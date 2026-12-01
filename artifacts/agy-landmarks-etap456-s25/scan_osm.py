"""Fast OSM PBF landmark scan along stages 4 (DW676), 5 (DK8 N), and 6 (DW670)."""
import csv
import json
import time
from pathlib import Path

import osmium
import yaml
from pyproj import Transformer
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import nearest_points

t0 = time.time()
OUT = Path(__file__).resolve().parent
PBF = Path("Data/raw/osm/podlaskie-261108.osm.pbf")
REPORTS = Path("C:/Users/matma/Documents/Claude/kamion/artifacts")

to_grid = Transformer.from_crs(4326, 2180, always_xy=True).transform
to_geo = Transformer.from_crs(2180, 4326, always_xy=True).transform

# Load axes
d4 = json.loads((REPORTS / "codex-road-dw-local-s25/korytarze-pomiar.json").read_text("utf8"))
axis4 = LineString(d4["676_suprasl"]["xy"])

d5 = json.loads((REPORTS / "codex-road-dk8-north-s25/pomiar.json").read_text("utf8"))
k18_box = box(*[yaml.safe_load(Path("Data/Regions/dk8-korycin-18/region.yaml").read_text("utf8"))["bbox"][k] for k in ("xmin", "ymin", "xmax", "ymax")])
pts5 = d5["route_2180"]
clip_idx = 0
for i, pt in enumerate(pts5):
    if k18_box.covers(Point(pt)):
        clip_idx = i
axis5 = LineString(pts5[:clip_idx + 1])

d6 = json.loads((REPORTS / "codex-road-synthesis-s25/pomiary.json").read_text("utf8"))
dw670 = next(r for r in d6["routes"] if r["label"] == "DW670")
axis6 = LineString(dw670["point_chain"])

axes = {4: axis4, 5: axis5, 6: axis6}
print(f"Axis lengths (m): 4={axis4.length:.1f}, 5={axis5.length:.1f}, 6={axis6.length:.1f}", flush=True)

# Load tile bboxes
tiles = {}
for pattern in ("dw676-suprasl-*", "dk8-korycin-*", "dw670-*", "bialystok-wygoda", "monki", "dk65-grajewo-*"):
    for path in Path("Data/Regions").glob(f"{pattern}/region.yaml"):
        bounds = yaml.safe_load(path.read_text("utf8"))["bbox"]
        tiles[path.parent.name] = box(*(bounds[k] for k in ("xmin", "ymin", "xmax", "ymax")))

stage_tiles = {
    4: [n for n in tiles if n.startswith("dw676-suprasl-")],
    5: [n for n in tiles if n.startswith("dk8-korycin-")],
    6: [n for n in tiles if n.startswith("dw670-")],
}

TOWN_BUFFERS = {
    4: Point(to_grid(23.337, 53.211)).buffer(2000),   # Suprasl
    5: Point(to_grid(23.095, 53.409)).buffer(1500),   # Korycin
    6: Point(to_grid(22.735, 53.489)).buffer(1500),   # Goniadz
}
SUCHOWOLA_BUF = Point(to_grid(23.102, 53.577)).buffer(1800)

all_geoms = list(axes.values()) + list(TOWN_BUFFERS.values()) + [SUCHOWOLA_BUF]
minx = min(g.bounds[0] for g in all_geoms) - 1500
miny = min(g.bounds[1] for g in all_geoms) - 1500
maxx = max(g.bounds[2] for g in all_geoms) + 1500
maxy = max(g.bounds[3] for g in all_geoms) + 1500
w1, s1 = to_geo(minx, miny)
w2, s2 = to_geo(maxx, maxy)
LON_MIN, LAT_MIN, LON_MAX, LAT_MAX = min(w1, w2), min(s1, s2), max(w1, w2), max(s1, s2)

FIELDS = (
    "name", "historic", "heritage", "tourism", "amenity", "man_made", "tower:type",
    "building", "bridge", "bridge:structure", "highway", "ref", "waterway",
    "railway", "place", "leisure", "landuse", "religion", "denomination", "height", "building:levels"
)


def candidate(t):
    return (
        "historic" in t or "heritage" in t or "tourism" in t
        or t.get("amenity") in {"place_of_worship", "fire_station", "townhall", "school", "monastery"}
        or t.get("man_made") in {"tower", "mast", "water_tower", "chimney", "silo", "bridge", "works", "cross", "obelisk", "monument"}
        or t.get("building") in {"church", "chapel", "cathedral", "civic", "train_station", "water_tower", "monastery", "palace", "manor"}
        or ("bridge" in t and t["bridge"] != "no")
        or t.get("railway") in {"station", "halt", "level_crossing"}
        or t.get("leisure") in {"park", "stadium"}
        or t.get("place") in {"village", "town", "square"}
        or (t.get("waterway") in {"river", "canal"} and "name" in t)
    )


ROWS = []


def measure(ident, tags, geom):
    for stage, axis in axes.items():
        d_axis = geom.distance(axis)
        in_town = geom.intersects(TOWN_BUFFERS[stage]) or (stage == 6 and geom.intersects(SUCHOWOLA_BUF))
        in_tile = any(tiles[tn].intersects(geom) for tn in stage_tiles[stage])
        if d_axis > 1200 and not in_town and not in_tile:
            continue
        touch, _ = nearest_points(axis, geom)
        anchor = geom.representative_point() if geom.geom_type == "Polygon" else (
            geom.interpolate(0.5, normalized=True) if geom.geom_type == "LineString" else geom
        )
        cp = list(to_geo(anchor.x, anchor.y))
        hit_tiles = " ".join(sorted(name for name, tile in tiles.items() if tile.covers(anchor)))
        row = dict(
            etap=stage,
            osm=ident,
            geom_type=geom.geom_type,
            len_or_perim=round(geom.length, 1),
            area_m2=round(geom.area, 1) if geom.geom_type == "Polygon" else "",
            km=round(axis.project(touch) / 1000, 3),
            odleglosc_m=round(d_axis, 1),
            E=round(anchor.x, 1),
            N=round(anchor.y, 1),
            lat=round(cp[1], 6),
            lon=round(cp[0], 6),
            kafel=hit_tiles,
        )
        for key in FIELDS:
            row[key] = tags.get(key, "")
        ROWS.append(row)


keys = (
    "historic", "heritage", "tourism", "amenity", "man_made", "building",
    "bridge", "railway", "place", "waterway", "leisure"
)

for obj in (
    osmium.FileProcessor(PBF)
    .with_locations()
    .with_filter(osmium.filter.KeyFilter(*keys))
):
    tags = dict(obj.tags)
    if not candidate(tags):
        continue
    if obj.is_node():
        loc = obj.location
        if loc.valid() and LON_MIN <= loc.lon <= LON_MAX and LAT_MIN <= loc.lat <= LAT_MAX:
            measure(f"n{obj.id}", tags, Point(to_grid(loc.lon, loc.lat)))
    elif obj.is_way():
        hit = False
        for nd in obj.nodes:
            loc = nd.location
            if loc.valid() and LON_MIN <= loc.lon <= LON_MAX and LAT_MIN <= loc.lat <= LAT_MAX:
                hit = True
                break
        if not hit:
            continue
        xy = [to_grid(nd.lon, nd.lat) for nd in obj.nodes if nd.location.valid()]
        if len(xy) >= 2:
            is_closed = len(xy) >= 4 and xy[0] == xy[-1] and "highway" not in tags and "waterway" not in tags and "railway" not in tags
            geom = Polygon(xy) if is_closed else LineString(xy)
            measure(f"w{obj.id}", tags, geom)

out_csv = OUT / "osm-kandydaci-etap456.csv"
if ROWS:
    with out_csv.open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(ROWS[0]))
        writer.writeheader()
        writer.writerows(sorted(ROWS, key=lambda r: (r["etap"], r["odleglosc_m"], r["km"], r["osm"])))

print(f"Found {len(ROWS)} rows in {time.time() - t0:.2f}s -> {out_csv}", flush=True)
for st in (4, 5, 6):
    sub = [r for r in ROWS if r["etap"] == st]
    print(f"  Etap {st}: {len(sub)} candidates", flush=True)
