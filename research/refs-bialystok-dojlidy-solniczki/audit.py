from pathlib import Path
import pyproj,json,csv,osmium,math
from shapely.geometry import box,LineString,shape
from shapely.ops import transform
p=Path(__file__).parent
b=box(781067,584959,783115,587007)
t=pyproj.Transformer.from_crs(4326,2180,always_xy=True).transform
print(pyproj.Transformer.from_crs(2180,4326,always_xy=True).transform_bounds(*b.bounds))
for f in Path("Data/raw/refs/bialystok-open-data").glob("*.geojson"):
 a=[i["properties"] for i in json.loads(f.read_bytes())["features"] if i["geometry"] and transform(t,shape(i["geometry"])).intersects(b)]
 if a:print(f.name,len(a),str(a[0])[:200])
roads=csv.writer((p/'osm.csv').open('w',encoding='utf8',newline=''))
roads.writerow(['type','id','tags','geometry_2180'])
from shapely.geometry import Point
class H(osmium.SimpleHandler):
 def node(self,n):
  if 23.195<n.location.lon<23.229 and 53.054<n.location.lat<53.075 and any(k in n.tags for k in ['barrier','traffic_sign','highway','crossing','maxweight']):
   g=Point(t(n.location.lon,n.location.lat))
   if b.contains(g):roads.writerow(['node',n.id,'|'.join(f'{k}={v}' for k,v in n.tags),g.wkt])
 def way(self,w):
  if not any(k in w.tags for k in ['highway','landuse','barrier','building']):return
  if not any(23.19<n.lon<23.235 and 53.05<n.lat<53.08 for n in w.nodes):return
  g=LineString([t(n.lon,n.lat) for n in w.nodes]).intersection(b)
  if not g.is_empty:roads.writerow(['way',w.id,'|'.join(f'{k}={v}' for k,v in w.tags),g.wkt])
H().apply_file('Data/raw/osm/podlaskie-261108.osm.pbf',locations=True)

