"""Measure four draft corridors from the pinned OSM PBF without touching world caches."""
from __future__ import annotations

import csv
import hashlib
import json
import math
import pickle
import sys
from collections import defaultdict
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import Patch, Rectangle
import networkx as nx
import osmium
from pyproj import Transformer
from shapely.geometry import LineString, Point, box

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "tools/worldgen"))
import regions

PLAN = Path(__file__).resolve().parent
OUT = ROOT / "artifacts/codex-roads-etap7-s25"
PBF = ROOT / "Data/raw/osm/podlaskie-261108.osm.pbf"
SHA = "0ff26cd42f175a5711c69b6d3087a9dcd3bb93367eda16809c75a11ce6c3869d"
FWD = Transformer.from_crs(4326, 2180, always_xy=True)
INV = Transformer.from_crs(2180, 4326, always_xy=True)
X, Y = regions.REGIONS["bialystok-industrial-c"].bbox[:2]
T = regions.TILE_SIZE_M
ROAD_CLASSES = {"motorway", "trunk", "primary", "secondary", "tertiary",
                "unclassified", "residential", "service"}
LIMITS = ("hgv", "maxweight", "maxgvweightrating", "maxaxleload", "maxheight",
          "maxlength", "maxwidth", "access", "motor_vehicle", "vehicle")
COLORS = {"S19": "#006e61", "S8": "#8e5700", "DK19N": "#225499", "DK19S": "#a02244"}
ROUTES = {
    # Points are WGS84 lon/lat and snap only to the route reference or named connector.
    "S19": ("S19", [(22.985, 53.161, "S8"), (22.995, 53.192, "S19"),
                    (22.994, 53.235, "65")]),
    "S8": ("S8", [(22.735, 53.139, "S8"), (22.267, 52.991, "S8")]),
    "DK19N": ("19", [(23.170, 53.215, "19"), (23.503, 53.397, "19")]),
    "DK19S": ("19|S19|66", [(23.176, 53.105, "Jacka Kuronia"), (23.208, 53.109, "Jacka Kuronia"),
                     (23.326, 53.015, "19"), (23.232, 52.891, "19"), (23.20065, 52.87588, "S19"),
                     (23.14494, 52.75636, "66")]),
}


def has_ref(tags, ref):
    return bool(set(ref.split("|")) & {part.strip() for part in tags.get("ref", "").split(";")})


def limits(tags):
    return {key: value for key, value in tags.items()
            if key.split(":")[0] in LIMITS and not key.endswith(":source")}


def load():
    ways, nodes, context = {}, {}, {}
    keys = ("highway", "waterway", "railway", "traffic_sign", "barrier", "place", *LIMITS)
    for item in osmium.FileProcessor(str(PBF)).with_locations().with_filter(osmium.filter.KeyFilter(*keys)):
        if item.is_node():
            if not len(item.tags) or not (22.18 <= item.lon <= 23.62 and 52.72 <= item.lat <= 53.48):
                continue
            attrs = limits(dict(item.tags))
            for key in ("railway", "traffic_sign", "barrier", "name", "place"):
                if key in item.tags:
                    attrs[key] = item.tags[key]
            if attrs.keys() - {"name"}:
                nodes[item.id] = (item.lon, item.lat, attrs)
            continue
        if not item.is_way():
            continue
        h = item.tags.get("highway", "").removesuffix("_link")
        water = item.tags.get("waterway") in {"river", "stream", "canal", "drain"}
        rail = item.tags.get("railway") == "rail"
        if h not in ROAD_CLASSES and not (water or rail):
            continue
        try:
            raw = [(n.ref, n.lon, n.lat) for n in item.nodes]
        except osmium.InvalidLocationError:
            continue
        if len(raw) < 2 or not any(22.18 <= lon <= 23.62 and 52.72 <= lat <= 53.48
                                   for _, lon, lat in raw):
            continue
        ids = [n for n, _, _ in raw]
        points = [FWD.transform(lon, lat) for _, lon, lat in raw]
        if h in ROAD_CLASSES:
            ways[item.id] = (dict(item.tags), ids, points)
        if water or rail:
            context[item.id] = (dict(item.tags), LineString(points))
    return ways, nodes, context


def graph(ways, ref, heavy):
    g = nx.DiGraph()
    for wid, (tags, ids, points) in ways.items():
        restriction = limits(tags)
        if heavy and (any(restriction.get(key) in {"no", "private", "destination", "delivery"}
                          for key in ("hgv", "access", "motor_vehicle", "vehicle"))
                      or any(restriction.get(key, "").replace(".", "", 1).isdigit()
                             and float(restriction[key]) < 40
                             for key in ("maxweight", "maxweight:physical", "maxweight:hgv",
                                         "maxgvweightrating:hgv"))):
            continue
        one = tags.get("oneway")
        implied = tags.get("junction") in {"roundabout", "circular"} or tags["highway"] == "motorway"
        is_oneway = one in {"yes", "1", "true"} or (one is None and implied)
        preferred = has_ref(tags, ref) or any(label in tags.get("name", "")
                                               for label in ("Jacka Kuronia", "Dywizjonu 303",
                                                             "Konstantego Ciołkowskiego"))
        price = 1 if preferred else (2 if tags["highway"].endswith("_link") else 5)
        for node, point in zip(ids, points):
            g.add_node(node, xy=point)
        for a, b, pa, pb in zip(ids, ids[1:], points, points[1:]):
            distance = math.dist(pa, pb)
            if one != "-1":
                g.add_edge(a, b, way=wid, length=distance, cost=distance * price)
            if not is_oneway:
                g.add_edge(b, a, way=wid, length=distance, cost=distance * price)
    return g


def trace(ways, ref, pins, heavy=True, reverse=False):
    g = graph(ways, ref, heavy)
    stops = []
    offsets = {}
    for lon, lat, match in pins:
        pos = FWD.transform(lon, lat)
        eligible = {node for tags, ids, _ in ways.values()
                    if has_ref(tags, match) or match in tags.get("name", "") for node in ids}
        snap = min(eligible & g.nodes, key=lambda node: math.dist(pos, g.nodes[node]["xy"]))
        # Permit a nearby node on either carriageway when matching a planning pin.
        opposite = sorted(eligible & g.nodes,
                          key=lambda node: (math.dist(pos, g.nodes[node]["xy"]), node))
        stops.append([node for node in opposite[:10]
                      if math.dist(g.nodes[snap]["xy"], g.nodes[node]["xy"]) < 110])
        offsets.update({node: math.dist(pos, g.nodes[node]['xy']) for node in stops[-1]})
    if reverse:
        stops.reverse()
    # Joint directed path across all waypoint groups. Endpoint offsets penalize drift.
    choices = {node: (offsets[node], []) for node in stops[0]}
    for group in stops[1:]:
        options = {}
        for start, (cost, prefix) in choices.items():
            for end in group:
                try:
                    segment = nx.astar_path(g, start, end, weight="cost", heuristic=lambda a, b:
                                            math.dist(g.nodes[a]["xy"], g.nodes[b]["xy"]))
                except nx.NetworkXNoPath:
                    continue
                total = cost + offsets[end] + nx.path_weight(g, segment, weight="cost")
                if end not in options or total < options[end][0]:
                    options[end] = (total, prefix + segment[:-1])
        choices = options
    end = min(choices, key=lambda node: choices[node][0])
    path = choices[end][1] + [end]
    points = [g.nodes[node]["xy"] for node in path]
    rows = []
    station = 0.0
    for a, b, pa, pb in zip(path, path[1:], points, points[1:]):
        edge = g[a][b]
        if not rows or rows[-1]["way"] != edge["way"]:
            tags = ways[edge["way"]][0]
            rows.append(dict(way=edge["way"], start=station, end=station, points=[pa],
                             tags={k: tags[k] for k in ("ref", "name", "highway", "oneway",
                                                          "lanes", "bridge", "layer", "junction")
                                   if k in tags}, limits=limits(tags)))
        station += edge["length"]
        rows[-1]["end"] = station
        rows[-1]["points"].append(pb)
    return path, LineString(points), rows


def cell(x, y):
    return math.floor((x-X)/T), math.floor((y-Y)/T)


def bounds(i, j):
    return X+i*T, Y+j*T, X+(i+1)*T, Y+(j+1)*T


def grid(line):
    """Split each directed segment at exact grid crossings and retain repeated visits."""
    visits = []
    station = 0.0
    for (x, y), (xx, yy) in zip(line.coords, list(line.coords)[1:]):
        distance = math.hypot(xx-x, yy-y)
        if not distance:
            continue
        start, end = cell(x, y), cell(xx, yy)
        cuts = {0.0, 1.0}
        for axis, (p, q, origin) in enumerate(((x, xx, X), (y, yy, Y))):
            if p != q:
                for k in range(min(start[axis], end[axis])+1, max(start[axis], end[axis])+1):
                    t = (origin+k*T-p)/(q-p)
                    if 0 < t < 1:
                        cuts.add(t)
        split = sorted(cuts)
        for a, b in zip(split, split[1:]):
            middle = (a+b)/2
            tile = cell(x+middle*(xx-x), y+middle*(yy-y))
            endpoint = (xx, yy) if b == 1 else (x+b*(xx-x), y+b*(yy-y))
            if not visits or visits[-1]["ij"] != tile:
                visits.append(dict(ij=tile, start=station+a*distance, enter=(x+a*(xx-x), y+a*(yy-y)),
                                   tangent=(xx-x, yy-y)))
            visits[-1].update(end=station+b*distance, exit=endpoint)
        station += distance
    return visits


def existing_tiles():
    catalog = json.loads((ROOT / "game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json")
                         .read_text(encoding="utf-8"))
    sets = catalog["sets"]
    baseline = set(next(entry["regions"] for entry in sets if entry["name"] == "d67-full"))
    phases = {name: 0 for name in baseline}
    for stage in range(1, 7):
        with (ROOT / f"Data/Plans/d67-etap{stage}/queue.csv").open(encoding="utf-8-sig") as file:
            for row in csv.DictReader(file):
                phases.setdefault(row["tile"], stage)
    tiles = {}
    for name, region in regions.REGIONS.items():
        ij = cell(*region.origin)
        if tuple(region.bbox) == bounds(*ij):
            tiles.setdefault(ij, []).append((name, phases.get(name)))
    return tiles


def evaluate(ways, nodes, context, tiles, ref, pins, code):
    path, line, rows = trace(ways, ref, pins)
    back_path, back, back_rows = trace(ways, ref, pins, reverse=True)
    visits, back_visits = grid(line), grid(back)
    all_cells = {v["ij"] for v in visits + back_visits}
    reused = [dict(ij=ij, regions=tiles[ij]) for ij in sorted(all_cells & tiles.keys())]
    new = [ij for ij in dict.fromkeys(v["ij"] for v in visits + back_visits)
           if not any(stage is not None for _, stage in tiles.get(ij, []))]
    seams = []
    for visits_dir, line_dir, rows_dir, direction in (
            (visits, line, rows, "tam"), (back_visits, back, back_rows, "powrot")):
        for previous, following in zip(visits_dir, visits_dir[1:]):
            at = following["start"]
            pos = following["enter"]
            i, j = following["ij"]
            axis = 0 if previous["ij"][0] != i else 1
            vec = following["tangent"]
            angle = math.degrees(math.atan2(abs(vec[1-axis]), abs(vec[axis])))
            corner = min(Point(pos).distance(Point(x, y))
                         for x in bounds(i, j)[::2] for y in bounds(i, j)[1::2])
            bridge = [row["way"] for row in rows_dir if row["tags"].get("bridge", "no") != "no"
                      and row["start"] <= at <= row["end"]]
            lanes = [(row["way"], row["tags"].get("lanes"), row["tags"].get("junction"))
                     for row in rows_dir if row["start"] <= at+50 and row["end"] >= at-50]
            vertices = [math.dist(pos, pt) for pt in line_dir.coords]
            seams.append(dict(direction=direction, before=previous["ij"], after=following["ij"],
                              xy=pos, m=at, angle=angle, corner=corner, bridge=bridge,
                              lanes=lanes, vertex=min(vertices)))
    structures = []
    for row in rows:
        if row["tags"].get("bridge", "no") != "no":
            geom = LineString(row["points"])
            features = [dict(way=wid, name=tags.get("name"), kind=tags.get("waterway") or "rail")
                        for wid, (tags, feature) in context.items() if geom.intersects(feature)]
            structures.append(dict(way=row["way"], m=row["start"], length=row["end"]-row["start"],
                                   features=features, limits=row["limits"]))
    restrictions = [(node, nodes[node][2]) for node in dict.fromkeys(path+back_path) if node in nodes
                    and (limits(nodes[node][2]) or {"railway", "traffic_sign", "barrier"} & nodes[node][2].keys())]
    return dict(code=code, km=line.length/1000, back_km=back.length/1000, visits=visits, back_visits=back_visits,
                rows=rows, back_rows=back_rows, new=new, reused=reused, seams=seams,
                structures=structures, node_tags=restrictions)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    assert hashlib.file_digest(PBF.open("rb"), "sha256").hexdigest() == SHA
    print("Reading PBF", flush=True)
    local_dump = OUT / "scratch-osm.pkl"
    if local_dump.exists():
        ways, nodes, context = pickle.loads(local_dump.read_bytes())
    else:
        ways, nodes, context = load()
        local_dump.write_bytes(pickle.dumps((ways, nodes, context)))
    tiles = existing_tiles()
    routes = {}
    for code, (ref, pins) in ROUTES.items():
        print(f"Tracing {code}", flush=True)
        routes[code] = evaluate(ways, nodes, context, tiles, ref, pins, code)
    old = [dict(way=wid, name=tags.get("name"), xy=points,
                limits=limits(tags), ref=tags.get("ref")) for wid, (tags, _, points) in ways.items()
           if any(part in tags.get("name", "") for part in ("Suchowolca", "Dojlidy Fabryczne", "Nowowarszawska"))
           and tags.get("hgv") == "no"]
    (OUT / "osm-pomiar.json").write_text(json.dumps(dict(routes=routes, old_dk19=old),
                                                       indent=2, ensure_ascii=False), encoding="utf-8")
    for code, result in routes.items():
        print(code, round(result["km"], 2), round(result["back_km"], 2), len(result["new"]),
              result["reused"], flush=True)
        for row in result["rows"]:
            tags = row["tags"]
            print(row["way"], round(row["start"]), tags.get("ref"), tags.get("name"),
                  tuple(round(x, 5) for x in INV.transform(*row["points"][0])), row["limits"])


if __name__ == "__main__":
    main()
