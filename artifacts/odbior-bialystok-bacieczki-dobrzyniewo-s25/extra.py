import json,struct
from pathlib import Path
a=Path(__file__).parent
doc=json.loads((a/'control_cameras.json').read_bytes())
pts=json.loads((Path('Data/Regions')/doc['region']/'route_start.json').read_bytes())['points_en']
buf=(a/'heightmap_2049.r16').read_bytes()
for name,i,j in [('qa-south',17,1),('qa-bridge',24,58),('qa-return',79,49),('qa-north',1051,1069),('qa-kerb',739,763)]:
 x,y=pts[i];u,v=pts[j]
 h=109+30*struct.unpack_from('<H',buf,2*(round(1024-y)*2049+round(1024+x)))[0]/65535
 doc['cameras'].append(dict(id=name,type='persp',pos=[x,y,h+(8 if name=="qa-south" else 2.5)],look_at=[u,v,h+1],fov_deg=60,note='WORKING_VALUE QA on route sample '+str(i)))
(a/'extra.json').write_text(json.dumps(doc,indent=1))

