from teren import *
import sys,datetime
sys.path.insert(0,'tools/refs')
import mapillary_fetch as m
m.USER_AGENT='RoadReference/1.0'
m.FIELDS=m.FIELDS.replace('2048','1024')
raw=Path('Data/raw/refs/refs-bialystok-pieczurki-grabowka')
c=m.MapillaryClient(m.resolve_token())
try:
 rows=list({v["id"]:v for i in range(4) for j in range(4) for v in c.images_in_bbox((23.2335+i*.0082,53.1272+j*.0049,23.2417+i*.0082,53.1321+j*.0049))}.values())
except Exception as ex:
 print(type(ex).__name__);exit(1)
pics=[]
for v in rows:
 x,y=m.record_lonlat(v)
 if x and not v.get('is_pano') and v.get('thumb_1024_url'):
  e,n=t(x,y)
  if 783115<e<785163 and 593151<n<595199:pics.append((e,n,v))
print(len(rows),len(pics))
if not pics:exit(1)
im=Image.new('RGB',(800,800));d=ImageDraw.Draw(im)
for e,n,v in pics:d.point(tuple(round(z/2.56) for z in xy(e,n)),'white')
im.save(a/'coverage.png')
print([(k,sum(bool(v.get(k)) for v in rows)) for k in rows[0]])
print([m.record_lonlat(v) for v in rows[:5]])

import requests,time
s=requests.Session()
s.headers['User-Agent']=m.USER_AGENT
out=[]
def save(i,url,src,author,lic,date,e,n,az,link):
 dest=raw/(str(i)+'.jpg')
 if not dest.exists():
  time.sleep(.65)
  try:
   r=s.get(url,timeout=25)
   if not r.ok:print(i,r.status_code);return
   dest.write_bytes(r.content)
  except requests.RequestException:return
 out.append([i,link,src,author,lic,date,round(e,1),round(n,1),az or 'UNVERIFIED'])
for e,n,v in pics:
 save(v['id'],v['thumb_1024_url'],'Mapillary',v['creator']['username'],'CC BY-SA 4.0',datetime.datetime.fromtimestamp(v['captured_at']/1000,datetime.timezone.utc).date().isoformat(),e,n,v.get('compass_angle'),'https://www.mapillary.com/app/?pKey='+v['id'])
for v in json.loads((a/'px.json').read_bytes())['features']:
 z=v['properties']
 save(v['id'],v['assets']['sd']['href'],'Panoramax',z['geovisio:producer'],z['license'],z['datetime'][:10],*t(*v['geometry']['coordinates']),z['view:azimuth'],v['assets']['hd']['href'])
import re
for v in json.loads((a/'wiki.json').read_bytes())['query']['geosearch']:
 e,n=t(v['lon'],v['lat'])
 if not (783115<e<785163 and 593151<n<595199):continue
 i=v['pageid']
 time.sleep(.6)
 z=s.get('https://commons.wikimedia.org/w/api.php',params=dict(action='query',format='json',pageids=i,prop='imageinfo',iiprop='url|extmetadata',iiurlwidth=960)).json()['query']['pages'][str(i)]['imageinfo'][0]
 meta=lambda k:re.sub('<[^>]*>','',z['extmetadata'].get(k,{}).get('value',''))
 print(i,meta('LicenseShortName'),meta('Artist')[:35])
 if 'by' in meta('LicenseShortName').lower() or 'cc0' in meta('LicenseShortName').lower():
  save(i,z['thumburl'],'Commons',meta('Artist'),meta('LicenseShortName'),('2008-05-22' if i==5343774 else meta('DateTimeOriginal')[:10]),e,n,meta('GPSImgDirection'),'https://commons.wikimedia.org/?curid='+str(i))
(a/'foto.json').write_text(json.dumps(out))
print(len(out))
