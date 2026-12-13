import sys,json
from pathlib import Path
import numpy as np
import shapely
sys.path.insert(0,"tools/worldgen")
from qa import route_obstacles as qa
a=Path(__file__).parent
rid=a.name
pts=np.array(json.loads((a/"route-reverse.json").read_text())["points_en"])
S,_=qa.classify(p for f in sorted(Path("Data/raw/derived",rid,"world").glob("chunk_*_*.glb")) if not f.name.endswith(".low.glb") for p in qa.read_glb(str(f)) if p[0]=="road_collision")
tree=shapely.STRtree(shapely.polygons(S[:,:,:2]))
missing=[i for i,p in enumerate(pts) if qa._surface_z(S,tree,p,None) is None]
outside=np.where((abs(pts)>1024).any(axis=1))[0].tolist()
print("missing",missing,"outside",outside)
for i in missing: print(i,pts[i],pts[i]+[784139,588031])
assert missing==outside
