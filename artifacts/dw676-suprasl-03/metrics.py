"""Measure built chunks, route geometry and graph restrictions for the handoff."""
import hashlib
import json
import math
from pathlib import Path

ev = Path(__file__).resolve().parent
repo = ev.parents[1]
tile = repo / "Data" / "Regions" / ev.name
raw = repo / "Data" / "raw" / "derived" / ev.name

def read(path):
    return json.loads(path.read_text(encoding="utf-8"))

def file_metadata(path):
    with path.open("rb") as stream:
        digest = hashlib.file_digest(stream, "sha256").hexdigest()
    return {"file": path.relative_to(repo).as_posix(), "bytes": path.stat().st_size, "sha256": digest}

route = read(tile / "route_start.json")
graph = read(tile / "roads.graph.json")
nodes = {n["id"]: n for n in graph["nodes"]}
edges = {e["id"]: e for e in graph["edges"]}
route_edges = [edges[key] for key in dict.fromkeys(route["edge"])]
route_ways = {e["osm_way"] for e in route_edges}
restrictions = read(tile / "turn_restrictions.json")["restrictions"]
route_points = route["points_en"]
step = route["step_m"]
stride = round(10 / step)
windows = []
for i in range(stride, len(route_points) - stride):
    a, b, c = route_points[i-stride], route_points[i], route_points[i+stride]
    area2 = abs((b[0]-a[0])*(c[1]-a[1]) - (b[1]-a[1])*(c[0]-a[0]))
    if area2 > 1e-8:
        radius = math.dist(a, b) * math.dist(b, c) * math.dist(a, c) / (2 * area2)
        windows.append((radius, i, b))
attrs = ("ref", "highway", "lanes", "oneway", "surface", "hgv", "access", "motor_vehicle",
         "maxweight", "maxheight", "maxaxleload", "maxlength", "maxwidth")
report = {
    "nodes": len(nodes),
    "edges": len(edges),
    "buildings": len(read(tile / "buildings.geojson")["features"]),
    "route_length_m": route["length_m"],
    "route_point_count": len(route_points),
    "route_start_end": [nodes[route["graph_nodes"][i]] for i in (0,-1)],
    "route_edges": [
        {"id": e["id"], "way": e["osm_way"], "length_m": e["length_m"],
         **{k: e["attrs"][k]["v"] for k in attrs if k in e["attrs"]}}
        for e in route_edges
    ],
    "route_radius_sample": {
        "note": "Geometria polilinii pasa, trzy punkty w rozstawie zbliżonym do 10 m. Nie mierzy wymaganej obwiedni ciężarówki ani wjazdu na działkę.",
        "step_m": step * stride,
        "min_radius_m": round(min(windows)[0], 2) if windows else None,
        "at_point_en": min(windows)[2] if windows else None,
    },
    "restrictions_touching_route_ways": [
        r for r in restrictions if {r["from_way"], r["to_way"]} & route_ways
    ],
    "derived": [file_metadata(p) for p in sorted(raw.rglob("*")) if p.is_file()],
}
chunks = list((raw / "world").glob("chunk_*.glb"))
for tier, low in (("High", False), ("Low", True)):
    files = [p for p in chunks if p.name.endswith(".low.glb") == low]
    report[tier] = {"chunks": len(files), "bytes": sum(p.stat().st_size for p in files)}

(ev / "metrics.json").write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
print({k: v for k, v in report.items() if k not in ("derived", "route_edges")})
