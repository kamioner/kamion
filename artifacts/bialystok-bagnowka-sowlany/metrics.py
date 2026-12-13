from pathlib import Path
import json, hashlib, math
r='bialystok-bagnowka-sowlany'
d=Path('Data/Regions')/r
raw=Path('Data/raw/derived')/r
g=json.loads((d/'roads.graph.json').read_text())
for e in g['edges']:
 for x,y in (e['geometry'][0],e['geometry'][-1]):
  if x in (783115,785163) or y in (595199,597247):
   print(e['osm_way'],x,y,e['attrs'].get('width',{}).get('v'),e['attrs']['oneway']['v'])
for name,pat in [('High','chunk_?_?.glb'),('Low','chunk_?_?.low.glb')]:
 files=list((raw/'world').glob(pat))
 print(name,len(files),sum(f.stat().st_size for f in files))
 assert len(files)==64
print('derived bytes',sum(f.stat().st_size for f in raw.rglob('*') if f.is_file()))
def sha(f): return hashlib.sha256(f.read_bytes()).hexdigest()
for f,j,k in [('heightmap_2049.r16','terrain.json','sha256_r16'),('ortho_0p25m.tif','ortho.json','sha256')]:
 assert sha(raw/f)==json.loads((d/j).read_text())[k]
 print(f,sha(raw/f))
with open('../output.sha256','w') as out:
 for folder in (d,raw):
  for f in sorted(folder.rglob('*')):
   if f.is_file(): print(sha(f),f.as_posix(),file=out)
import requests
from pyproj import Transformer
from shapely.geometry import Polygon,LineString
tr=Transformer.from_crs(4326,2180,always_xy=True)
for wid in (764576064,686846915):
 data=requests.get(f'https://api.openstreetmap.org/api/0.6/way/{wid}/full.json',timeout=15).json()['elements']
 xy={n['id']:tr.transform(n['lon'],n['lat']) for n in data if n['type']=='node'}
 poly=Polygon([xy[n] for n in data[-1]['nodes']])
 print(wid,'inside (m)')
 for e in g['edges']:
  length=poly.intersection(LineString(e['geometry'])).length
  if length>0.1:print(e['osm_way'],round(length,2))
