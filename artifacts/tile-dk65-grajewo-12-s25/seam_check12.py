import json
import sys

sys.path.insert(0, "tools/worldgen")
sys.path.insert(0, "tools/worldgen/roads")
import roadgraph  # noqa: E402
from roads import pipeline  # noqa: E402

RID = "dk65-grajewo-12"
g = pipeline.effective_graph(RID)
dg = roadgraph.to_digraph(g)
re_ = json.loads((pipeline.REGIONS / RID / "route_endpoints.json").read_text())
start = min(g["nodes"], key=lambda n: (n["x"] - re_["start_epsg2180"][0]) ** 2 + (n["y"] - re_["start_epsg2180"][1]) ** 2)
end = min(g["nodes"], key=lambda n: (n["x"] - re_["end_epsg2180"][0]) ** 2 + (n["y"] - re_["end_epsg2180"][1]) ** 2)
print("start node:", start["id"], start["x"], start["y"], "plan", re_["start_epsg2180"])
print("end node:", end["id"], end["x"], end["y"], "plan", re_["end_epsg2180"])
print("start delta_m:", round(((start["x"] - re_["start_epsg2180"][0]) ** 2 + (start["y"] - re_["start_epsg2180"][1]) ** 2) ** 0.5, 3))
print("end delta_m:", round(((end["x"] - re_["end_epsg2180"][0]) ** 2 + (end["y"] - re_["end_epsg2180"][1]) ** 2) ** 0.5, 3))

import networkx as nx
for label, a, b in [("E->N (11->13 via 12)", start["id"], end["id"]), ("N->E (13->11 via 12)", end["id"], start["id"])]:
    try:
        p = nx.shortest_path(dg, a, b, weight="length_m")
        L = nx.path_weight(dg, p, weight="length")
        print(label, "OK", len(p), "nodes,", round(L, 1), "m")
    except nx.NetworkXNoPath:
        print(label, "NO PATH")

for e in g["edges"]:
    a = e.get("attrs", {})
    ref = a.get("ref", {}).get("v") if isinstance(a.get("ref"), dict) else a.get("ref")
    hw = a.get("highway", {}).get("v") if isinstance(a.get("highway"), dict) else a.get("highway")
    ln = a.get("lanes", {}).get("v") if isinstance(a.get("lanes"), dict) else a.get("lanes")
    br = a.get("bridge", {}).get("v") if isinstance(a.get("bridge"), dict) else a.get("bridge")
    hgv = a.get("hgv", {}).get("v") if isinstance(a.get("hgv"), dict) else a.get("hgv")
    mw = a.get("maxweight", {}).get("v") if isinstance(a.get("maxweight"), dict) else a.get("maxweight")
    mh = a.get("maxheight", {}).get("v") if isinstance(a.get("maxheight"), dict) else a.get("maxheight")
    mal = a.get("maxaxleload", {}).get("v") if isinstance(a.get("maxaxleload"), dict) else a.get("maxaxleload")
    fr, to = e["from"], e["to"]
    nb = [n for n in g["nodes"] if n["id"] in (fr, to) and n.get("boundary")]
    print("edge", e["id"][:48], "way", e.get("osm_way"), "hw", hw, "ref", ref, "lanes", ln,
          "bridge", br, "hgv", hgv, "maxweight", mw, "maxheight", mh, "maxaxleload", mal,
          "boundary:", [(n["id"][:36], n["x"], n["y"]) for n in nb])
