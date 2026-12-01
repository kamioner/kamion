"""Audit stage 1 in queue order. Run with wgpy.cmd from the worktree root."""
import csv
import json
import math
import sys
from pathlib import Path

import networkx as nx

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/worldgen"))
import osm_extract
import regions
import roadgraph
from roads import pipeline


def read(path):
    return json.loads(path.read_text(encoding="utf-8"))


def audit(region_id, layers):
    folder = pipeline.REGIONS / region_id
    if (folder / "roads.graph.json").exists():
        graph = pipeline.effective_graph(region_id)
        source = "build_region"
    else:
        config = folder / "graph_filter.authored.json"
        filters = read(config) if config.exists() else {}
        graph = roadgraph.build(layers["roads"], layers["points"], regions.get(region_id).bbox,
                                drop_service=filters.get("drop_service", ()),
                                drop_ways=filters.get("drop_osm_ways", ()))
        graph = pipeline.effective_graph(region_id, graph)
        source = "OSM"
    route = read(folder / "route_endpoints.json")
    points = [route["start_epsg2180"], *route.get("via_epsg2180", []), route["end_epsg2180"]]
    stops = [min(graph["nodes"], key=lambda n: math.dist(point, (n["x"], n["y"])))["id"]
             for point in points]
    directed = roadgraph.to_digraph(graph)
    legs = [nx.has_path(directed, a, b) for a, b in zip(stops, stops[1:])]
    print(region_id, source, legs, stops)
    return all(legs)


if __name__ == "__main__":
    layers = osm_extract.load_layers()
    with (ROOT / "Data/Plans/d67-etap1/queue.csv").open(encoding="utf-8-sig", newline="") as stream:
        results = [audit(row["tile"], layers) for row in csv.DictReader(stream)]
    print(f"{sum(results)}/{len(results)}")
    sys.exit(0 if all(results) else 1)
