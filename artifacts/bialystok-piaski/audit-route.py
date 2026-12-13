import itertools
import json
import math
import sys
from pathlib import Path

import networkx as nx

ev = Path(__file__).resolve().parent
repo = ev / "offline"
rdir = repo / "Data/Regions/bialystok-piaski"
sys.path.insert(0, str(repo / "tools/worldgen"))
import roadgraph
from navgraph import build_route_graph as krtg

def read(path):
    return json.loads((rdir / path).read_text(encoding="utf-8"))

graph = read("roads.graph.json")
ends = read("route_endpoints.json")
rels = read("turn_restrictions.json")["restrictions"]
nodes = {node["id"]: node for node in graph["nodes"]}
edges = {edge["id"]: edge for edge in graph["edges"]}
directed = roadgraph.to_digraph(graph)
def near(xy):
    return min(nodes, key=lambda uid: math.dist(xy, (nodes[uid]["x"], nodes[uid]["y"])))

path = nx.shortest_path(directed, near(ends["start_epsg2180"]), near(ends["end_epsg2180"]), weight="length")
path_edges = [edges[directed[a][b]["id"]] for a,b in itertools.pairwise(path)]
way_ids = {e["osm_way"] for e in path_edges}
tables = krtg.build(graph, (777995, 592127), rels)
mapped = {e["id"]: e for e in tables["edges"]}
limits = {}
for e in path_edges:
    row = mapped[e["id"]]
    flag_filter = krtg.F_NO_TRUCK | krtg.F_RESTRICTED | krtg.F_HGV_DESTINATION | krtg.F_HGV_TIMED
    tags = {k:e["attrs"][k]["v"] for k in ("access","hgv","hgv:conditional","maxgvweightrating:hgv") if k in e["attrs"]}
    encoded = {k: row[k] for k in ("maxweight_c","maxaxleload_c","maxheight_cm","maxlength_cm") if row[k]}
    if tags or encoded or row["flags"] & flag_filter:
        limits[e["id"]] = dict(tags=tags, encoded=encoded, flags=row["flags"] & flag_filter)
turns = []
for incoming, outgoing, nid in zip(path_edges, path_edges[1:], path[1:-1]):
    for rel in rels:
        if rel["via_node"] != nodes[nid].get("osm_node") or rel["via_node"] is None:
            continue
        if incoming["osm_way"] not in (rel.get("from_ways") or [rel["from_way"]]):
            continue
        to = outgoing["osm_way"] in (rel.get("to_ways") or [rel["to_way"]])
        kind = rel["restriction"]
        if kind.startswith("no_") and to or kind.startswith("only_") and not to:
            turns.append({"relation": rel, "node": nid, "incoming": incoming["id"], "outgoing": outgoing["id"]})
via_sequences = []
ways = [key for key, _ in itertools.groupby(e["osm_way"] for e in path_edges)]
for rel in rels:
    via = rel.get("via_ways", [])
    if not via or not rel["restriction"]:
        continue
    for i, way in enumerate(ways):
        if way not in (rel.get("from_ways") or [rel["from_way"]]):
            continue
        sequence = ways[i+1:i+1+len(via)]
        if sequence != via:
            continue
        target = ways[i+1+len(via):i+2+len(via)]
        to = bool(target and target[0] in (rel.get("to_ways") or [rel["to_way"]]))
        if rel["restriction"].startswith("no_") and to or rel["restriction"].startswith("only_") and not to:
            via_sequences.append(rel)
result = {
    "status": "UNVERIFIED aktualne oznakowanie i obwiednia zestawu",
    "length_axis_m": round(nx.path_weight(directed, path, "length"), 2),
    "nodes": path, "ways": sorted(way_ids), "path_edges": [e["id"] for e in path_edges],
    "truck_tags_on_route": limits, "matching_prohibitions": turns, "matching_via_way_prohibitions": via_sequences,
    "relations_in_tile": len(rels),
    "candidate_access_ways": [389107253, 389107264, 42993684]
}
(ev / "route-audit.json").write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
print(json.dumps({k:v for k,v in result.items() if k not in ("nodes","path_edges")}, indent=2, ensure_ascii=False))
