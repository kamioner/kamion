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
 pts=[]
 for x in r:
  if m.record_lonlat(x) and x.get('thumb_2048_url'):
   pt=g.Point(T(*m.record_lonlat(x)))
   if b.contains(pt):pts.append((pt,x))
 out=[]
 for k,line in zip(names,lines):
  pool=[(p,x) for p,x in pts if p.distance(line)<19]
  print(k,round(line.length),len(pool))
  for j in range(5):
   if not pool:break
   p,x=max(pool,key=lambda a:min([a[0].distance(o) for o in out]+[3000])+a[1]['captured_at']/1e10-2*a[0].distance(line))
   if out and min(p.distance(o) for o in out)<48:break
   out.append(p)
   f=raw/(x['id']+'.jpg')
   try:
    if not f.exists():c.download(x['thumb_2048_url'],f);time.sleep(.35)
   except Exception:continue
   with open(raw/'list','a') as h:h.write(json.dumps([k,round(p.x),round(p.y),m.make_entry(x,m.hashlib.sha256(f.read_bytes()).hexdigest(),[])])+'\n')
