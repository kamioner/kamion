import osmium as o,json,pyproj,shapely.geometry as g,shapely.ops as ops,csv
from pathlib import Path
p=Path(__file__).parent
tr=pyproj.Transformer.from_crs(4326,2180,always_xy=True).transform
b=g.box(772875,599295,774923,601343)
w=[]
class H(o.SimpleHandler):
 def way(self,x):
  if not x.tags.get('highway'):return
  pts=[(n.lon,n.lat) for n in x.nodes]
  if not any(23.05<a<23.15 and 53.16<c<53.24 for a,c in pts):return
  l=ops.transform(tr,g.LineString(pts)).intersection(b)
  if l.is_empty:return
  w.append((round(l.length,1),x.id,json.dumps(dict(x.tags)),l))
 def node(self,x):
  if x.tags.get("barrier") or x.tags.get("ford") or x.tags.get("highway") or x.tags.get("traffic_sign"):
   if 23.086<x.lon<23.119 and 53.187<x.lat<53.208 and b.contains(g.Point(*tr(x.lon,x.lat))):print(x.id,tr(x.lon,x.lat),dict(x.tags))
H().apply_file('Data/raw/osm/podlaskie-261108.osm.pbf',locations=True)
with (p/'drogi.csv').open('w',encoding='utf8',newline='') as f:
 c=csv.writer(f);c.writerow(['way','m','tags','seam_EN','WKT_2180'])
 for m,i,t,l in sorted(w,reverse=True):
  s=l.intersection(b.boundary)
  c.writerow([i,m,t,'' if s.is_empty else s.wkt,l.wkt]);print(i,m,t,'' if s.is_empty else s)
for n in ['drogi_osie','sciezki_rowerowe','lasy']:
 print(n,sum(ops.transform(tr,g.shape(x['geometry'])).intersects(b) for x in json.load(open('Data/raw/refs/bialystok-open-data/'+n+'.geojson',encoding='utf8'))['features'] if x['geometry']))

