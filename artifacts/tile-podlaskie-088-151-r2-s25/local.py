import json,collections, pathlib,osmium,pyproj
from shapely.geometry import LineString,Point
p=pathlib.Path("Data/Regions/podlaskie-088-151")
g=json.loads((p/"roads.graph.json").read_text())
ban={(r["from_way"],"n"+str(r["via_node"]),r["to_way"]) for r in json.loads((p/"turn_restrictions.json").read_text())["restrictions"]}
adj=collections.defaultdict(list)
for e in g["edges"]:
 a,b,w=e["from"],e["to"],int(e["osm_way"])
 adj[a].append((b,w))
 if e["attrs"]["oneway"]["v"]=="no":adj[b].append((a,w))
def reach(a):
 q=[(a,None)]; seen=set(q)
 for n,w in q:
  for m,v in adj[n]:
   if (w,n,v) not in ban and (m,v) not in seen:seen.add((m,v));q.append((m,v))
 return {x for x,w in q}
bd={n["id"]:n for n in g["nodes"] if n.get("boundary")}
for a,n in bd.items():print(a,n["x"],n["y"],n["z_terrain"],"->",sorted(i.split(":")[0] for i in reach(a)&bd.keys() if i!=a))
print("metres",sum(e["length_m"] for e in g["edges"]))
for w in (516451919,1452822879):
 for e in g["edges"]:
  if int(e["osm_way"])==w:
   a=next(i for i in bd if i.startswith("Bw654355264"))
   print(w,[(i,i in reach(a),a in reach(i)) for i in [e["from"],e["to"]]],e["attrs"].get("access"))
for name in ["089-151","088-150","088-152"]:
 t=p.parent/("podlaskie-"+name)
 print(name,json.loads((t/"sources.authored.json").read_text())["pins"])
 for v in json.loads((t/"roads.graph.json").read_text())["nodes"]:
  for k,n in bd.items():
   if k.split(":")[0]==v["id"].split(":")[0] and abs(n["x"]-v["x"])+abs(n["y"]-v["y"])<1: print(k,n["x"]-v["x"],n["y"]-v["y"],round(n["z_terrain"]-v["z_terrain"],3))
