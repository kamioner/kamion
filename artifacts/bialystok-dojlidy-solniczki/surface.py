import sys,json
from pathlib import Path
ev=Path(__file__).resolve().parent
lab=ev/'lab'
sys.path.insert(0,str(lab/'tools/worldgen/qa'))
import route_obstacles as q
fn=q._surface_z
def check(s,t,p,z):
    a=fn(s,t,p,z)
    if a is None:
        print('missing',p)
    return a
q._surface_z=check
print(q.run_tile(ev.name,[]))
import shapely
pts=q.tile_routes(ev.name,[])[0][1]
seg=shapely.LineString(pts[757:759]).buffer(1.2,cap_style='flat')
print(seg)
for f in (lab/'Data/raw/derived'/ev.name/'world').glob('chunk_*_*.glb'):
    if f.name.endswith('.low.glb'):continue
    for kind,label,tris in q.classify(q.read_glb(f))[1]:
        if 'curb' not in label:continue
        for t in tris[shapely.intersects(shapely.polygons(tris[:,:,:2]),seg)][:5]:print(t)
