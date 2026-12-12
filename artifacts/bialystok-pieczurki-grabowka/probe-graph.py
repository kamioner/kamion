"""Inspect the directed graph and enumerate candidate seam-to-seam routes."""
import json
from itertools import permutations
from pathlib import Path
import sys

import networkx as nx

ROOT = Path.cwd()
sys.path.insert(0, str(ROOT / "tools/worldgen"))
import roadgraph

TILE = "bialystok-pieczurki-grabowka"
data = json.loads((ROOT / "Data/Regions" / TILE / "roads.graph.json").read_text(encoding="utf-8"))
edges = {edge["id"]: edge for edge in data["edges"]}
nodes = {node["id"]: node for node in data["nodes"]}
graph = roadgraph.to_digraph(data)
ports = {
    "W_Ciolkowskiego": (783115, 593655.29),
    "W_tertiary": (783115, 594542.33),
    "N_Przemyslowa": (783711.11, 595199),
    "S_Bialostocka": (784741.35, 593151),
}
port_nodes = {label: min(nodes, key=lambda node: (nodes[node]["x"] - e)**2 + (nodes[node]["y"] - n)**2)
              for label, (e, n) in ports.items()}
access = ("hgv", "access", "goods", "maxheight", "maxweight", *roadgraph.TRUCK_LIMIT_TAGS)
for source, target in permutations(port_nodes, 2):
    try:
        path = nx.shortest_path(graph, port_nodes[source], port_nodes[target], weight="length")
    except nx.NetworkXNoPath:
        print(f"{source} -> {target}: disconnected")
        continue
    print(f"{source} -> {target}: {nx.path_weight(graph, path, 'length'):.2f} m")
    for a, b in zip(path, path[1:]):
        edge = edges[graph[a][b]["id"]]
        attrs = edge["attrs"]
        if "--all" in sys.argv or source == "W_tertiary" and target == "N_Przemyslowa":
            print(a, b, edge["id"], attrs["highway"]["v"], attrs.get("name", {}).get("v", ""),
                  round(edge["length_m"], 2), {tag: attrs[tag]["v"] for tag in access if tag in attrs})
print("All boundary nodes:")
for n in nodes.values():
    if not n.get("boundary"):
        continue
    related = sorted({(roadgraph.edge_osm_way(e["id"]), e["attrs"]["highway"]["v"])
                      for e in edges.values() if n["id"] in (e["from"], e["to"])})
    print(n["id"], n["x"], n["y"], related)
