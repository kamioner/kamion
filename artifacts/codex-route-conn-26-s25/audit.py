"""Audyt skierowanych odcinków na grafach generatora, bez zapisu danych świata."""
import csv
import json
import math
import sys
from pathlib import Path

import networkx as nx
from pyproj import Transformer

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[1]
sys.path.insert(0, str(ROOT / "tools/worldgen"))
import fetch_osm
import osm_extract
import regions
import roadgraph
from roads import pipeline


def queue():
    for stage in range(2, 7):
        path = ROOT / f"Data/Plans/d67-etap{stage}/queue.csv"
        with path.open(encoding="utf-8-sig", newline="") as stream:
            for row in csv.DictReader(stream):
                yield stage, row["tile"]


def graph_for(tile, layers):
    directory = pipeline.REGIONS / tile
    path = directory / "graph_filter.authored.json"
    filters = json.loads(path.read_text(encoding="utf8")) if path.exists() else {}
    graph = roadgraph.build(layers["roads"], layers["points"], regions.get(tile).bbox,
                            drop_service=filters.get("drop_service", ()),
                            drop_ways=filters.get("drop_osm_ways", ()))
    return pipeline.effective_graph(tile, graph)


def check(tile, graph):
    route = json.loads((pipeline.REGIONS / tile / "route_endpoints.json").read_text(encoding="utf8"))
    points = [route["start_epsg2180"], *route.get("via_epsg2180", []), route["end_epsg2180"]]
    directed = roadgraph.to_digraph(graph)
    nodes = graph["nodes"]
    stops = [min(nodes, key=lambda n: math.hypot(n["x"]-x, n["y"]-y))["id"] if nodes else None
             for x, y in points]
    legs = [a in directed and b in directed and nx.has_path(directed, a, b)
            for a, b in zip(stops, stops[1:])]
    return dict(tile=tile, nodes=len(nodes), stops=stops, legs=legs,
                passed=all(legs) and len(set(stops)) > 1)


if __name__ == "__main__":
    tiles = list(queue())
    assert len(set(t for _, t in tiles)) == len(tiles) == 82
    transform = Transformer.from_crs(2180, 4326, always_xy=True)
    bounds = [transform.transform_bounds(*regions.get(t).bbox) for _, t in tiles]
    print("Zasięg kafli:", [op(b[i] for b in bounds) for i, op in enumerate([min,min,max,max])])
    if not fetch_osm.cached_pbf():
        raise SystemExit("Brak lokalnego PBF zgodnego z SHA-256 manifestu")
    osm_extract.CACHE_DIR = OUT / "cache"
    layers = osm_extract.load_layers()
    results = [dict(stage=s, **check(t, graph_for(t, layers))) for s,t in tiles]
    (OUT / sys.argv[1]).write_text(json.dumps(results, ensure_ascii=False, indent=2)+"\n", encoding="utf8")
    print([r["tile"] for r in results if not r["passed"]])
    sys.exit(int(not all(r["passed"] for r in results)))
