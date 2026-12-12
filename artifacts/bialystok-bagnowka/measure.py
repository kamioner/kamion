import json,numpy as np
from pathlib import Path
d=Path("Data/Regions/bialystok-bagnowka")
g=json.loads((d/"roads.graph.json").read_bytes())
pts=np.unique([p for e in g["edges"] if str(e["osm_way"])=="558751009" for p in e["geometry"]],axis=0)
a=pts-pts.mean(0)
x,y,k=np.linalg.lstsq(np.c_[2*a,np.ones(len(a))],(a*a).sum(1),rcond=None)[0]
print(len(pts), "R axis LS m",np.sqrt(k+x*x+y*y),"center",pts.mean(0)+[x,y])
print(len(g["edges"]),len(json.loads((d/"buildings.geojson").read_bytes())["features"]))
for side,key,val in [('N','y',597247),('S','y',595199),('W','x',781067),('E','x',783115)]:
 nodes=[n for n in g["nodes"] if n.get("boundary") and n[key]==val]
 print(side,len(nodes))
 for n in nodes:print(n["id"],n["x"],n["y"])
