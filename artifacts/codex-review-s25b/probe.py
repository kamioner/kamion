import json
import sys
from pathlib import Path
from types import SimpleNamespace

import numpy as np
import shapely

sys.path.insert(0, str(Path("tools/worldgen").resolve()))
from navgraph import build_route_graph as rt
from roads.meshing import MeshBuf
from streetscape import barn_yards as by, buildings_mesh as bm, verge_flora as vf
from streetscape.grounding import reseat
from terrain_mesh import chunks as ch

nodes = [dict(id=f"n{i}", x=10.*i, y=0., osm_node=i) for i in range(1, 4)]
edges = [dict(id=f"e{i}", osm_way=10, geometry=[[i*10, 0], [(i+1)*10, 0]],
              attrs={"highway": {"v": "secondary"}}, **{"from":f"n{i}", "to":f"n{i+1}"})
         for i in (1, 2)]
r = rt.parse_osm_restriction_relation(1, {"type":"restriction", "restriction":"no_u_turn"},
                                     [("w",10,"from"), ("n",2,"via"), ("w",10,"to")])
t = rt.build(dict(nodes=nodes, edges=edges), (0, 0), [r])
print("no_u_turn encoded:", t["restrictions"], "expected:", [(0,1,0,0), (1,1,1,0)])
assert (0,1,1,0) in rt.parse(rt.serialize(t))["restrictions"]
same = [(p.parent.name, r["id"]) for p in Path("Data/Regions").glob("*/turn_restrictions.json")
        for r in json.loads(p.read_text(encoding="utf-8"))["restrictions"]
        if r.get("restriction") == "no_u_turn" and r.get("from_way") == r.get("to_way") and r.get("via_node")]
print("Tracked regions with same-way no_u_turn / candidates:", sorted(same))
for region in sorted({region for region, _ in same}):
    graph = rt.load_graph(region)
    rows = json.loads((Path("Data/Regions") / region / "turn_restrictions.json").read_text(encoding="utf-8"))["restrictions"]
    selected = [r for r in rows if (region, r["id"]) in same]
    for row in selected:
        mapped = rt.build(graph, (0, 0), [row])
        turns = [(mapped["edges"][f]["id"], mapped["edges"][t]["id"])
                 for f, _, t, _ in mapped["restrictions"] if f != t]
        print("Real relation:", region, row["id"], "cross-edge bans:", turns)

z = np.full((9, 9), 100.)
z[4, 4] = 100.6
mask = np.zeros((9, 9), bool)
mask[4, 3] = True
p = dict(p="tree_pineyoung", e=4., n=4., z=100.)
reseat([p], z, 0, 8)
print("Tree root vs terrain LOD0/1/2:", p["z"], [float(ch.sample_surface(ch.lod_grid(z, mask, step), 0, 8, 4., 4., step)) for step in (1,2,4)])
buf = MeshBuf()
buf.add(vf.LAYER, vf.MAT, [[0,0,100],[1,0,100],[1,0,101]], [[0,0]]*3, [[0,1,2]])
xy = np.array([[4., 4.], [4., 4.2], [4.1, 4.], [4.1, 4.2]])
one_chunk = lambda e,n: (np.zeros(len(e), int), np.zeros(len(n), int))
by.emit_cards(buf, [(xy, .8, "dock", np.array([1,0]))], z, SimpleNamespace(x0=0,y1=8), one_chunk)
print("Barn card feet:", buf.parts[-1].V[:2, 2].tolist(), "vs LOD1:", [float(ch.sample_surface(ch.lod_grid(z, mask, 2), 0, 8, *q, 2)) for q in xy[:2]])

key = "barn"
a = np.array([0.,0.])
d, out = np.array([1.,0.]), np.array([0.,-1.])
h = lambda salt: bm.hfloat(f"{key}:0:0", salt)
tip = np.array([6.5 + h("offset") - .5, -3. - 3.*h("depth")])
walls = {key: [(a,d,out,14,[(5,8)])]}
tile = shapely.box(-30,-30,30,30)
left = shapely.Point(*(tip + [-6,-8]))
right = shapely.Point(*(tip + [6,-8]))
hard = [shapely.box(0,0,14,8)]
choices = [by.plan(walls, tile, hard, targets) for targets in ([left,right], [right,left])]
print("Barn target order (distances, access paths, first rut centroid x):",
      [shapely.Point(tip).distance(q) for q in (left,right)],
      [(report["access_paths"], round(paint[1][0].centroid.x,3)) for paint, _, report in choices])
assert not choices[0][0][1][0].equals(choices[1][0][1][0])

from streetscape import truss_bridge as tb
class Deck:
    L = 6.
    def at(self, x):
        return {"n": np.array([0.,1.,0.])}
    def edge(self, x, sgn, offset=0., dz=0.):
        return np.array([x,sgn*offset,dz])
    def ribbon_stations(self):
        return np.array([0., 2., 4., 6.])
try:
    tb._footway(SimpleNamespace(add=lambda *a: None, quad=lambda *a: None), Deck(), 1, dict(tb.DEFAULTS, footway_landings=True), [(0., 6., False, 1, 0.)])
except Exception as exc:
    print("Bridge short landing:", type(exc).__name__, str(exc))

