from scan import *
from pyproj.enums import TransformDirection
for x in [773131,773643,774155,774667]:
 for y in [599551,600063,600575,601087]:
  lon,lat=T.transform(x,y,direction=TransformDirection.INVERSE)
  try:
   r=requests.get('https://api.kartaview.org/2.0/photo/',params=dict(lat=lat,lng=lon,radius=500),headers={'User-Agent':m.USER_AGENT},timeout=6)
   b=r.json()
   print(x,y,r.status_code,b['status'] if x==773131 and y==599551 else b['status'].get('apiCode'),len(b['result']['data']),flush=True)
   if r.status_code==429:quit()
  except Exception as e: print(r.status_code,type(e).__name__);quit()
  time.sleep(1)
