from pathlib import Path
import math,json,struct
a=Path(__file__).parent
root=a/'tmp'
r=Path('Data/Regions/bialystok-bagnowka')
def read(p):return json.loads(p.read_bytes())
doc=read(root/r/'generated/control_cameras.json')
t=read(r/'terrain.json')['encoding']
raw=(root/t['file']).read_bytes()
for src in read(r/'control_cameras_place.authored.json')['cameras']:
 c=next(v for v in doc['cameras'] if v['id']==src['id'])
 x,y=src['pos_en']
 assert max(abs(x),abs(y))<=1024
 z=round(t['offset_m']+t['scale_m_per_unit']*struct.unpack_from('<H',raw,2*((1024-y)*2049+1024+x))[0]+src['eye_m'],3)
 h=math.radians(src['heading_deg'])
 c.update(pos=[x,y,z],look_at=[round(x+100*math.sin(h),3),round(y+100*math.cos(h),3),z])
 print(c['id'],c['pos'])
(a/'kamery.json').write_text(json.dumps(doc,indent=1),encoding='utf8')
