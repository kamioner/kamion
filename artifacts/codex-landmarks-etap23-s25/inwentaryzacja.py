"""Read-only local OSM audit against the two published planning axes."""
import csv
import json
from pathlib import Path

import osmium
import yaml
from pyproj import Transformer
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import nearest_points

OUT = Path(__file__).resolve().parent
PBF = Path("Data/raw/osm/podlaskie-261108.osm.pbf")
REPORTS = Path("artifacts")
to_grid = Transformer.from_crs(4326, 2180, always_xy=True).transform
to_geo = Transformer.from_crs(2180, 4326, always_xy=True).transform
r2 = json.loads((REPORTS / "codex-road-synthesis-s25/pomiary.json").read_text("utf8"))
dw = next(r["point_chain"] for r in r2["routes"] if r["label"] == "DW678")
with (REPORTS / "codex-road-dk65-north-s25/odcinki.csv").open(encoding="utf-8-sig", newline="") as stream:
    edges = [r for r in csv.DictReader(stream) if r["trasa"] == "DK65 północ"]
dk = [(float(edges[0]["E_od"]), float(edges[0]["N_od"]))] + [
    (float(r["E_do"]), float(r["N_do"])) for r in edges
]
axes = {2: LineString(dw), 3: LineString(dk)}
tiles = {}
for pattern in ("dw678-*", "dk65-grajewo-*", "monki", "bialystok-krywlany", "dw669-wiadukt"):
    for path in Path("Data/Regions").glob(f"{pattern}/region.yaml"):
        bounds = yaml.safe_load(path.read_text("utf8"))["bbox"]
        tiles[path.parent.name] = box(*(bounds[k] for k in ("xmin", "ymin", "xmax", "ymax")))

GONIADZ = Point(to_grid(22.735, 53.489))
MONKI = Point(to_grid(22.797, 53.406))
ROWS = []
FIELDS = ("name", "historic", "heritage", "tourism", "amenity", "man_made", "tower:type",
          "building", "bridge", "bridge:structure", "highway", "ref", "waterway",
          "railway", "place", "leisure", "landuse", "height")


def candidate(t):
    return (
        "historic" in t or "heritage" in t or "tourism" in t
        or t.get("amenity") in {"place_of_worship", "fire_station", "townhall", "school"}
        or t.get("man_made") in {"tower", "mast", "water_tower", "chimney", "silo", "bridge", "works", "cross", "water_works"}
        or t.get("building") in {"church", "chapel", "cathedral", "civic", "train_station", "water_tower"}
        or ("bridge" in t and t["bridge"] != "no")
        or t.get("railway") in {"station", "halt", "level_crossing"}
        or t.get("leisure") == "stadium"
        or t.get("place") in {"village", "hamlet", "town", "square"}
        or t.get("waterway") in {"river", "canal", "stream"} and "name" in t
    )


def public_tag(tags, key):
    if key == "name":
        public = ("historic" in tags or tags.get("amenity") in {
            "place_of_worship", "fire_station", "school", "townhall"
        } or "place" in tags or "waterway" in tags or "highway" in tags)
        if not public:
            return ""
    if key == "ref" and "highway" not in tags:
        return ""
    return tags.get(key, "")


def measure(ident, tags, geom):
    for stage, axis in axes.items():
        distance = geom.distance(axis)
        if distance > 850 and (stage == 2 or min(geom.distance(GONIADZ), geom.distance(MONKI)) > 1100):
            continue
        touch, target = nearest_points(axis, geom)
        anchor = geom.representative_point() if geom.geom_type == "Polygon" else geom.interpolate(0.5, normalized=True) if geom.geom_type == "LineString" else geom
        cp = list(to_geo(anchor.x, anchor.y))
        ROWS.append(dict(etap=stage, osm=ident, km=round(axis.project(touch) / 1000, 3),
                         odleglosc_m=round(distance, 1),
                         E=round(anchor.x, 1), N=round(anchor.y, 1),
                         lat=round(cp[1], 6), lon=round(cp[0], 6),
                         kafel=" ".join(name for name, tile in tiles.items() if tile.covers(anchor)),
                         **{key: public_tag(tags, key) for key in FIELDS}))


keys = ("historic", "heritage", "tourism", "amenity", "man_made", "building", "bridge",
        "railway", "place", "waterway", "leisure")
area_ids = set()
pending = []
for obj in (osmium.FileProcessor(PBF).with_locations().with_areas(osmium.filter.KeyFilter(*keys))
            .with_filter(osmium.filter.KeyFilter(*keys))):
    tags = dict(obj.tags)
    if not candidate(tags):
        continue
    if obj.is_node():
        if 22.35 <= obj.lon <= 23.20 and 52.90 <= obj.lat <= 53.69:
            measure(f"n{obj.id}", tags, Point(to_grid(obj.lon, obj.lat)))
    elif obj.is_area():
        ident = ("w" if obj.from_way() else "r") + str(obj.orig_id())
        for ring in obj.outer_rings():
            coords = [(n.lon, n.lat) for n in ring]
            if any(22.35 <= lon <= 23.20 and 52.90 <= lat <= 53.69 for lon, lat in coords):
                area_ids.add(ident)
                measure(ident, tags, Polygon([to_grid(*xy) for xy in coords]))
    elif obj.is_way():
        if any(n.location.valid() and 22.35 <= n.lon <= 23.20 and 52.90 <= n.lat <= 53.69 for n in obj.nodes):
            xy = [to_grid(n.lon, n.lat) for n in obj.nodes if n.location.valid()]
            if len(xy) >= 2:
                geom = Polygon(xy) if len(xy) >= 4 and xy[0] == xy[-1] and "highway" not in tags else LineString(xy)
                pending.append((f"w{obj.id}", tags, geom))
for ident, tags, geom in pending:
    if ident not in area_ids:
        measure(ident, tags, geom)

with (OUT / "osm-kandydaci.csv").open("w", encoding="utf-8-sig", newline="") as stream:
    writer = csv.DictWriter(stream, fieldnames=list(ROWS[0]))
    writer.writeheader()
    writer.writerows(sorted(ROWS, key=lambda row: (row["etap"], row["km"], row["odleglosc_m"], row["osm"])))
print({stage: {"os_m": round(axis.length, 2), "kandydaci": sum(r["etap"] == stage for r in ROWS)}
       for stage, axis in axes.items()})


