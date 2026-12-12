from kv import *
def street(k):
 from shapely.geometry import Point
 p=Point(*centers[k])
 lon,lat=T.transform(p.x,p.y,direction='INVERSE')
 res=S.post('https://api.kartaview.org/1.0/list/nearby-photos/',data=dict(lat=round(lat,6),lng=round(lon,6),radius=1450),timeout=10)
 res.raise_for_status()
 out=[]
 for r in res.json()['currentPageItems']:
  m=re.fullmatch(r'(storage\d+)/(files/photo/.*jpg)',r.get('name',''))
  if not m:continue
  url=f'https://{m[1]}.openstreetcam.org/{m[2]}'
  a,b=T.transform(float(r['lng']),float(r['lat']))
  out.append(['kv'+str(r['id']),round(a,1),round(b,1),f"https://kartaview.org/details/{r['sequence_id']}/{r['sequence_index']}/track-info",url,r.get('username') or 'KartaView #'+str(r['sequence_id']),'CC BY-SA 4.0','https://creativecommons.org/licenses/by-sa/4.0/',r.get('shot_date') or 'UNVERIFIED'])
 (D/(k+'.extra')).write_text(json.dumps(out))
if __name__=='__main__':
 from pano import pool,inside
 P=pool()
 last=0
 for k in R:
  if sum(inside(k,a) for a in P.values())>=15:continue
  if time.time()-last>8 and not (D/(k+'.photo')).exists():
   try:fetch(k)
   except Exception:pass
   last=time.time()
  if not (D/(k+'.extra')).exists():
   try:street(k)
   except Exception as e: print(k,str(e)[:80])
   time.sleep(.15)
 print(sum(len(json.loads(f.read_text())) for f in D.glob('*.extra')))

