"""Read the pinned OSM extract and retain geometry for the offline DK19 audit."""

import json
from pathlib import Path

import osmium

OUT = Path(__file__).resolve().parent
PBF = Path("Data/raw/osm/podlaskie-261108.osm.pbf")
SOUTH, NORTH, WEST, EAST = 52.735, 53.135, 23.04, 23.38
WAY_KEYS = {
    "highway", "ref", "name", "construction", "proposed", "junction", "oneway",
    "surface", "lanes", "lanes:forward", "lanes:backward", "lanes:both_ways",
    "maxspeed", "maxspeed:forward", "maxspeed:backward", "maxspeed:type",
    "source:maxspeed", "maxspeed:hgv", "maxspeed:conditional", "maxspeed:hgv:conditional",
    "hgv", "hgv:conditional", "maxweight", "maxaxleload", "maxheight", "maxwidth",
    "bridge", "bridge:name", "tunnel", "layer", "railway", "usage", "waterway", "building",
    "landuse", "natural", "amenity", "man_made", "historic", "aeroway",
}
NODE_KEYS = {
    "place", "highway", "railway", "crossing", "crossing:barrier", "crossing:light",
    "name", "ref", "amenity", "historic", "traffic_sign", "hgv", "maxheight",
    "maxweight", "maxspeed", "man_made",
}


def relevant(coords):
    return (
        min(p[0] for p in coords) <= EAST and max(p[0] for p in coords) >= WEST
        and min(p[1] for p in coords) <= NORTH and max(p[1] for p in coords) >= SOUTH
    )


def main():
    ways, nodes, relations = {}, {}, {}
    for obj in osmium.FileProcessor(PBF).with_locations():
        tags = obj.tags
        if obj.is_node():
            xy = [obj.lon, obj.lat]
            if relevant([xy]) and any(tags.get(k) for k in NODE_KEYS - {"name", "ref"}):
                keep = {k: v for k, v in tags if k in NODE_KEYS}
                if "place" not in keep:
                    keep.pop("name", None)
                nodes[obj.id] = [xy, keep]
        elif obj.is_way():
            if not all(n.location.valid() for n in obj.nodes):
                continue
            coords = [(n.lon, n.lat) for n in obj.nodes]
            if not coords or not relevant(coords):
                continue
            keep = {k: v for k, v in tags if k in WAY_KEYS}
            if not ({"highway", "railway", "waterway"} & keep.keys()):
                keep.pop("name", None)
            ways[obj.id] = [[n.ref for n in obj.nodes], coords, keep]
        elif (
            tags.get("route") == "road" and tags.get("ref") in {"19", "S19"}
            or tags.get("boundary") == "administrative" and tags.get("admin_level") in {"6", "7"}
        ):
            relations[obj.id] = [
                {k: v for k, v in tags if k in {"ref", "name", "teryt:terc", "admin_level", "route"}},
                [[m.type, m.ref, m.role] for m in obj.members],
            ]
    (OUT / "osm_work.json").write_text(
        json.dumps({"ways": ways, "nodes": nodes, "relations": relations}, ensure_ascii=False),
        encoding="utf-8",
    )
    print(f"ways={len(ways)} nodes={len(nodes)} relations={len(relations)}")


if __name__ == "__main__":
    main()
