import osmium as o,pyproj,json,csv,glob,shapely as s
from shapely.ops import transform
from pathlib import Path
r=Path(__file__).parent
t=pyproj.Transformer.from_crs(4326,2180,always_xy=True).transform
b=s.box(772875,597247,774923,599295)
f=open(r/'osm.csv','w',encoding='utf8',newline='')
w=csv.writer(f)
w.writerow(['id','tagi','WKT_2180'])
def add(k,g,d):
 if b.intersects(g):w.writerow([k,json.dumps(d,ensure_ascii=False),s.to_wkt(g.intersection(b),rounding_precision=2)])
for x in glob.glob('Data/raw/mapillary/*/manifest.jsonl'):
 for line in open(x,encoding='utf8'):
  j=json.loads(line)
  if b.contains(s.Point(*t(j['lon'],j['lat']))):print(x,j['id'])
for x in json.load(open('Data/raw/refs/bialystok-open-data/drogi_osie.geojson',encoding='utf8'))['features']:
 g=transform(t,s.geometry.shape(x['geometry']))
 add('miasto',g,x['properties'])
p=o.FileProcessor('Data/raw/osm/podlaskie-261108.osm.pbf').with_locations()
for x in p.with_filter(o.filter.KeyFilter('highway','barrier','traffic_sign','landuse','amenity','building','restriction','industrial','man_made')):
 if x.is_relation():continue
 a=x.location if x.is_node() else x.nodes[0].location
 if not (23.06<a.lon<23.14 and 53.15<a.lat<53.21):continue
 if x.is_node():add('n'+str(x.id),s.Point(*t(a.lon,a.lat)),dict(x.tags))
 else:add('w'+str(x.id),s.LineString([t(n.lon,n.lat) for n in x.nodes]),dict(x.tags))

