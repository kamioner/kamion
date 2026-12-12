import hashlib,json
from pathlib import Path
import numpy as np
a=Path(__file__).resolve().parent
r=a/'scratch/run'
d=Path('Data/Regions')/a.name
def read(p): return json.loads(p.read_text(encoding='utf8'))
def check(p,h):
    assert hashlib.sha256(p.read_bytes()).hexdigest()==h,p
    return p.stat().st_size
for f,h in read(d/'build_manifest.json')['sha256'].items():
    check(r/read(d/'terrain.json')['encoding']['file'] if f.startswith('heightmap') else d/f,h)
o=read(d/'ortho.json')
check(r/o['file'],o['sha256'])
chunks=read(a/'generated/world_manifest.json')['chunks']
for tier,items in [('High',chunks),('Low',[c['low'] for c in chunks])]:
    print(tier,len(items),sum(check(r/c['file'],c['sha256']) for c in items))
frames=read(a/'generated/streetscape_qa.json')['mesh_budget']['frame_estimate']
print('frames',len(frames),[max(f['tris_'+k] for f in frames) for k in ['high','low']],sum(f['tris_high']>2400000 or f['tris_low']>1050000 for f in frames))
route=read(d/'route_start.json')
p=np.array(route['points_en'])[:,:2]
print('way',list(dict.fromkeys(i.split(':')[0] for i in route['edge'])))
for step in [2,3]:
    u=p[step:-step]-p[:-2*step]
    v=p[2*step:]-p[step:-step]
    area2=np.abs(u[:,0]*v[:,1]-u[:,1]*v[:,0])
    radius=np.prod([np.linalg.norm(x,axis=1) for x in [u,v,u+v]],axis=0)/(2*np.maximum(area2,1e-10))
    i=radius.argmin()
    print('circle step',step,'min radius m',radius[i],'at',p[i+step]+[771851,590079])
print('west',[(w['id'],w['tags']['highway'],w['tags'].get('motor_vehicle')) for w in read(a/'osm.json') if '770827.0' in str(w['seams'])])

