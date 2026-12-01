"""Sprawdza szew DK19 i dojazd od DK8 na zapisanym grafie Wasilkowa."""
import argparse
import json
import math
from pathlib import Path

import networkx as nx
import numpy as np
from shapely.geometry import LineString, Point

from pozyskaj import ROOT
from roadgraph import edge_osm_way, to_digraph
from tools.worldgen.sources import sha256_of

ANCHOR = "dk8-wasilkow-03"


def audit(measurement):
    directory = ROOT / "Data/Regions" / ANCHOR
    graph_path = directory / "roads.graph.json"
    graph = json.loads(graph_path.read_text("utf8"))
    terrain = json.loads((directory / "terrain.json").read_text("utf8"))
    raw = ROOT / terrain["encoding"]["file"]
    raw_matches = raw.is_file() and sha256_of(raw) == terrain["sha256_r16"]
    x, y, east, north = graph["bbox"]
    nodes = {n["id"]: n for n in graph["nodes"]}
    route = to_digraph(graph)
    outgoing = measurement["visits"][0]
    pin = Point(outgoing["enter"])
    nearest = min(nodes.values(), key=lambda n: pin.distance(Point(n["x"], n["y"])))
    seam = Point(outgoing["exit"])
    edges = [e for e in graph["edges"] if e["osm_way"] == 703484277]
    edge = min(edges, key=lambda e: LineString(e["geometry"]).distance(seam))
    border = min((nodes[edge[k]] for k in ("from", "to")),
                 key=lambda n: seam.distance(Point(n["x"], n["y"])))
    inbound, outbound = [], []
    for edge in graph["edges"]:
        attrs = {k: v["v"] for k, v in edge["attrs"].items()}
        if attrs.get("ref") not in {"8", "8;19", "19;8"}:
            continue
        a, b = nodes[edge["from"]], nodes[edge["to"]]
        if abs(a["y"] - y) < 0.001 and a["boundary"]:
            inbound.append(a["id"])
        if abs(b["y"] - y) < 0.001 and b["boundary"]:
            outbound.append(b["id"])
    paths = {}
    restrictions = json.loads((directory / "turn_restrictions.json").read_text("utf8"))["restrictions"]
    for label, endpoints in (
        ("DK8_do_DK19", [(node, border["id"]) for node in sorted(set(inbound))]),
        ("DK19_do_DK8", [(border["id"], node) for node in sorted(set(outbound))]),
    ):
        candidates = [nx.shortest_path(route, a, b, weight="length") for a, b in endpoints if nx.has_path(route, a, b)]
        if not candidates:
            raise ValueError(f"{ANCHOR}: brak dojazdu {label}")
        path = min(candidates, key=lambda p: nx.path_weight(route, p, "length"))
        ways = [edge_osm_way(route[a][b]["id"]) for a, b in zip(path, path[1:])]
        matched = []
        for node, previous, following in zip(path[1:-1], ways, ways[1:]):
            for row in restrictions:
                if f"n{row['via_node']}" != node or row["from_way"] != previous:
                    continue
                kind = row["restriction"]
                if (kind.startswith("only_") and row["to_way"] != following
                        or kind.startswith("no_") and row["to_way"] == following):
                    raise ValueError(f"{ANCHOR}: dojazd {label} łamie relację OSM {row['id']}")
                matched.append(row["id"])
        split = "n1154987355"
        if split not in path:
            raise ValueError(f"{ANCHOR}: dojazd {label} omija węzeł rozdziału kierunków")
        paths[label] = {"start_epsg2180": [nodes[path[0]][k] for k in ("x", "y")],
                        "end_epsg2180": [nodes[path[-1]][k] for k in ("x", "y")],
                        "via_epsg2180": [[nodes[node][k] for k in ("x", "y")]
                                         for node in path if node in {split, path[len(path)//2]}],
                        "ways": list(dict.fromkeys(ways)), "checked_restrictions": matched,
                        "length_m": nx.path_weight(route, path, "length")}
    east_ways = sorted({e["osm_way"] for e in graph["edges"] for p in (e["geometry"][0], e["geometry"][-1])
                        if abs(p[0] - east) < 0.001})
    height = None
    if raw_matches:
        grid = np.fromfile(raw, dtype="<u2").reshape(terrain["samples"])
        row = north - seam.y
        top = math.floor(row)
        weight = row - top
        encoded = (1-weight) * grid[top, -1] + weight * grid[top+1, -1]
        height = terrain["encoding"]["offset_m"] + encoded * terrain["encoding"]["scale_m_per_unit"]
    return {"region": ANCHOR, "graph_sha256": sha256_of(graph_path), "missing_samples": terrain["missing_samples"],
            "raw_r16_sha256_matches": raw_matches, "nearest_node_to_proposal_start": nearest["id"],
            "distance_to_proposal_start_m": pin.distance(Point(nearest["x"], nearest["y"])),
            "dk19_border_node": border, "dk19_border_gap_m": math.dist(outgoing["exit"], (border["x"], border["y"])),
            "dk19_border_ground_m": height,
            "east_border_ways": east_ways, "approaches": paths}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dowody", type=Path)
    args = parser.parse_args()
    result = audit(json.loads((args.dowody / "osm-pomiar.json").read_text("utf-8-sig")))
    (args.dowody / "kotwica.json").write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n", encoding="utf8")
    print(json.dumps(result, ensure_ascii=False))
