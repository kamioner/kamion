import numpy as np, rasterio, osmium, json
from pathlib import Path
a=Path(__file__).parent
raw=a/'offline/Data/raw'
p=a/'offline/Data/Regions'/a.name
t=json.loads((p/'terrain.json').read_text())['encoding']
z=np.fromfile(raw/'derived'/a.name/'heightmap_2049.r16','<u2').reshape(2049,2049)[-1]*t['scale_m_per_unit']+t['offset_m']
ref=np.full_like(z,np.nan)
for f in (raw/'gugik').rglob('*.asc'):
 with rasterio.open(f) as ds:
  j,i=ds.index(772875,599295)
  if 0<=j<ds.height:
   lo,hi=max(0,-i),min(len(z),ds.width-i)
   if hi>lo:
    row=ds.read(1,window=((j,j+1),(lo+i,hi+i)))[0]
    ref[lo:hi]=np.where(row==ds.nodata,ref[lo:hi],row)
print('S valid/max error m',np.isfinite(ref).sum(),np.max(abs(ref-z)),flush=True)
class Roads(osmium.SimpleHandler):
 def way(self,w):
  if w.id==208195563: print(w.id,dict(w.tags))
Roads().apply_file(str(next((raw/'osm').glob('*.pbf'))))
