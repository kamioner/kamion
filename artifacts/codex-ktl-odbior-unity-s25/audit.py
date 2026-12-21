import csv, sys, struct, json
from pathlib import Path
from ktl import schema, grid, heights
from regions import REGIONS
import numpy as np

source, out = map(Path, sys.argv[1:])
cells = {}
for r in csv.DictReader((out/'read.csv').open()):
    i,j = grid.parse_id(r['id'])
    if r['result']=='OK':
        cells[i,j]=r['id']
    else:
        print('v1',r['id'],grid.bbox_ij(i,j)[:2])
scenes = {grid.lattice_of_bbox(v.bbox): k for k,v in REGIONS.items()
          if not k.startswith('podlaskie-') and grid.lattice_of_bbox(v.bbox) in grid.named_scene_cells()}
def load(k):
    return schema.decode((source/(cells[k]+'.ktl')).read_bytes())
routes=[]
for (x,y),name in scenes.items():
    for dx,dy in [(1,0),(-1,0),(0,1),(0,-1)]:
        chain=[(x+n*dx,y+n*dy) for n in range(1,7)]
        if all(k in cells for k in chain):
            routes.append((name,chain))
print('routes',len(routes))
m=json.loads((out/'manifest.json').read_bytes())['tiles']
routes.sort(key=lambda r:sum(m[cells[k]]['counts']['graph'] for k in r[1]),reverse=True)
name,chain=routes[0]
print(name, [cells[k] for k in chain])
prev=None
for k in chain:
    h,s=load(k)
    z,_=heights.unpack(s[4][2],h.base_evrf_cm)
    if prev is not None:
        a,b={(1,0):(prev[:,-1],z[:,0]),(-1,0):(prev[:,0],z[:,-1]),
             (0,1):(prev[0],z[-1]),(0,-1):(prev[-1],z[0])}[k[0]-last[0],k[1]-last[1]]
        d=abs(a-b)
        print(cells[last],cells[k],d.count(),d.max(),int((d>0).sum()),int((a.mask!=b.mask).sum()))
    prev,last=z,k
used=set()
def pick(kind,k,value):
    used.add(k)
    print(kind,cells[k],grid.bbox_ij(*k)[:2],value)
for scene,path in routes:
    if path[0] not in used:
        pick('styk',path[0],scene)
        if len(used)==2: break
scores={}
for k in sorted(cells)[::12]:
    h,s=load(k)
    data=s[3][2]
    off=4
    area=np.zeros(256)
    for _ in range(s[3][1]):
        _,mat,_,_,rings=struct.unpack_from('<QBBHI',data,off)
        off+=16
        for ring in range(rings):
            n,=struct.unpack_from('<I',data,off)
            off+=4
            x,y=np.frombuffer(data,'<u2',2*n,off).astype('int64').reshape(-1,2).T
            off+=4*n
            area[mat]+=abs(x@np.roll(y,1)-y@np.roll(x,1))*(-1 if ring else 1)
    assert off==len(data)
    scores[k]=area/area.sum()
for mat,count in [(1,4),(2,3),(5,1)]:
    choices=[k for k in scores if k not in used and (mat!=1 or 0<m[cells[k]]['counts']['buildings']<100)]
    for k in sorted(choices,key=lambda k:-scores[k][mat])[:count]:
        pick(mat,k,scores[k][mat])
