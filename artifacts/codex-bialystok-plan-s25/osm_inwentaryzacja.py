"""Read-only OSM inventory of major roads and potential industrial destinations."""
import hashlib
import json
from pathlib import Path

import osmium
from pyproj import Transformer
from shapely import LineString, Point, Polygon, box, get_parts

from pokrycie import OUT, audit, read_json

PBF = Path("Data/raw/osm/podlaskie-261108.osm.pbf")
MAJOR = {"motorway", "trunk", "primary", "secondary", "tertiary"}
project = Transformer.from_crs(4326, 2180, always_xy=True).transform


def main():
    _, _, _, missing = audit()
    inventory = read_json(OUT / "pokrycie.json")
    definition_only = set(inventory["definition_only_city"])
    missing += [cell for cell in inventory["cells"] if definition_only.intersection(cell["existing"])]
    tiles = [box(*cell["bbox"]) for cell in missing]
    bounds = box(769000, 584000, 786000, 602000)
    roads = [[] for tile in tiles]
    support_ways = [[] for tile in tiles]
    sites = [[] for tile in tiles]
    places = [[] for tile in tiles]
    for obj in osmium.FileProcessor(PBF).with_locations().with_filter(
        osmium.filter.KeyFilter("highway", "landuse", "place")
    ):
        tags = obj.tags
        if obj.is_node():
            if tags.get("place") in {"suburb", "quarter", "neighbourhood", "village", "hamlet"} and tags.get("name"):
                pt = Point(project(obj.lon, obj.lat))
                for i, tile in enumerate(tiles):
                    if tile.covers(pt):
                        places[i].append(tags["name"])
            continue
        if not obj.is_way():
            continue
        road = tags.get("highway", "").removesuffix("_link") in MAJOR
        minor = tags.get("highway") in {"unclassified", "residential", "living_street", "service"}
        site = tags.get("landuse") in {"industrial", "railway"} and obj.is_closed()
        if not (road or minor or site):
            continue
        nodes = [(n.lon, n.lat) for n in obj.nodes if n.location.valid()]
        if len(nodes) < (4 if site else 2):
            continue
        if not any(22.9 < lon < 23.4 and 52.96 < lat < 53.26 for lon, lat in nodes):
            continue
        xy = [project(*node) for node in nodes]
        geom = Polygon(xy).buffer(0) if site else LineString(xy)
        if not geom.intersects(bounds):
            continue
        for i, tile in enumerate(tiles):
            if not geom.intersects(tile):
                continue
            clipped = geom.intersection(tile)
            if site and clipped.area > 2000:
                sites[i].append({"way": obj.id, "landuse": tags["landuse"],
                                 "m2": round(clipped.area),
                                 "point": list(clipped.representative_point().coords[0])})
            elif minor and clipped.length > 0:
                support_ways[i].append({"way": obj.id, "class": tags["highway"], "name": tags.get("name"),
                                        "metres": round(clipped.length)})
            elif road and clipped.length > 0:
                seam = geom.intersection(tile.boundary)
                points = [list(p.coords[0]) for p in get_parts(seam) if p.geom_type == "Point"]
                roads[i].append({"way": obj.id, "class": tags["highway"], "name": tags.get("name"),
                                 "ref": tags.get("ref"), "metres": round(clipped.length),
                                 "seams": [[round(x, 2), round(y, 2)] for x, y in points]})
    for i, cell in enumerate(missing):
        cell["places"] = sorted(set(places[i]))
        cell["roads"] = roads[i]
        cell["minor_way_count"] = len(support_ways[i])
        cell["longest_minor_ways"] = sorted(support_ways[i], key=lambda row: -row["metres"])[:5]
        cell["landuse"] = sorted(sites[i], key=lambda s: -s["m2"])
    sha = hashlib.file_digest(PBF.open("rb"), "sha256").hexdigest()
    result = {"source": str(PBF), "sha256": sha, "cells": missing}
    (OUT / "osm-inwentaryzacja.json").write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
