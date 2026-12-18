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
tr=pyproj.Transformer.from_crs(4326,2180,always_xy=True)
class Gates(osmium.SimpleHandler):
 def node(self,n):
  if n.tags.get("barrier")=="gate" or n.tags.get("highway")=="bus_stop":
   x,y=tr.transform(n.location.lon,n.location.lat)
   if 752395<=x<=754443 and 699647<=y<=701695:
    d,w=min((Point(x,y).distance(LineString(e["geometry"])),e["osm_way"]) for e in g["edges"])
    print(n.id,round(x,2),round(y,2),n.tags.get("width"),n.tags.get("access"),round(d,2),w)
Gates().apply_file(str(next(pathlib.Path("Data/raw/osm").glob("*.pbf"))),locations=False)
