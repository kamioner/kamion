"""Audit DW678 using the D67 station CSV and pinned local PBF, without tile writes."""
import csv
import sys
from pathlib import Path

import geopandas as gpd
import osmium
from pyproj import Transformer
from shapely import LineString

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import roadgraph
from navgraph import build_route_graph as gps

SIGN = 12184867233
LIPOWA = 1316507807
CONTROL = {1352199064, 1352199065}  # DW671, directional tags only
DIRECTIONS = ("forward", "backward")


def speed(attrs, direction):
    """Return graph value and provenance. Missing data is distinct from a default."""
    item = attrs.get("maxspeed:" + direction, attrs.get("maxspeed"))
    if not item or item["v"] is None:
        return None, "missing"
    return item["v"], item["src"]


def boundary_issue(attrs, direction, entry):
    value, source = speed(attrs, direction)
    if direction == entry and source == "osm" and value == 90:
        return "D-42/90 UNVERIFIED"
    return ""


def extract(ids):
    project = Transformer.from_crs(4326, 2180, always_xy=True).transform
    ways = {}
    entry = None
    pbf = "Data/raw/osm/podlaskie-261108.osm.pbf"
    for obj in osmium.FileProcessor(pbf, osmium.osm.NODE | osmium.osm.WAY).with_locations():
        if obj.id == SIGN and obj.is_node() and obj.tags.get("traffic_sign") == "city_limit":
            entry = obj.tags.get("traffic_sign:direction") or obj.tags.get("direction")
        if obj.id in ids and obj.is_way():
            line = LineString([project(n.lon, n.lat) for n in obj.nodes])
            ways[obj.id] = (dict(obj.tags), [n.ref for n in obj.nodes], line)
    if entry not in DIRECTIONS or ids - ways.keys():
        raise ValueError("Incomplete PBF evidence")
    return ways, entry


def graph_speed(way, tags, nodes, line):
    roads = gpd.GeoDataFrame([dict(tags, osm_id=way, node_ids=nodes, geometry=line,
                                  service=tags.get("service"))])
    points = gpd.GeoDataFrame(columns=["osm_id", "kind", "geometry"], geometry="geometry")
    graph = roadgraph.build(roads, points, line.buffer(1).bounds,
                            authored_speeds=roadgraph.load_authored_speeds())
    edge, = graph["edges"]
    binary = gps.build(graph, line.coords[0], [])
    parsed, = gps.parse(gps.serialize(binary))["edges"]
    return edge["attrs"], parsed


def main(path):
    with open(path, encoding="utf-8-sig") as stream:
        rows = [r for r in csv.DictReader(stream) if
                (r["os"] == "2 DW678" and (not r["maxspeed"] or r["name"] == "Lipowa"))
                or int(r["osm_way"] or 0) in CONTROL]
    ways, entry = extract({int(r["osm_way"]) for r in rows})
    out = csv.writer(sys.stdout, lineterminator="\n")
    out.writerow("axis km_from km_to way travel osm sign raw directional graph src gps gps_src issue".split())
    for row in rows:
        way = int(row["osm_way"])
        tags, nodes, line = ways[way]
        attrs, parsed = graph_speed(way, tags, nodes, line)
        start, end = float(row["od_m"]), float(row["do_m"])
        cuts = [start, end]
        if way == LIPOWA:
            distance = LineString(line.coords[:nodes.index(SIGN)+1]).length
            cuts.insert(1, start + distance if row["kierunek_osm"] == "forward" else end - distance)
        for direction in DIRECTIONS:
            along = direction == row["kierunek_osm"]
            allowed = not parsed["flags"] & gps.F_ONEWAY or (
                (direction == "backward") == (attrs["oneway"]["v"] == "-1"))
            stations = cuts if along else cuts[::-1]
            for a, b in zip(stations, stations[1:]):
                crossing = a == cuts[1] and way == LIPOWA
                sign = ("D-42" if direction == entry else "D-43") if crossing else ""
                out.writerow([row["os"], f"{a/1000:.6f}", f"{b/1000:.6f}", way,
                              "+" if along else "-", direction, sign, tags.get("maxspeed"),
                              tags.get("maxspeed:" + direction), *speed(attrs, direction),
                              parsed["maxspeed"] if allowed else "oneway", parsed["maxspeed_src"],
                              boundary_issue(attrs, direction, entry) if crossing else ""])


if __name__ == "__main__":
    main(sys.argv[1])
