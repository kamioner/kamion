from pathlib import Path
import sys,json,hashlib,itertools
import numpy as np
root=Path.cwd()
sys.path.insert(0,str(root/'tools/worldgen'))
from qa import route_obstacles as q
rid=Path(__file__).parent.name
b=root/'Data/Regions'/rid
d=root/'Data/raw/derived'/rid
surface=q._surface_z
def trace(S,tree,p,z):
    result=surface(S,tree,p,z)
    if result is None: print("no_surface EN",p, "EPSG2180",np.array(p)+[777995,588031])
    return result
q._surface_z=trace
print(q.run_tile(rid,[]))
r=json.loads((b/'route_start.json').read_text())
ways=[int(k[1:].split(':')[0]) for k,_ in itertools.groupby(r['edge'])]
print(ways)
for t in json.loads((b/'turn_restrictions.json').read_text())['restrictions']:
    print(t['id'],'from-to on route',(t['from_way'],t['to_way']) in list(zip(ways,ways[1:])))
p=np.asarray(r['points_en'])
a,c,h=p[:-2],p[1:-1],p[2:]
length=lambda v: np.linalg.norm(v,axis=1)
v,w=c-a,h-c
radius=length(v)*length(w)*length(h-a)/np.maximum(2*abs(v[:,0]*w[:,1]-v[:,1]*w[:,0]),1e-12)
print("minimum 3-point circumradius m",radius.min(),c[radius.argmin()]+[777995,588031])
for low in (False,True):
    files=[f for f in (d/'world').glob('chunk*.glb') if f.name.endswith('.low.glb')==low]
    print('low',low,len(files),sum(f.stat().st_size for f in files))
print('derived bytes',sum(f.stat().st_size for f in d.rglob('*') if f.is_file()))
with Path(__file__).with_name('sha256.txt').open('w') as stream:
    for folder in (b,d):
        for f in sorted(folder.rglob('*')):
            if f.is_file(): print(hashlib.sha256(f.read_bytes()).hexdigest(),f.stat().st_size,f.relative_to(root),file=stream)
