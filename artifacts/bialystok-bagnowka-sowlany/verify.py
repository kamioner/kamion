import sys,json,pathlib
from tools.worldgen.qa import route_obstacles as q
rid='bialystok-bagnowka-sowlany'
old=q._surface_z
def check(s,t,p,z):
 v=old(s,t,p,z)
 if v is None: print("missing",p,p+[784139,596223])
 return v
q._surface_z=check
print(q.run_tile(rid,[]))
import osmium
class Ways(osmium.SimpleHandler):
 def way(self,w):
  if w.id in [764576064,686846915,1306805778,986449114,986449116,986449117,563427771,986449127,986449125,81710303,305071598,305071609]:
   print(w.id,w.version,{k:v for k,v in w.tags if k in ['highway','access','barrier','motor_vehicle','hgv','surface','width','maxweight','service','landuse','oneway']})
Ways().apply_file(str(next(pathlib.Path("Data/raw/osm").glob("*.pbf"))))
