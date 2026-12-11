import osmium as o, pyproj, json, rasterio, csv, hashlib
from shapely.geometry import LineString,box,shape
from shapely.ops import transform
from pathlib import Path
from PIL import Image,ImageDraw
from rasterio.merge import merge
p=Path(__file__).parent
a=Path('artifacts/research-bialystok-pieczurki-grabowka-s25')
b=box(783115,593151,785163,595199)
t=pyproj.Transformer.from_crs(4326,2180,always_xy=True).transform
def xy(x,y):return round(x-783115),round(595199-y)
def main():
 files=json.loads(Path('Data/SourceManifests/wave-offline-orto-bialystok-pieczurki-grabowka.json').read_bytes())['files']
 for f in files:assert hashlib.sha256(Path(f['local_path']).read_bytes()).hexdigest()==f['sha256']
 im=Image.fromarray(merge([rasterio.vrt.WarpedVRT(rasterio.open(f['local_path']),src_crs='EPSG:2180',crs='EPSG:2180') for f in files],bounds=b.bounds,res=.25,indexes=[1,2,3])[0].transpose(1,2,0))
 im.save(a/'orto.jpg',quality=95)
 im=im.resize((2048,2048));d=ImageDraw.Draw(im)
 with (p/'osm.csv').open('w',encoding='utf8',newline='') as h:
  w=csv.writer(h);w.writerow(['typ','id','tagi','WKT_2180','szew'])
  class H(o.SimpleHandler):
   def node(self,n):
    if any(k in n.tags for k in ['highway','traffic_sign','barrier','public_transport','maxweight','maxheight']):
     from shapely.geometry import Point
     g=Point(*t(n.location.lon,n.location.lat))
     if b.contains(g):w.writerow(['n',n.id,json.dumps(dict(n.tags),ensure_ascii=False),g.wkt,''])
   def way(self,r):
    if 'highway' not in r.tags and r.id not in [764576064,686846915,686846911] and 'building' not in r.tags:return
    q=[(n.lon,n.lat) for n in r.nodes if n.location.valid()]
    if len(q)<2 or not any(23.22<x<23.28 and 53.12<y<53.16 for x,y in q):return
    l=LineString([tuple(round(z,2) for z in t(*v)) for v in q])
    if not b.intersects(l):return
    w.writerow(['w',r.id,json.dumps(dict(r.tags),ensure_ascii=False),l.wkt,l.intersection(b.boundary).wkt])
    if r.tags.get('highway','') in ['primary','secondary','tertiary','trunk','residential','unclassified','service','primary_link','secondary_link'] or 'highway' not in r.tags and 'building' not in r.tags:d.line([xy(*v) for v in l.coords],'yellow' if 'highway' in r.tags else 'red',2)
  H().apply_file('Data/raw/osm/podlaskie-261108.osm.pbf',locations=True)
 for f in Path('Data/raw/refs/bialystok-open-data').glob('*.geojson'):
  g=[transform(t,shape(v['geometry'])) for v in json.loads(f.read_bytes())['features'] if v['geometry']]
  g=[v.intersection(b) for v in g if v.intersects(b)]
  if g:print(f.name,len(g),str(g[0])[:100])
  if f.stem=='drogi_osie':(p/'miasto.wkt').write_text(''.join(v.wkt+'\n' for v in g))
 im.resize((800,800)).save(a/'plan.png')
if __name__=='__main__':main()

