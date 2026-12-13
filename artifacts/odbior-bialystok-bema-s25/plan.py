from pathlib import Path
import csv,json
import numpy as np
from PIL import Image,ImageDraw
out=Path(__file__).parent
reg=Path('Data/Regions/bialystok-bema/generated')
cams=json.loads((reg/'control_cameras.json').read_bytes())['cameras']
roads=list(csv.DictReader(open('research/refs-bialystok-bema/drogi.csv',encoding='utf8')))
chunks=json.loads((reg/'world_manifest.json').read_bytes())['chunks']
for i in [1,2,6]:
 c=cams[i]
 x,y,_=c['pos']
 im=Image.new('RGB',(960,520),'#172735')
 d=ImageDraw.Draw(im)
 for chunk in chunks:
  b=chunk['bounds_local_m']
  if not (b['e_min']-80<x<b['e_max']+80 and b['n_min']-80<y<b['n_max']+80):continue
  f=open(out/'scratch'/chunk['file'],'rb')
  f.seek(12)
  g=json.loads(f.read(int.from_bytes(f.read(4),'little')+4)[4:])
  f.read(8)
  buf=f.read()
  def arr(k,n):
   a=g['accessors'][k]
   v=g['bufferViews'][a['bufferView']]
   return np.frombuffer(buf,{5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']],a['count']*(3 if a['type']=='VEC3' else 1),v.get('byteOffset',0)+a.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,n)
  for m in g['meshes']:
   for p in m['primitives']:
    mat=g['materials'][p['material']]['name']
    color=next((v for k,v in [('road_','#879aab'),('sidewalk','#496371'),('marking_white','#fff5dc')] if mat.startswith(k)),None)
    if not color:continue
    pts=arr(p['attributes']['POSITION'],3)[:,[0,2]]
    tris=((pts+[x,-y])* -3+[720,280])[arr(p['indices'],3)]
    for t in tris[np.any((abs(tris-[720,280])<242).all(2),axis=1)]:
     d.polygon(list(map(tuple,t)),fill=color)
 im.paste('#172735',(0,0,480,520))
 left=im.crop((0,0,480,520))
 ld=ImageDraw.Draw(left)
 for r in roads:
  pts=[tuple(map(float,q.split(','))) for q in r['xy'].split()]
  if len(pts)>1:
   ld.line([(240+3*(e-775947-x),280-3*(n-592127-y)) for e,n in pts],fill='#577481' if r['highway'] in ['footway','path','cycleway','steps'] else '#d3e2e8',width=2)
 im.paste(left,(0,0))
 im.paste('#172735',(0,0,960,40))
 d.text((16,12),c['id']+'    |    OSM  (c) OpenStreetMap contributors, ODbL 1.0')
 d.text((492,12),'GLB High   /   offline   /   160 x 160 m   /   N up')
 for u in [240,720]:d.ellipse((u-5,275,u+5,285),fill='orange')
 im.save(out/(c['id']+'.png'))


