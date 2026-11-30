"""Lokalny pomiar czterech DW. Uruchamiać z katalogu worktree przez wgpy.cmd."""
import hashlib
import json
import re
from collections import defaultdict
from pathlib import Path

import networkx as nx
import osmium
import shapely as sh
import yaml
from pyproj import Transformer
from shapely.ops import polygonize

OUT = Path(__file__).resolve().parent
PBF = Path("Data/raw/osm/podlaskie-261108.osm.pbf")
REFS = {"669", "670", "676", "678"}
TRANSFORM = Transformer.from_crs(4326, 2180, always_xy=True).transform
INVERSE = Transformer.from_crs(2180, 4326, always_xy=True).transform
DRIVE = {"motorway", "trunk", "primary", "secondary", "tertiary",
         "motorway_link", "trunk_link", "primary_link", "secondary_link"}
OPEN = DRIVE | {"tertiary_link", "unclassified", "residential", "living_street", "service", "road"}


def refs(elem):
    return REFS.intersection(re.split(r"\s*;\s*", elem.tags.get("ref", "")))


def load_osm():
    nodes = set()
    relations = {}
    for rel in osmium.FileProcessor(PBF, osmium.osm.RELATION):
        t = dict(rel.tags)
        if t.get("boundary") == "administrative" and t.get("admin_level") in {"6", "7"}:
            code = t.get("teryt:terc", "")
            if len(code) == 4:
                relations[rel.id] = (code, t.get("name"), [m.ref for m in rel.members if m.type == "w"])
    borders = {w for _, _, ws in relations.values() for w in ws}
    for way in osmium.FileProcessor(PBF, osmium.osm.WAY):
        if refs(way) and "highway" in way.tags:
            nodes.update(n.ref for n in way.nodes)

    roads = defaultdict(list)
    features = {}
    connections = defaultdict(list)
    boundary_ways = {}
    places = []
    other = {}
    for obj in osmium.FileProcessor(PBF).with_locations():
        if obj.is_node():
            t = obj.tags
            if obj.id in nodes and len(t):
                features[obj.id] = dict(t)
            if t.get("place") in {"city", "town", "village", "hamlet", "suburb"} and t.get("name"):
                places.append((t["name"], t["place"], sh.Point(TRANSFORM(obj.lon, obj.lat))))
        elif obj.is_way():
            t = obj.tags
            rs = refs(obj) if "highway" in t else set()
            if any(n.ref in nodes for n in obj.nodes) and (t.get("highway") in OPEN or t.get("railway")):
                other[obj.id] = dict(t)
                for n in obj.nodes:
                    if n.ref in nodes:
                        connections[n.ref].append(obj.id)
            if not rs and obj.id not in borders:
                continue
            valid = [n for n in obj.nodes if n.location.valid()]
            xy = [TRANSFORM(n.lon, n.lat) for n in valid]
            if rs:
                assert len(valid) == len(obj.nodes) and len(xy) > 1, obj.id
                for ref in rs:
                    roads[ref].append(dict(id=obj.id, tags=dict(t), nodes=[n.ref for n in valid], xy=xy))
            if obj.id in borders and len(xy) > 1:
                boundary_ways[obj.id] = sh.LineString(xy)

    counties = {}
    for code, name, ids in relations.values():
        lines = [boundary_ways[w] for w in ids if w in boundary_ways]
        polygons = list(polygonize(sh.union_all(lines)))
        if polygons:
            counties[code] = (name, sh.union_all(polygons))
    return roads, features, connections, places, other, counties


def point(xy):
    return [round(c, 1) for c in xy]


def location(xy, places):
    match = min(places, key=lambda p: p[2].distance(sh.Point(xy)))
    return [*point(xy), match[0], round(match[2].distance(sh.Point(xy)))]


def summarize(ref, ways, features, connections, places, other, counties, tiles):
    graph = nx.Graph()
    for way in ways:
        for a, b, pa, pb in zip(way["nodes"], way["nodes"][1:], way["xy"], way["xy"][1:]):
            graph.add_node(a, xy=pa)
            graph.add_node(b, xy=pb)
            graph.add_edge(a, b, length=sh.LineString((pa, pb)).length)
    lines = [sh.LineString(w["xy"]) for w in ways]
    axis = sh.union_all(lines)
    footprint = sh.union_all(list(tiles.values()))
    selected_places = [[name, kind, *point(p.coords[0]), round(axis.distance(p))]
                       for name, kind, p in places if axis.distance(p) <= 650]
    selected_places.sort(key=lambda p: (p[2], p[3]))
    tags = ("highway", "surface", "lanes", "maxspeed", "maxspeed:forward", "maxspeed:backward")
    tagged_lengths = {tag: defaultdict(float) for tag in tags}
    events = {k: [] for k in ("bridge", "roundabout", "rail_crossing", "rail_overpass", "road_overpass",
                             "signals", "major_junction", "truck_limits")}
    own = {w["id"] for w in ways}
    for w, line in zip(ways, lines):
        for tag in tags:
            tagged_lengths[tag][w["tags"].get(tag, "(brak)")] += line.length
        t = w["tags"]
        center = line.interpolate(0.5, normalized=True).coords[0]
        item = [w["id"], location(center, places), round(line.length), t]
        if t.get("bridge") not in {None, "no"}:
            events["bridge"].append(item)
        if t.get("junction") in {"roundabout", "circular"}:
            events["roundabout"].append(item)
        if any(re.match(r"(max(weight|axleload|height|length|width)|hgv|goods|access|motor_vehicle)(:|$)", k) for k in t):
            events["truck_limits"].append(item)

    for node in graph.nodes:
        xy = graph.nodes[node]["xy"]
        t = features.get(node, {})
        if t.get("railway") == "level_crossing":
            events["rail_crossing"].append([node, location(xy, places), t])
        if t.get("highway") == "traffic_signals":
            events["signals"].append([node, location(xy, places), t])
        if any(re.match(r"(max(weight|axleload|height|length|width)|hgv|goods|access|motor_vehicle)(:|$)", k) for k in t):
            events["truck_limits"].append([node, location(xy, places), 0, t])
        junction = []
        for way_id in sorted(set(connections[node]) - own):
            temp = other[way_id]
            if temp.get("highway") in DRIVE and ("ref" in temp or "name" in temp):
                junction.append([way_id, {k: temp[k] for k in ("highway", "ref", "name") if k in temp}])
        if junction:
            events["major_junction"].append([node, location(xy, places), junction])

    components = []
    for ids in nx.connected_components(graph):
        sub = graph.subgraph(ids)
        ends = [[n, location(sub.nodes[n]["xy"], places)] for n in sub if sub.degree(n) == 1]
        components.append([round(sub.size(weight="length")), ends, len(ids)])
    components.sort(reverse=True)

    within = {rid: round(axis.intersection(tile).length) for rid, tile in tiles.items() if axis.intersection(tile).length > 1}
    seams = []
    for rid in within:
        crossing = axis.intersection(tiles[rid].boundary)
        for p in sh.get_parts(crossing):
            if p.geom_type == "Point":
                seams.append([rid, location(p.coords[0], places), not footprint.contains(p),
                              [w["id"] for w, line in zip(ways, lines) if line.distance(p) < 0.05]])
    gap = axis.distance(footprint)
    closest = []
    if gap > 0:
        for rid, tile in sorted(tiles.items(), key=lambda kv: axis.distance(kv[1]))[:3]:
            conn = sh.shortest_line(axis, tile)
            closest.append([rid, round(conn.length), *map(point, conn.coords)])
    return dict(
        length_m=round(axis.length), ways=ways, places=selected_places, components=components,
        tag_m={tag: {val: round(n) for val, n in by_value.items()} for tag, by_value in tagged_lengths.items()},
        events=events, existing_m=round(axis.intersection(footprint).length), tiles=within,
        seams=seams, closest=closest, counties={code: [name, round(axis.intersection(poly).length)]
                 for code, (name, poly) in counties.items() if axis.intersection(poly).length > 10},
    )


def main():
    tiles = {}
    for path in sorted(Path("Data/Regions").glob("*/region.yaml")):
        b = yaml.safe_load(path.read_text(encoding="utf-8"))["bbox"]
        tiles[path.parent.name] = sh.box(b["xmin"], b["ymin"], b["xmax"], b["ymax"])
    roads, *layers = load_osm()
    data = {ref: summarize(ref, [w for w in roads[ref] if w["tags"].get("highway") in OPEN], *layers, tiles)
            for ref in sorted(REFS)}
    data["tiles"] = {k: v.bounds for k, v in tiles.items()}
    data["pbf_sha256"] = hashlib.file_digest(PBF.open("rb"), "sha256").hexdigest()
    (OUT / "osm-pomiar.json").write_text(json.dumps(data, ensure_ascii=False, indent=1), encoding="utf-8")


if __name__ == "__main__":
    main()
