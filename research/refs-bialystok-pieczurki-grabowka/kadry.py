from teren import *
import requests,time,re
from shapely.geometry import Point
s=requests.Session()
s.headers['User-Agent']='RoadReference/1.0'
inv=pyproj.Transformer.from_crs(2180,4326,always_xy=True).transform
raw=Path('Data/raw/refs/refs-bialystok-pieczurki-grabowka')
allpic={}
for x,y in [(60,570),(270,435),(460,302),(552,265),(612,454),(620,690),(400,50),(195,60),(200,700),(430,650),(720,725)]:
 lon,lat=inv(783115+x*2.56,595199-y*2.56)
 time.sleep(.55)
 r=s.get('https://api.kartaview.org/2.0/photo/',params=dict(lat=lat,lng=lon,radius=500),timeout=20).json()['result']['data']
 for v in r:
  e,n=t(float(v['lng']),float(v['lat']))
  if b.contains(Point(e,n)) and v.get('fileurlProc') and v.get('projection','PLANE')=='PLANE':
   allpic[v['id']]=[round(e),round(n),v['fileurlProc'],(v.get('user') or {}).get('username'),v.get('shotDate'),v.get('heading'),v['sequenceId'],v['sequenceIndex']]
 print(x,len(r),len(allpic))
(raw/'kv.json').write_text(json.dumps(allpic))
print(list(allpic.values())[:1])

