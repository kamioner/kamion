from PIL import Image
from pathlib import Path
import json
a=Path(__file__).parent
files=list((a/'junctions').glob('*.jpg'))+list(a.glob('bial*.png'))
out=Image.new('RGB',(960,500));qa=Image.new('RGB',(960,380))
for i,f in enumerate(files):
 im=Image.open(f);print(f.name,im.size);im.thumbnail((960,240) if i<4 else (320,380));(out if i<4 else qa).paste(im,((i%2)*480,(i//2)*250) if i<4 else ((i-4)*320,0))
out.save(a/'views.jpg');qa.save(a/'maps.jpg')
p=a/'offline/Data/Regions'/a.name/'generated'
b=json.loads((p/'streetscape_qa.json').read_text())['mesh_budget']
print(b.keys(),b['frame_estimate'][0].keys())
print(json.loads((p/'world_manifest.json').read_text())['chunks'][0].keys())
import hashlib
def sha(f): return hashlib.sha256(f.read_bytes()).hexdigest()
raw=a/'offline/Data/raw/derived'/a.name
chunks=json.loads((p/'world_manifest.json').read_text())['chunks']
assert len(chunks)==64
for c in chunks:
 for rec in (c,c['low']):
  f=a/'offline'/rec['file']
  assert sha(f)==rec['sha256'] and f.stat().st_size==rec['bytes']
for name,key in [('ortho','sha256'),('terrain','sha256_r16')]:
 m=json.loads((p.parent/(name+'.json')).read_text())
 assert sha(a/'offline'/m.get('encoding',m)['file'])==m[key]
print('128 GLB, R16, ORTO SHA OK')
print(b['note'],b['per_chunk'][0] if isinstance(b['per_chunk'],list) else list(b['per_chunk'])[:3])
print([(q['camera'],q['tris_high'],q['tris_low']) for q in b['frame_estimate']])
with (a/'SHA256.txt').open('w') as stream:
 for root in [p.parent,raw]:
  for f in sorted(root.rglob('*')):
   if f.is_file(): print(sha(f),f.stat().st_size,f.relative_to(a/'offline'),file=stream)

