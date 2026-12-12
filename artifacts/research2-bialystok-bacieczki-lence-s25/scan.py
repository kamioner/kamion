from tools.refs import mapillary_fetch as m
from pyproj import Transformer
from collections import Counter
import json,requests,time
from pathlib import Path
out=Path(__file__).parent
m.USER_AGENT='RoadLandscapeStudy/1.0'
T=Transformer.from_crs(4326,2180,always_xy=True)
box=(23.086097,53.187696,23.118442,53.207120)
def scan():
 c=m.MapillaryClient(m.resolve_token(),retries=0)
 data=c.images_in_bbox(box)
 rows={}
 for d in data:
  if not d.get('computed_geometry'):continue
  x,y=T.transform(*d['computed_geometry']['coordinates'])
  if 772875<=x<=774923 and 599295<=y<=601343:rows[d['id']]=[x,y,d]
 print(len(data),len(rows),Counter(i[2]['sequence'] for i in rows.values()).most_common(10))
 return rows
if __name__=='__main__':
 try:
  rows=scan()
  (out/'points.json').write_text(json.dumps([[x,y,d['id'],d['sequence']] for x,y,d in rows.values()]))
 except Exception as e:print(type(e).__name__,str(e)[:50] if isinstance(e,m.MapillaryError) else '')
