import hashlib
import itertools
import json
import math
from pathlib import Path

import numpy as np
from shapely.geometry import LineString

ev = Path(__file__).resolve().parent
repo = ev / "offline"
regions = repo / "Data/Regions"
id = "bialystok-piaski"
zone = (776971, 591103, 779019, 593151)
plans = {
    "N": ("bialystok-sienkiewicza", 1, zone[3], 0, -1),
    "E": ("bialystok-mickiewicza", 0, zone[2], -1, 0),
    "S": ("bialystok-krywlany", 1, zone[1], -1, 0),
    "W": ("bialystok-bema", 0, zone[0], 0, -1),
}
class_order = {"motorway", "trunk", "primary", "secondary", "tertiary",
               "motorway_link", "trunk_link", "primary_link", "secondary_link", "tertiary_link"}

def read(tile, file):
    return json.loads((regions / tile / file).read_text(encoding="utf-8"))

def height(tile):
    m = read(tile, "terrain.json")
    path = repo / m["encoding"]["file"]
    with path.open("rb") as stream:
        assert hashlib.file_digest(stream, "sha256").hexdigest() == m["sha256_r16"], path
    z = np.fromfile(path, dtype="<u2").reshape(m["samples"])
    return z.astype(float) * m["encoding"]["scale_m_per_unit"] + m["encoding"]["offset_m"]

def crossings(graph, dim, boundary):
    data = {}
    nodes = {node["id"]: node for node in graph["nodes"]}
    for edge in graph["edges"]:
        for end in ("from", "to"):
            n = nodes[edge[end]]
            xy = [n["x"], n["y"]]
            if abs(xy[dim] - boundary) >= 0.001:
                continue
            props = {k: v["v"] for k, v in edge["attrs"].items()}
            direction = str(props["oneway"])
            can_inner = direction == "no" or (direction == "yes") == (end == "from")
            key = (edge["osm_way"], round(xy[1-dim], 3))
            data[key] = dict(way=edge["osm_way"], xy=xy, inward=can_inner, outward=(direction=="no" or not can_inner),
                             name=props.get("name"), highway=props["highway"], lanes=props["lanes"],
                             z=n["z_terrain"], maxweight=props.get("maxweight"), hgv=props.get("hgv"))
    return data

tile_graph = read(id, "roads.graph.json")
z0 = height(id)
summary = {}
for side, (neighbor, dim, coord, i, j) in plans.items():
    first = crossings(tile_graph, dim, coord)
    record = dict(neighbor=neighbor, piaski_count=len(first),
                  piaski_priority=[row for row in first.values() if row["highway"] in class_order])
    if not (regions/neighbor/"roads.graph.json").exists():
        record.update(status="UNVERIFIED brak grafu sąsiada na bazie")
        summary[side] = record
        continue
    second = crossings(read(neighbor, "roads.graph.json"), dim, coord)
    both = first.keys() & second.keys()
    pairs = []
    for key in sorted(both):
        a,b = first[key],second[key]
        pairs.append(dict(piaski=a, neighbor=b, direction_match=(a["inward"],a["outward"])==(b["outward"],b["inward"]),
                          lanes_match=a["lanes"]==b["lanes"], limits_match=(a["maxweight"],a["hgv"])==(b["maxweight"],b["hgv"]),
                          height_diff_m=round(abs(a["z"]-b["z"]),3)))
    z1 = height(neighbor)
    difference = np.abs((z0[:,i] if dim == 0 else z0[i,:]) - (z1[:,j] if dim==0 else z1[j,:]))
    record.update(status="GIS", neighbor_count=len(second), matched=len(both), pairs=pairs,
                  only_piaski=[first[k] for k in sorted(first.keys()-both)],
                  only_neighbor=[second[k] for k in sorted(second.keys()-both)],
                  nmt_edge=dict(samples=difference.size, max_abs_m=float(difference.max()),
                                p95_abs_m=float(np.quantile(difference, .95)),
                                greater_0p01_m=int(np.sum(difference>.01))))
    summary[side] = record
(ev/"seams-raw.json").write_text(json.dumps(summary,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
for side, row in summary.items():
    print(side,row["neighbor"],row["piaski_count"],row.get("neighbor_count"),row.get("matched"),row.get("nmt_edge"))
    for entry in row.get("only_piaski",[])+row.get("only_neighbor",[]):
        print("  one side", entry)
    for pair in row.get("pairs",[]):
        if not (pair["direction_match"] and pair["lanes_match"] and pair["limits_match"]) or pair["height_diff_m"] > .01:
            print("  discrepancy",pair)
for e in tile_graph["edges"]:
    if e["osm_way"] not in (389107253,389107264,42993684):
        continue
    poly = LineString(e["geometry"])
    radii = []
    for a,b,c in zip(poly.coords,poly.coords[1:],poly.coords[2:]):
        area2 = abs((b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0]))
        if area2 > 0.01:
            radii.append(math.dist(a,b)*math.dist(b,c)*math.dist(c,a)/(2*area2))
    print("candidate",e["id"],"length",round(poly.length,2),"polyline circumradii",
          [round(radius,2) for radius in radii],"design swept path UNVERIFIED")
