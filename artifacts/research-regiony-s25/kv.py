from audit import *
def focal(k):
 x,y=centers[k]
 from shapely.geometry import Point
 a=lines(k)
 i,t,l=min(a,key=lambda r:(classes.index(r[1]['highway']),r[2].distance(Point(x,y))-.2*r[2].length))
 p=l.interpolate(.5,normalized=True)
 return p
def query(k):
 p=focal(k)
 lon,lat=T.transform(p.x,p.y,direction='INVERSE')
 res=S.get('https://api.kartaview.org/2.0/photo/',params=dict(lat=round(lat,6),lng=round(lon,6),radius=500),timeout=10)
 if not res.ok:print(res.status_code);return
 data=res.json()['result']['data']
 out=[]
 for r in data:
  if r.get('status','active')!='active' or r.get('visibility','public')!='public' or r.get('autoImgProcessingResult')=='BLURRED' or r.get('projection','PLANE')!='PLANE':continue
  url=r.get('fileurlProc') or r.get('fileurl')
  if not url or '{{' in url:continue
  a,b=T.transform(float(r['lng']),float(r['lat']))
  u=r.get('user') or {}
  out.append(['kv'+str(r['id']),round(a,1),round(b,1),f"https://kartaview.org/details/{r['sequenceId']}/{r['sequenceIndex']}/track-info",url,u.get('username') or u.get('name') or 'KartaView #'+str(r['sequenceId']),'CC BY-SA 4.0','https://creativecommons.org/licenses/by-sa/4.0/',r.get('shotDate') or 'UNVERIFIED'])
 print(k,len(data),len(out))
 (D/(k+'.kv')).write_text(json.dumps(out))
if __name__=='__main__':
 for k in list(R)[:int(sys.argv[1])]:
  if not (D/(k+'.kv')).exists():
   try:query(k)
   except Exception as e: print(str(e)[:80])
   time.sleep(.25)
