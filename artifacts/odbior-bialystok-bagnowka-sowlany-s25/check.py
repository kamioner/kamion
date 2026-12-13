import json,sys,math,pathlib
sys.path.insert(0,str(pathlib.Path.cwd()))
from tools.worldgen.qa import route_obstacles as q
rid='bialystok-bagnowka-sowlany'
old=q._surface_z
def check(s,t,p,z):
 v=old(s,t,p,z)
 if v is None: print("missing",p,p+[784139,596223])
 return v
q._surface_z=check
print(q.run_tile(rid,[]))
root=pathlib.Path("Data/Regions")/rid
route=json.loads((root/"route_start.json").read_text())
for c in json.loads((root/"generated/road_consistency_qa.json").read_text())["cases"]:
 key=c["chain"][2:]
 print(key,"on exported route",key in route["edge"],"nearest sample m",round(min(math.dist((c["e"],c["n"]),p[:2]) for p in route["points_en"]),2))
