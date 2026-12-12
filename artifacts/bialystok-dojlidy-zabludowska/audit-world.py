"""Verify the tile manifest and sweep both generated carriageway lanes."""

import hashlib
import json
import sys
from pathlib import Path

import numpy as np


ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = Path(__file__).resolve().parent
RID = EVIDENCE.name
REGION = ROOT / "Data" / "Regions" / RID
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))

from navgraph import build_route_graph as krtg
from qa import route_obstacles
from roads import pipeline
from roads.build_world import control_route_path
from roads.route import lane_route


def load(path):
    return json.loads(path.read_text(encoding="utf-8"))


def sha256(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def manifest_stats(manifest):
    chunks = manifest["chunks"]
    expected = {f"{x}_{y}" for x in range(8) for y in range(8)}
    if len(chunks) != 64 or {chunk["id"] for chunk in chunks} != expected:
        raise ValueError("Manifest nie zawiera pełnych 8 × 8 chunków")
    for chunk in chunks:
        for record in (chunk, chunk["low"], chunk["instances"]):
            file = ROOT / record["file"]
            if sha256(file) != record["sha256"] or (
                "bytes" in record and file.stat().st_size != record["bytes"]
            ):
                raise ValueError(f"Niezgodny plik: {file}")
    return {"high_chunks": len(chunks), "low_chunks": len(chunks),
            "high_bytes": sum(chunk["bytes"] for chunk in chunks),
            "low_bytes": sum(chunk["low"]["bytes"] for chunk in chunks),
            "instances": sum(chunk["instances"]["count"] for chunk in chunks),
            "verified_products": 3 * len(chunks)}


def check_krtg(graph, origin, restrictions, path, edges):
    tables = krtg.build(graph, origin, restrictions)
    indexed = {edge["id"]: index for index, edge in enumerate(tables["edges"])}
    nodes = {node["id"]: (node["x"], node["y"]) for node in graph["nodes"]}
    route_edges = [indexed[edge_id] for edge_id, _, _ in edges]
    route_dir = []
    route_via = []
    for index, (edge_id, source, target) in zip(route_edges, edges, strict=True):
        stored = tables["edges"][index]
        local = tuple(round(v - offset, 3) for v, offset in zip(nodes[source], origin))
        reverse = tuple(tables["nodes"][stored["from"]][:2]) != local
        route_dir.append(2 * index + reverse)
        route_via.append(stored["from"] if reverse else stored["to"])
        if reverse and stored["flags"] & krtg.F_ONEWAY:
            raise ValueError(f"KRTG nie pozwala na przejazd {source} → {target} po {edge_id}")
        if stored["flags"] & (krtg.F_NO_TRUCK | krtg.F_HGV_DESTINATION):
            raise ValueError(f"KRTG wyklucza HGV na {edge_id}")
    blocked = []
    for incoming, via, outgoing, kind in tables["restrictions"]:
        for a, node, b in zip(route_edges, route_via, route_edges[1:]):
            if incoming == a and via == node and (b == outgoing if kind == 0 else b != outgoing):
                blocked.append([incoming, via, outgoing, kind])
    for kind, sequence in tables["via_way_restrictions"]:
        for offset in range(len(route_dir) - len(sequence) + 1):
            subroute = route_dir[offset:offset + len(sequence)]
            matches_prefix = list(sequence[:-1]) == subroute[:-1]
            matches_last = sequence[-1] == subroute[-1]
            if matches_prefix and matches_last == (kind == 0):
                blocked.append([kind, list(sequence)])
    return {"nodes": len(path), "edges": len(edges), "mapped_turn_conflicts": blocked,
            "unmapped_restrictions": tables["unmapped_restrictions"],
            "max_axle_load_t": sorted({
                tables["edges"][index]["maxaxleload_c"] / 100 for index in route_edges
            })}


def main():
    manifest = load(REGION / "generated/world_manifest.json")
    summary = manifest_stats(manifest)
    qa = load(REGION / "generated/streetscape_qa.json")
    frames = qa["mesh_budget"]["frame_estimate"]
    summary["worst_high"] = max(frames, key=lambda row: row["tris_high"])
    summary["worst_low"] = max(frames, key=lambda row: row["tris_low"])
    summary["frames_above_2m_high"] = [f["camera"] for f in frames if f["tris_high"] > 2_000_000]
    summary["frames_above_600k_low"] = [f["camera"] for f in frames if f["tris_low"] > 600_000]
    restrictions = load(REGION / "turn_restrictions.json")["restrictions"]
    graph, directed, path = control_route_path(RID)
    origin = tuple(manifest["origin_epsg2180"][k] for k in ("x", "y"))
    node_xy = {node["id"]: (node["x"] - origin[0], node["y"] - origin[1]) for node in graph["nodes"]}
    net, _, _, _ = pipeline.build_network(RID, graph)
    route_forward = load(REGION / "route_start.json")
    summaries = []
    for name, nodes in (("N-E", path), ("E-N", path[::-1])):
        edges = [(directed[a][b]["id"], a, b) for a, b in zip(nodes, nodes[1:])]
        record = {"direction": name, **check_krtg(graph, origin, restrictions, nodes, edges)}
        if name == "N-E":
            points = route_forward["points_en"]
            length = route_forward["length_m"]
        else:
            points, _, _, length = lane_route(net, edges, node_xy, route_forward["step_m"])
            points = np.round(points, 3).tolist()
            (EVIDENCE / "route-reverse.json").write_text(json.dumps({
                "region": RID, "length_m": round(length, 2), "graph_nodes": nodes,
                "points_en": points,
            }) + "\n", encoding="utf-8")
        record["length_m"] = round(length, 2)
        record["points"] = len(points)
        summaries.append(record)

    # Reuse the stock obstacle pass and add the reverse lane as a QA-only link.
    reverse = load(EVIDENCE / "route-reverse.json")["points_en"]
    reverse_e, reverse_n = map(list, zip(*reverse))
    obstacles = route_obstacles.run_tile(
        RID, [{"tile": RID, "id": "reverse-control", "e": reverse_e, "n": reverse_n}]
    )
    out = {"chunks": summary, "osm_restrictions": len(restrictions),
           "directions": summaries, "obstacles": obstacles}
    (EVIDENCE / "world-audit.json").write_text(json.dumps(out, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(out, indent=2))
    return int(any(route["mapped_turn_conflicts"] for route in summaries)
               or any(route["colliders"] or route["no_surface_samples"] for route in obstacles["routes"]))


if __name__ == "__main__":
    sys.exit(main())
