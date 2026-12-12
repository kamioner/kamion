import json,sys,hashlib,math
from pathlib import Path
import networkx as nx
from shapely.geometry import LineString,Point
sys.path.insert(0,"tools/worldgen")
import roadgraph
b=Path("Data/Regions/bialystok-bema")
d=Path("Data/raw/derived/bialystok-bema")
def read(name):return json.loads((b/(name+".json")).read_text("utf8"))
q=read("generated/streetscape_qa")
print("buildings",sum(q["buildings"]["subtypes"].values()))
for tier,cap in [("high",3600000),("low",1550000)]:
 v=[f["tris_"+tier] for f in q["mesh_budget"]["frame_estimate"]]
 files=[p for p in (d/"world").glob("chunk*.glb") if (".low." in p.name)==(tier=="low")]
 print(tier,len(files),sum(p.stat().st_size for p in files),len(v),max(v),sum(n>cap for n in v))
for file,key in [("terrain","sha256_r16"),("ortho","sha256")]:
 r=read(file)
 assert hashlib.sha256(Path(r.get("file") or r["encoding"]["file"]).read_bytes()).hexdigest()==r[key]
 print(file,r[key])
g=read("roads.graph")
G=roadgraph.to_digraph(g)
edges={e["id"]:e for e in g["edges"]}
route=[edges[k] for k in dict.fromkeys(read("route_start")["edge"])]
print(list(dict.fromkeys(e["attrs"].get("name",{}).get("v") for e in route)))
for c in read("generated/road_consistency_qa")["cases"]:
 if c["on_route"] or c["kind"]=="obstacle_in_lane":print(c["kind"],c["on_route"],c["osm_ways"],round(775947+c["e"],2),round(592127+c["n"],2))
start=route[0]["from"]
for x,y in [(776971,591498.898),(775459,591620),(776277,592803),(775935,592436)]:
 p=Point(x,y)
 e=min(edges.values(),key=lambda e:LineString(e["geometry"]).distance(p))
 print(x,y,e["id"],round(LineString(e["geometry"]).distance(p),2),e["attrs"]["highway"]["v"])
 for end in (e["from"],e["to"]):
  if not nx.has_path(G,start,end): print("no path",end);continue
  path=nx.shortest_path(G,start,end,weight="length")
  ways=[edges[G[a][z]["id"]]["osm_way"] for a,z in zip(path,path[1:])]
  print(end,round(nx.path_weight(G,path,"length")),list(dict.fromkeys(ways)),[r["id"] for r in read("turn_restrictions")["restrictions"] if r["from_way"] in ways])
files=sorted(p for p in d.rglob("*") if p.is_file())
print("derived",len(files),sum(p.stat().st_size for p in files))
with Path(__file__).with_name("sha256.txt").open("w") as f:
 for p in files:print(hashlib.sha256(p.read_bytes()).hexdigest(),p,file=f)
