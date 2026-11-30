"""Measure DK19 and the two continuations using local OSM and the existing tile grid."""

import csv
import json
import math
import sys
from collections import Counter, defaultdict
from itertools import groupby
from pathlib import Path

import networkx as nx
import yaml
from pyproj import Transformer
from shapely import LineString, Point, Polygon, STRtree, box
from shapely.ops import substring

OUT = Path(__file__).resolve().parent
CRS = Transformer.from_crs(4326, 2180, always_xy=True)
GRID_X, GRID_Y, CELL = 776971, 595199, 2048
SEAM_Y = 589055
DOJLIDY_EAST = 781067
BIELSK_END = 1874900230  # North entry to Rondo ks. Jerzego Popiełuszki
CHRABOLY_EAST = 12176011716
MOTOR_IN = 9493038525
MOTOR_EXIT_RAMP = 13100428102
MOTOR = {"motorway", "motorway_link"}
MAJOR = MOTOR | {"trunk", "trunk_link", "primary", "secondary", "tertiary"}
ROADS = MAJOR | {"primary_link", "secondary_link", "tertiary_link", "unclassified",
                 "residential", "living_street", "service", "road"}
ANCHORS = {
    "Dojlidy Górne", "Kuriany", "Białostoczek", "Protasy", "Łubniki", "Zwierki",
    "Zabłudów", "Ryboły", "Wojszki", "Ploski", "Chraboły", "Haćki",
    "Proniewicze", "Bielsk Podlaski", "Podczasy", "Pawły",
}


def route_graph(ways, allowed):
    graph = nx.DiGraph()
    for wid, (ids, coords, tags) in ways.items():
        if not allowed(wid, tags):
            continue
        oneway = tags.get("oneway", "yes" if tags.get("junction") == "roundabout" else "no")
        for (a, p), (b, q) in zip(zip(ids, coords), zip(ids[1:], coords[1:])):
            length = math.dist(p, q)
            if oneway != "-1":
                graph.add_edge(a, b, m=length, data=(wid, True, p, q, length))
            if oneway not in {"yes", "1", "true"}:
                graph.add_edge(b, a, m=length, data=(wid, False, q, p, length))
    return graph


def path_edges(graph, *pins):
    route = []
    for start, end in zip(pins, pins[1:]):
        p = nx.shortest_path(graph, start, end, weight="m")
        route.extend((a, b, *graph[a][b]["data"]) for a, b in zip(p, p[1:]))
    return route


def as_line(edges):
    return LineString([edges[0][4], *(edge[5] for edge in edges)])


def segments(edges, ways, begin=0.0, station=0.0, end_station=math.inf):
    run = station - begin
    rows = []
    for (wid, forward), group in groupby(edges, key=lambda e: (e[2], e[3])):
        edges_for_way = list(group)
        end = run + sum(edge[6] for edge in edges_for_way)
        if end > station and run < end_station:
            a = ways[wid][2]
            suffix = "forward" if forward else "backward"
            rows.append({
                "from_m": round(max(run, station), 2), "to_m": round(min(end, end_station), 2),
                "way": wid, "forward": forward,
                "speed_along": a.get("maxspeed:" + suffix, a.get("maxspeed", "")),
                "nodes": [edges_for_way[0][0], *(edge[1] for edge in edges_for_way)],
                "tags": a,
            })
        run = end
    return rows


def measure_tiles(lines, existing, buildings):
    xmin, ymin, xmax, ymax = lines.bounds
    results = []
    for i in range(math.floor((xmin - GRID_X) / CELL), math.floor((xmax - GRID_X) / CELL) + 1):
        for j in range(math.floor((ymin - GRID_Y) / CELL), math.floor((ymax - GRID_Y) / CELL) + 1):
            x, y = GRID_X + i * CELL, GRID_Y + j * CELL
            shape = box(x, y, x + CELL, y + CELL)
            lengths = {name: round(line.intersection(shape).length, 2) for name, line in lines.parts.items()}
            if any(lengths.values()) or (i, j) == (2, -3):
                results.append({
                    "i": i, "j": j, "bbox": list(shape.bounds),
                    "existing": existing.get(tuple(shape.bounds), ""),
                    **lengths,
                    "osm_building_ways": len(buildings.query(shape, predicate="intersects")),
                })
    return results


def events(ways, nodes, line, route_rows, route_ids, relations):
    corridor = line.buffer(350)
    route_ways = {r["way"] for r in route_rows}
    items = []
    context = []
    labels = []
    crossing_nodes = defaultdict(list)

    def add(kind, oid, point, tags):
        items.append({
            "type": kind, "id": oid, "at_m": round(line.project(point), 1),
            "offset_m": round(line.distance(point), 1), "xy": [round(point.x, 2), round(point.y, 2)],
            "tags": tags,
        })

    route_first_last = [Point(line.coords[0]), Point(line.coords[-1])]
    for nid, (xy, tags) in nodes.items():
        point = Point(CRS.transform(*xy))
        if tags.get("place") and (tags.get("name") in ANCHORS or line.distance(point) < 1300):
            labels.append({"id": nid, "name": tags.get("name", ""), "place": tags["place"],
                           "at_m": round(line.project(point), 1), "offset_m": round(line.distance(point), 1),
                           "xy": [point.x, point.y]})
        if int(nid) in route_ids and line.distance(point) < 0.1:
            if tags.get("railway") == "level_crossing":
                add("level_crossing", nid, point, tags)
            if tags.get("highway") in {"traffic_signals", "crossing", "stop", "give_way"}:
                add("road_node", nid, point, tags)
        if tags.get("amenity") in {"fuel", "place_of_worship", "school", "parking", "fire_station"} and corridor.covers(point):
            add("poi_node", nid, point, tags)

    administrative = defaultdict(set)
    for rid, (tags, members) in relations.items():
        if tags.get("teryt:terc") in {"2061", "2002", "2003"}:
            for kind, wid, role in members:
                if kind == "w" and role == "outer":
                    administrative[str(wid)].add(tags["teryt:terc"])

    search = box(*line.bounds).buffer(3500)
    for wid, (ids, coords, tags) in ways.items():
        shape = LineString(coords)
        if not shape.intersects(search):
            continue
        hwy, rail, water = tags.get("highway"), tags.get("railway"), tags.get("waterway")
        if hwy in MAJOR or rail in {"rail", "disused", "abandoned"} or water == "river" or tags.get("ref") == "S19":
            clipped = shape.intersection(search)
            context.append((wid, clipped, tags))
        if shape.intersects(corridor) and (tags.get("amenity") in {"place_of_worship", "fuel", "school", "fire_station"}
                                          or tags.get("landuse") in {"industrial", "railway"}
                                          or tags.get("aeroway") == "runway"):
            add("poi_way", wid, shape.interpolate(0.5, normalized=True), tags)
        if not shape.intersects(line):
            continue
        if wid in administrative:
            for hit in points(line.intersection(shape)):
                add("admin", wid, hit, {"powiaty": sorted(administrative[wid])})
        if rail in {"rail", "disused", "abandoned"} or water in {"river", "stream", "canal", "ditch", "drain"}:
            for hit in points(line.intersection(shape)):
                add("rail_geometry" if rail else "water_geometry", wid, hit, tags)
        if wid in route_ways:
            if tags.get("junction") == "roundabout":
                add("roundabout", wid, shape.centroid, tags)
            if tags.get("bridge") not in {None, "no"} or tags.get("tunnel") not in {None, "no"}:
                add("structure", wid, shape.interpolate(0.5, normalized=True), {**tags, "length_m": round(shape.length, 1)})
        if hwy in MAJOR and wid not in route_ways:
            for nid, xy in zip(ids, coords):
                if nid in route_ids:
                    point = Point(xy)
                    if line.distance(point) < 0.1:
                        crossing_nodes[nid].append((wid, point, tags))
        if wid not in route_ways and hwy in MAJOR and tags.get("bridge") not in {None, "no"}:
            for hit in points(line.intersection(shape)):
                if all(hit.distance(end) > 0.2 for end in route_first_last):
                    add("overhead_road", wid, hit, tags)

    for nid, attached in crossing_nodes.items():
        add("junction", str(nid), attached[0][1], {"ways": [[wid, tags] for wid, _, tags in attached]})
    return sorted(items, key=lambda row: row["at_m"]), sorted(labels, key=lambda row: row["at_m"]), context


def points(geom):
    if geom.geom_type == "Point" and not geom.is_empty:
        return [geom]
    return [g for g in getattr(geom, "geoms", []) if g.geom_type == "Point" and not g.is_empty]


def write_csv(fname, rows):
    with (OUT / fname).open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)


class TileLines:
    def __init__(self, parts):
        self.parts = parts
        self.bounds = (
            min(line.bounds[0] for line in parts.values()), min(line.bounds[1] for line in parts.values()),
            max(line.bounds[2] for line in parts.values()), max(line.bounds[3] for line in parts.values()),
        )


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    raw = json.loads((OUT / "osm_work.json").read_text(encoding="utf-8"))
    osm_ways = raw["ways"]
    ways = {}
    for wid, (ids, ll, tags) in osm_ways.items():
        if len(ll) >= 2:
            x, y = CRS.transform(*zip(*ll))
            ways[wid] = ids, list(zip(x, y)), tags

    def for_truck(wid, tags):
        highway = tags.get("highway")
        return (highway in ROADS and tags.get("hgv") not in {"no", "private"}
                and tags.get("maxweight") != "3.5")

    def dk19_and_kuronia(wid, tags):
        return for_truck(wid, tags) and (
            "19" in tags.get("ref", "").split(";") or tags.get("name") == "Jacka Kuronia"
        )

    local = route_graph(ways, lambda wid, tags: for_truck(wid, tags) and tags["highway"] not in MOTOR)
    major = route_graph(ways, dk19_and_kuronia)
    full = route_graph(ways, for_truck)
    # Choose the eastbound Kuronia segment intersecting the built Dojlidy E edge.
    start_way = next(w for w in ways.values() if w[2].get("name") == "Jacka Kuronia"
                     and w[2].get("oneway") == "yes" and w[1][0][0] < DOJLIDY_EAST < w[1][-1][0])
    start = start_way[0][0]
    whole = path_edges(major, start, CHRABOLY_EAST)
    trace = as_line(whole)
    dk_seam = points(trace.intersection(LineString([(783115, SEAM_Y), (785163, SEAM_Y)])))[0]
    # DK19 exits the metro row at the south edge of the cell immediately east of Dojlidy Górne.
    kuronia_seam = points(trace.intersection(LineString([(DOJLIDY_EAST, 589055), (DOJLIDY_EAST, 591103)])))[0]
    cut, kuronia_cut = trace.project(dk_seam), trace.project(kuronia_seam)
    dk = substring(trace, cut, trace.length)
    connector = substring(trace, kuronia_cut, cut)
    old_edges = path_edges(local, CHRABOLY_EAST, BIELSK_END)
    motor_edges = path_edges(full, CHRABOLY_EAST, MOTOR_IN, MOTOR_EXIT_RAMP, BIELSK_END)
    parts = {"connector_m": connector, "dk19_m": dk, "old_m": as_line(old_edges), "s19_variant_m": as_line(motor_edges)}

    for route in (whole, old_edges, motor_edges):
        node_ids = [route[0][0], *(edge[1] for edge in route)]
        assert len(node_ids) == len(set(node_ids)), "route repeats an OSM node"
    link = segments(whole, ways, kuronia_cut, kuronia_cut - cut, end_station=0.0)
    base = segments(whole, ways, cut)
    old = segments(old_edges, ways, station=dk.length)
    motor = segments(motor_edges, ways, station=dk.length)
    by_route = {"kuronia_i_wylot": link, "dk19": base, "dawny_slad": old, "przez_s19": motor}
    columns = sorted({k for rows in by_route.values() for row in rows for k in row["tags"]})
    write_csv("odcinki-osm.csv", [
        {"section": section, **{k: v for k, v in row.items() if k not in {"nodes", "tags"}},
         **{key: row["tags"].get(key, "") for key in columns}}
        for section, rows in by_route.items() for row in rows
    ])

    bbox = {}
    sizes = Counter()
    for source in Path("Data/Regions").glob("*/region.yaml"):
        read = yaml.safe_load(source.read_text(encoding="utf-8"))
        bounds = tuple(read["bbox"][k] for k in ("xmin", "ymin", "xmax", "ymax"))
        bbox[bounds] = read["id"]
        sizes[(bounds[2] - bounds[0], bounds[3] - bounds[1])] += 1

    buildings = STRtree([Polygon(coords) for _, coords, a in ways.values()
                         if a.get("building") not in {None, "no"} and len(coords) >= 4 and coords[0] == coords[-1]])
    tiles = measure_tiles(TileLines(parts), bbox, buildings)
    base_events, places, context = events(ways, raw["nodes"], dk, base,
                                          {n for row in base for n in row["nodes"]}, raw["relations"])
    old_events, old_places, extra_context = events(ways, raw["nodes"], parts["old_m"], old,
                                                   {n for row in old for n in row["nodes"]}, raw["relations"])
    motor_events, _, _ = events(ways, raw["nodes"], parts["s19_variant_m"], motor,
                                {n for row in motor for n in row["nodes"]}, raw["relations"])
    for batch in (old_events, old_places, motor_events):
        for row in batch:
            row["at_m"] = round(row["at_m"] + dk.length, 1)

    link_events, link_places, _ = events(ways, raw["nodes"], connector, link,
                                         {n for row in link for n in row["nodes"]}, raw["relations"])
    for row in link_events + link_places:
        row["at_m"] = round(row["at_m"] - connector.length, 1)

    dg_e = points(trace.intersection(LineString([(783115, 589055), (783115, 591103)])))[0]
    rs = {
        "lengths_m": {k: round(v.length, 2) for k, v in parts.items()},
        "grid_sizes": {str(k): n for k, n in sizes.items()},
        "seams": {"kuronia_e": list(kuronia_seam.coords[0]), "dk19_s": list(dk_seam.coords[0]),
                  "dg_e": list(dg_e.coords[0]), "dk19_s_way": base[0]["way"]},
        "tiles": tiles, "places": link_places + places + old_places,
        "events": {"kuronia_i_wylot": link_events, "dk19": base_events, "dawny_slad": old_events, "przez_s19": motor_events},
        "route_xy": {k: list(v.coords) for k, v in parts.items()},
        "context": [
            [wid, geom.__geo_interface__, {k: v for k, v in tags.items()
                                          if k in {"highway", "railway", "waterway", "ref", "name"}}]
            for wid, geom, tags in context + extra_context
        ],
    }
    (OUT / "pomiary-osm.json").write_text(json.dumps(rs, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    print(rs["lengths_m"], rs["grid_sizes"], rs["seams"])
    for k, rows in rs["events"].items():
        print(k, dict(Counter(p["type"] for p in rows)))
    for t in tiles:
        print(t)


if __name__ == "__main__":
    main()


