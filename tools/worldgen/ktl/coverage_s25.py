"""Kontrola pełnej siatki węzłów zgodnie z terrain.mosaic_nodes."""
import functools, json, csv
import zlib
import numpy as np
import rasterio
from audit_s25 import e,tiles,out
from fetch_s25 import log

@functools.cache
def mask(path):
    with rasterio.open(path) as ds:
        assert ds.res==(1.,1.)
        x,y=ds.xy(0,0)
        assert abs(x-round(x))<1e-6 and abs(y-round(y))<1e-6
        z=ds.read(1)
        valid=np.isfinite(z)&(z>-9998)&(z!=ds.nodata)
        return round(x),round(y),ds.width,ds.height,zlib.compress(np.packbits(valid),1)

def gaps(t,extra=()):
    x,y,r,n=map(int,e.grid.bbox_of(t))
    valid=np.zeros((n-y+1,r-x+1),bool)
    missing=[]
    for k in sorted(e.needed_sheets((x,y,r,n)) | set(extra)):
        p=e.nmt_index().get(k)
        if not p:
            missing.append(k)
            continue
        a,b,w,h,data=mask(p)
        l,u=max(x,a),min(n,b)
        right,bot=min(r+1,a+w),max(y-1,b-h)
        if right>l and u>bot:
            z=np.unpackbits(np.frombuffer(zlib.decompress(data),dtype=np.uint8),count=h*w).reshape(h,w)
            valid[n-u:n-bot,l-x:right-x]|=z[b-u:b-bot,l-a:right-a].view(bool)
    return valid.size-valid.sum(),missing

if __name__=='__main__':
    if 'edges' in __import__('sys').argv:
        extra=json.loads((out/'extra.json').read_text())
        with (out/'coverage.csv').open() as src,(out/'extended.csv').open('w') as dst:
            print('tile,nodata_nodes,missing',file=dst)
            for row in csv.DictReader(src):
                t=row['tile']
                if t in extra:
                    count,missing=gaps(t,extra[t])
                    print(t,count,'|'.join(missing),sep=',',file=dst)
                else:print(*row.values(),sep=',',file=dst)
        raise SystemExit
    with (out/'coverage.csv').open('w') as f:
        print('tile,nodata_nodes,missing',file=f)
        for i,t in enumerate(tiles):
            if i%200==0:log('coverage',i)
            count,missing=gaps(t)
            print(t,count,'|'.join(missing),sep=',',file=f,flush=True)

