"""Audyt wejść i powiązań kandydatów z drogami istniejącego grafu."""
import json
from pathlib import Path
import sys

import networkx as nx
import osmium
from pyproj import Transformer
from shapely.geometry import LineString, Polygon, box

sys.path.insert(0, str(Path("tools/worldgen").resolve()))
from roadgraph import to_digraph

RID = "bialystok-starosielce-zachod"
OUT = Path("artifacts") / RID
REGION = Path("Data/Regions") / RID
POLYGONS = {215126997, 196784131, 339398420}
ACCESS_TAGS = {
    "access", "hgv", "motor_vehicle", "vehicle", "maxheight", "maxweight",
    "maxwidth", "maxaxleload", "maxstay", "oneway", "highway", "surface",
    "lanes", "landuse", "industrial", "barrier", "width",
}


def access_tags(tags):
    return {tag.k: tag.v for tag in tags if tag.k.split(":")[0] in ACCESS_TAGS}


def read_json(path):
    return path.read_text(encoding="utf-8-sig")


graph = json.loads(read_json(REGION / "roads.graph.json"))
route = json.loads(read_json(REGION / "route_endpoints.json"))
directed = to_digraph(graph)
stops = [route["start_epsg2180"], *route["via_epsg2180"], route["end_epsg2180"]]
nodes = [
    min(graph["nodes"], key=lambda n: (p[0] - n["x"]) ** 2 + (p[1] - n["y"]) ** 2)
    for p in stops
]
edges = {edge["id"]: edge for edge in graph["edges"]}
path = []
for start, end in zip(nodes, nodes[1:]):
    leg = nx.shortest_path(directed, start["id"], end["id"], weight="length")
    path.extend(edges[directed[u][v]["id"]] for u, v in zip(leg, leg[1:]))

manifest = json.loads(read_json(Path("Data/SourceManifests/osm-geofabrik-podlaskie.json")))
current = {row["id"]: row for row in json.loads(read_json(OUT / "osm-current.json"))}
current_nodes = {
    row["way"]: {node["id"]: node for node in row["nodes"]}
    for row in json.loads(read_json(OUT / "osm-current-coordinates.json"))
}
selected = POLYGONS | {edge["osm_way"] for edge in path} | current.keys()
project = Transformer.from_crs(4326, 2180, always_xy=True).transform
bbox = box(*graph["bbox"])
lines = [(edge, LineString(edge["geometry"])) for edge in edges.values()]
processor = (osmium.FileProcessor(manifest["local_path"]).with_locations()
             .with_filter(osmium.filter.EntityFilter(osmium.osm.WAY))
             .with_filter(osmium.filter.IdFilter(selected)))
pinned = {}
for way in processor:
    ids = [node.ref for node in way.nodes]
    record = {
        "version": way.version,
        "tags": access_tags(way.tags),
        "node_ids": ids,
    }
    if way.id in current:
        record["same_ordered_node_ids_as_current"] = ids == current[way.id]["nodes"]
    xy = [project(node.lon, node.lat) for node in way.nodes]
    if way.id in current_nodes:
        nodes_now = current_nodes[way.id]
        coords_now = [nodes_now[node_id] for node_id in current[way.id]["nodes"]]
        xy_now = [project(node["lon"], node["lat"]) for node in coords_now]
        record["geometry_hausdorff_m"] = round(LineString(xy).hausdorff_distance(LineString(xy_now)), 3)
        record["node_access_tags_current"] = [
            {"id": node["id"], "tags": node["tags"]} for node in coords_now if node.get("tags")
        ]
    if way.id in POLYGONS:
        polygon = Polygon(xy).buffer(0).intersection(bbox)
        near = [(line.distance(polygon), edge) for edge, line in lines]
        near.sort(key=lambda hit: (hit[0], hit[1]["osm_way"]))
        candidates = {}
        for distance, edge in near:
            if len(candidates) >= 12:
                break
            candidates.setdefault(edge["osm_way"], {
                "way": edge["osm_way"],
                "name": edge["attrs"].get("name", {}).get("v"),
                "class": edge["attrs"]["highway"]["v"],
                "distance_to_landuse_polygon_m": round(distance, 2),
            })
        record["area_in_tile_m2"] = round(polygon.area, 1)
        record["nearby_graph_ways"] = list(candidates.values())
    pinned[way.id] = record

result = {
    "pbf": manifest["snapshot"],
    "graph_stops": [n["id"] for n in nodes],
    "control_graph_length_m": round(sum(edge["length_m"] for edge in path), 2),
    "control_graph_edges": [edge["id"] for edge in path],
    "control_graph_ways": list(dict.fromkeys(edge["osm_way"] for edge in path)),
    "pinned_ways": pinned,
}
(OUT / "osm-pinned-audit.json").write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
print({k: v for k, v in result.items() if k != "pinned_ways"})
