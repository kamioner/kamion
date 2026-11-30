"""Read-only OSM survey. Run from the worktree root with wgpy.cmd."""
import argparse
import json
from pathlib import Path

import osmium
from pyproj import Transformer
from shapely.geometry import LineString

OUT = Path(__file__).resolve().parent
PBF = Path("Data/raw/podlaskie-261108.osm.pbf")
if not PBF.is_file():
    PBF = Path("Data/raw/osm") / PBF.name
PROJ = Transformer.from_crs(4326, 2180, always_xy=True)
BOUNDS = (22.08, 52.88, 22.91, 53.29)


def around(lon, lat):
    w, s, e, n = BOUNDS
    return w <= lon <= e and s <= lat <= n


class Extract(osmium.SimpleHandler):
    def __init__(self):
        super().__init__()
        self.nodes = []
        self.ways = []
        self.counties = {}

    def node(self, node):
        tags = node.tags
        useful = (
            tags.get("place") or tags.get("highway") in {"motorway_junction", "milestone"}
            or tags.get("railway") in {"level_crossing", "crossing"}
            or tags.get("amenity") in {"parking", "fuel"}
            or tags.get("boundary") == "administrative"
        )
        if useful and node.location.valid() and around(node.lon, node.lat):
            self.nodes.append((node.id, PROJ.transform(node.lon, node.lat), dict(tags)))

    def relation(self, relation):
        if relation.tags.get("boundary") == "administrative" and relation.tags.get("admin_level") == "6":
            self.counties[relation.id] = (
                dict(relation.tags),
                [m.ref for m in relation.members if m.type == "w" and m.role == "outer"],
            )

    def way(self, way):
        tags = way.tags
        if not any(tags.get(k) for k in (
            "highway", "railway", "waterway", "bridge", "tunnel", "building", "landuse",
            "natural", "boundary", "amenity", "man_made", "leisure",
        )):
            return
        coords = [(n.lon, n.lat) for n in way.nodes if n.location.valid()]
        if len(coords) < 2 or not any(around(*xy) for xy in coords):
            return
        x, y = PROJ.transform(*zip(*coords))
        self.ways.append((way.id, list(zip(x, y)), dict(tags)))


def extract():
    handler = Extract()
    with osmium.io.Reader(str(PBF)) as reader:
        header = reader.header()
        print(PBF, PBF.stat().st_size, header.box(), header.get("osmosis_replication_timestamp"))
    handler.apply_file(str(PBF), locations=True, idx="flex_mem")
    return {"nodes": handler.nodes, "ways": handler.ways, "counties": handler.counties}


def inventory(data):
    for row in sorted(data["nodes"], key=lambda row: -row[1][0]):
        ident, (x, y), tags = row
        if tags.get("highway") == "motorway_junction" and 717000 < x < 751000 and 565000 < y < 595000:
            print(ident, round(x), round(y), tags)
    for ident, coords, tags in data["ways"]:
        name = tags.get("name", "")
        if "MOP" in name or (tags.get("ref") == "S8" and tags.get("highway") != "motorway"):
            line = LineString(coords)
            x, y = line.centroid.coords[0]
            if 717000 < x < 751000 and 565000 < y < 595000:
                print("WAY", ident, round(x), round(y), tags)


class CountyWays(osmium.SimpleHandler):
    def __init__(self, members):
        super().__init__()
        self.members = members
        self.ways = []

    def way(self, way):
        if way.id not in self.members:
            return
        coords = [(n.lon, n.lat) for n in way.nodes]
        x, y = PROJ.transform(*zip(*coords))
        self.ways.append((way.id, list(zip(x, y)), {}))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument("--inventory", action="store_true")
    mode.add_argument("--boundaries", action="store_true")
    args = parser.parse_args()
    cache = OUT / "osm-cache.json"
    if args.inventory:
        data = extract()
        inventory(data)
        cache.write_text(json.dumps(data, ensure_ascii=False), encoding="utf-8")
    else:
        data = json.loads(cache.read_text(encoding="utf-8"))
        members = {i for tags, ids in data["counties"].values()
                   if tags.get("teryt:terc") in {"2002", "2013", "2014"} for i in ids}
        handler = CountyWays(members)
        handler.apply_file(str(PBF), locations=True, idx="flex_mem")
        assert len(handler.ways) == len(members), (len(handler.ways), len(members))
        (OUT / "county-cache.json").write_text(json.dumps(handler.ways), encoding="utf-8")
        print(f"OSM: {len(handler.ways)} sposobów przebiegu granic powiatów")
