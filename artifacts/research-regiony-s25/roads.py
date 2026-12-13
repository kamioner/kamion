from photos import *
import osmium
from collections import defaultdict
from shapely.geometry import LineString,box
from shapely.strtree import STRtree
tiles=[box(*r[1:]) for r in R.values()]
tree=STRtree(tiles)
keys=list(R)
out=defaultdict(list)
class Roads(osmium.SimpleHandler):
 def node(self,n):
  t=n.tags
  if t.get('railway')=='level_crossing' or t.get('barrier') in ('gate','lift_gate') or t.get('highway') in ('traffic_signals','mini_roundabout','stop') or t.get('maxweight') or t.get('maxheight'):
   from shapely.geometry import Point
   self.save(n,Point(*T.transform(n.location.lon,n.location.lat)),'n')
 def way(self,w):
  t=w.tags
  if not (t.get('highway') in 'motorway motorway_link trunk trunk_link primary primary_link secondary secondary_link tertiary tertiary_link unclassified residential service living_street construction'.split() or t.get('landuse') in ('industrial','farmyard','commercial','retail','quarry') or t.get('building') in ('warehouse','industrial','church','school','train_station','fire_station','hospital','water_tower') or t.get('railway')=='rail' or t.get('bridge')=='yes'):return
  pts=[(n.lon,n.lat) for n in w.nodes if n.location.valid()]
  if len(pts)<2 or not (21.9<pts[0][0]<24 and 52.75<pts[0][1]<54):return
  self.save(w,LineString(list(zip(*T.transform(*zip(*pts))))),'w')
 def save(self,o,g,p):
  for j in tree.query(g,predicate='intersects'):
   h=g.intersection(tiles[j])
   tags={t.k:t.v for t in o.tags if t.k in 'highway name ref lanes maxspeed maxweight maxheight maxwidth maxlength hgv access oneway junction bridge railway barrier landuse building surface construction'.split()}
   out[keys[j]].append([p+str(o.id),tags,h.wkt])
Roads().apply_file('Data/raw/osm/podlaskie-261108.osm.pbf',locations=True,idx='flex_mem')
(D/'roads.json').write_text(json.dumps(out,ensure_ascii=False),'utf8')
print(len(out),sum(map(len,out.values())))
