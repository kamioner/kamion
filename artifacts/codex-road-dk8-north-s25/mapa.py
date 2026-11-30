"""Ponowny rysunek mapy i kontrola powiatów z wybranych obiektów lokalnego PBF."""

import json
from types import SimpleNamespace

import networkx as nx
import osmium
from shapely.geometry import LineString

from analiza import draw, grid
from pomiar import OUT, PBF, PROJECT, read_route

path = OUT / "pomiar.json"
result = json.loads(path.read_text(encoding="utf-8"))
ids = {s["way"] for s in result["segments"]}
context = {s["way"] for section in ("crossings", "side_roads") for s in result[section]
           if s["tags"].get("waterway") or s["tags"].get("highway") in ("primary", "secondary")}
county_members = {}
county_names = {"powiat białostocki", "powiat moniecki", "powiat sokólski", "powiat augustowski"}
for relation in osmium.FileProcessor(PBF, osmium.osm.RELATION).with_filter(osmium.filter.TagFilter(("boundary", "administrative"))):
    if relation.tags.get("name") in county_names:
        county_members[relation.id] = (dict(relation.tags), {m.ref for m in relation.members if m.type == "w" and m.role == "outer"})
        print(relation.id, relation.tags.get("name"), relation.tags.get("admin_level"), len(county_members[relation.id][1]), flush=True)
boundary_ids = set().union(*(members for _, members in county_members.values()))
data = SimpleNamespace(ways={})
selected = ids | context | boundary_ids
for way in osmium.FileProcessor(PBF, osmium.osm.NODE | osmium.osm.WAY).with_locations("flex_mem").with_filter(osmium.filter.EntityFilter(osmium.osm.WAY)).with_filter(osmium.filter.IdFilter(selected)):
    if len(way.nodes) < 2 or not all(n.location.valid() for n in way.nodes):
        continue
    data.ways[way.id] = ([n.ref for n in way.nodes],
                        LineString(zip(*PROJECT.transform(*zip(*((n.lon, n.lat) for n in way.nodes))))), dict(way.tags))
graph, bounds = read_route(SimpleNamespace(ways={wid: data.ways[wid] for wid in ids}))
route = LineString([graph.nodes[n]["xy"] for n in nx.shortest_path(graph, "seam", result["finish_node"], weight="length")])
assert abs(route.length - result["length_m"]) < 0.001
result["counties"] = []
for rid, (tags, members) in county_members.items():
    for wid in members.intersection(data.ways):
        hit = route.intersection(data.ways[wid][1])
        for point in hit.geoms if hasattr(hit, "geoms") else [hit]:
            if not point.is_empty:
                result["counties"].append({"relation": rid, "way": wid, "m": route.project(point.representative_point()), "tags": tags})
result["counties"].sort(key=lambda row: row["m"])
result["route_2180"] = list(route.coords)
for row in result["nearby_points"]:
    tags = row["tags"]
    if "brand" in tags or "operator" in tags or tags.get("amenity") in {"fast_food", "restaurant", "parcel_locker", "fuel"}:
        for key in list(tags):
            if key.startswith(("brand", "operator", "name", "contact", "addr")) or key in {"website", "mobile", "description", "ref"}:
                del tags[key]
path.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
draw(route, grid(route, bounds)[0], result, data)
