from extract import *
from shapely.wkt import loads
import sys,time,requests
sys.path.insert(0,'tools/refs')
import mapillary_fetch as m
m.USER_AGENT='Urban-reference-study/1.0'
raw=Path('Data/raw/refs')/d.name
roads=list(csv.reader(open(d/'osm.csv',encoding='utf8')))[1:]
names=['Kuronia','Suchowolca','Zabłudowska','Stoczni Gdańskiej','Dojlidy Górne','Grabowa','Eliasza']
lines=[g.MultiLineString([loads(s) for i,n,t,s in roads if i.startswith('w') and n.endswith(k) and 'highway=' in t]).intersection(b) for k in names]
if __name__=='__main__':
 box=g.MultiPoint([U(*x) for x in b.exterior.coords]).bounds
 url=next(json.loads(l)['page_url'] for l in open(raw.parent/'bialystok-open-data/manifest.jsonl',encoding='utf8') if 'drogi_osie' in l)
 try:
  z=requests.get(url+'/query',params=dict(geometry=','.join(map(str,box)),geometryType='esriGeometryEnvelope',inSR=4326,outSR=4326,outFields='*',f='geojson',spatialRel='esriSpatialRelIntersects'),headers={'User-Agent':m.USER_AGENT},timeout=10).json()
  print(len(z['features']),z['features'][0]['properties'])
  (raw/'um.json').write_text(json.dumps(z))
 except Exception as e: print(type(e))
 c=m.MapillaryClient(m.resolve_token(),cache_dir=raw,retries=2)
 try:r=c.images_in_bbox(box)
 except Exception as e:print(type(e));quit()
 print(len(r))
 records={str(x['id']):x for x in r}
 for row in csv.DictReader(open(d/'manifest.csv',encoding='utf8')):
  f=raw/row['plik']
  if not f.exists():
   c.download(records[f.stem]['thumb_2048_url'],f)
   time.sleep(.5)
  assert m.hashlib.sha256(f.read_bytes()).hexdigest()==row['sha256'],f.name
