"""Compare portals on each side using only the pinned OSM source and NMT plan."""

import csv
import json
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path.cwd() / "tools" / "worldgen"))
import osm_extract
import regions
import roadgraph
from audit_region import TILE, perimeter, read


OPPOSITE = {"W": "E", "E": "W", "S": "N"}
PEERS = {"W": "dw676-suprasl-01", "E": "dw676-suprasl-03", "S": "bialystok-bagnowka"}


def portals(graph, side, coord):
    a = 0 if side in ("W", "E") else 1
    own = []
    nodes = {node["id"]: node for node in graph["nodes"]}
    for edge in graph["edges"]:
        for endpoint in ("from", "to"):
            node = nodes[edge[endpoint]]
            point = [node["x"], node["y"]]
            if abs(point[a] - coord) <= 0.001:
                attrs = {key: edge["attrs"].get(key, {}).get("v") for key in ("oneway", "lanes", "highway")}
                own.append({"way": edge["osm_way"], "en": point, "endpoint": endpoint, **attrs})
    return own


def rounding_circle(graph):
    ring = {
        tuple(point) for edge in graph["edges"]
        if edge["attrs"].get("name", {}).get("v") == "Rondo Janusza Kochana"
        for point in edge["geometry"]
    }
    if not ring:
        return None
    points = np.array(sorted(ring))
    origin = points.mean(axis=0)
    local = points - origin
    matrix = np.column_stack((2 * local, np.ones(len(points))))
    x, y, constant = np.linalg.lstsq(matrix, (local ** 2).sum(axis=1), rcond=None)[0]
    radius = np.sqrt(constant + x*x + y*y)
    residual = np.linalg.norm(local - (x, y), axis=1) - radius
    return {
        "samples": len(points), "fitted_center_en": (origin + (x, y)).round(3).tolist(),
        "fitted_axis_radius_m": round(float(radius), 3), "max_abs_residual_m": round(float(abs(residual).max()), 3),
        "note": "Dopasowanie do osi OSM. Promień toru ciężarówki i zakładka naczepy: UNVERIFIED.",
    }


def main():
    graph = read("roads.graph.json")
    local = perimeter(graph)
    layers = osm_extract.load_layers()
    plan = Path("Data/Plans/d67-etap4")
    with (plan / "arkusze.csv").open(encoding="utf-8-sig", newline="") as stream:
        sheets = list(csv.DictReader(stream))
    with (plan / "cache.csv").open(encoding="utf-8-sig", newline="") as stream:
        pins = list(csv.DictReader(stream))
    groups = {}
    for side, peer in PEERS.items():
        coords = {"W": graph["bbox"][0], "S": graph["bbox"][1], "E": graph["bbox"][2]}
        other = roadgraph.build(layers["roads"], layers["points"], regions.get(peer).bbox)
        matches = {(p["way"], tuple(p["en"])): p for p in portals(other, OPPOSITE[side], coords[side])}
        rows = []
        for point in local[side]:
            hit = matches.pop((point["way"], tuple(point["en"])), None)
            rows.append({
                "own": point, "source_peer": hit,
                "direction_continuous": bool(hit and hit["endpoint"] != point["endpoint"] and hit["oneway"] == point["oneway"]),
                "lanes_equal": bool(hit and hit["lanes"] == point["lanes"]),
            })
        own_ids = {row["godło_1_5000"] for row in sheets if row["region"] == TILE and row["produkt"] == "NMT"}
        peer_ids = {row["godło_1_5000"] for row in sheets if row["region"] == peer and row["produkt"] == "NMT"}
        shared = [pin for pin in pins if pin["manifest"].startswith("gugik-nmt-") and pin["godlo"] in own_ids & peer_ids]
        groups[side] = {
            "peer": peer, "source_graph_only": True, "portals": rows,
            "unmatched_peer": list(matches.values()), "shared_nmt_pins": shared,
        }
    groups["N"] = {"peer": None, "portals": local["N"]}
    result = {"seams": groups, "roundabout": rounding_circle(graph)}
    Path(sys.argv[1]).write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
