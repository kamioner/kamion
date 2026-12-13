import itertools
import json
import sys
from pathlib import Path

import networkx as nx

evidence = Path(__file__).resolve().parent
offline = evidence / "offline"
sys.path.insert(0, str(offline / "tools/worldgen"))
import roadgraph

data = offline / "Data/Regions/bialystok-piaski"
graph = json.loads((data / "roads.graph.json").read_text(encoding="utf-8"))
edges = {edge["id"]: edge for edge in graph["edges"]}
nodes = {node["id"]: node for node in graph["nodes"]}
directed = roadgraph.to_digraph(graph)
stations = {
    "kopernika": (776971, 592255.307), "kopernika-out": (776971, 592270.414),
    "zwierzyniecka": (779019, 591647.182),
    "11-listopada": (777926.881, 591103),
    "branickiego-N": (778892.782, 593151),
    "branickiego-E": (779019, 593022.179),
    "wyszynskiego": (776971, 592940.48),
    "wiejska-S": (777435.01, 591103),
}
def near(e, n):
    return min(nodes, key=lambda uid: (nodes[uid]["x"] - e)**2 + (nodes[uid]["y"] - n)**2)

def attrs(edge):
    names = ("name", "highway", "hgv", "goods", "access", "service", "maxweight", "maxweight:hgv",
             "maxgvweightrating:hgv", "maxaxleload", "maxlength", "maxheight", "hgv:conditional")
    return {name: edge["attrs"][name]["v"] for name in names if name in edge["attrs"]}

for first, last in (
    ("kopernika", "zwierzyniecka"), ("kopernika", "11-listopada"),
    ("11-listopada", "zwierzyniecka"), ("branickiego-N", "branickiego-E"),
    ("kopernika", "branickiego-E"), ("wyszynskiego", "11-listopada"),
    ("11-listopada", "kopernika-out"), ("kopernika", "wiejska-S"),
):
    u, v = near(*stations[first]), near(*stations[last])
    try:
        path = nx.shortest_path(directed, u, v, weight="length")
    except nx.NetworkXNoPath:
        print(first, last, "NO PATH", u, v)
        continue
    print(first, last, round(nx.path_weight(directed, path, "length"), 2), "m", u, v)
    prev = None
    for a, b in itertools.pairwise(path):
        edge = edges[directed[a][b]["id"]]
        summary = attrs(edge)
        key = edge["id"].split(":")[0], summary
        if key != prev:
            print(" ", key, (nodes[a]["x"], nodes[a]["y"]), (nodes[b]["x"], nodes[b]["y"]))
        prev = key

