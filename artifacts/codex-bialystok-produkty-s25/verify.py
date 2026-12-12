import hashlib,sys,json,re,csv
from pathlib import Path
out=Path(__file__).parent
box=Path('recovery')
def sha(p):
 if p.is_file():
  with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
for i,t in enumerate(sys.argv[1:]):
 a=Path('artifacts')/t
 g=next((box/'ref'/t).rglob('world_manifest.json')).parent
 region='Data/Regions/'+t+'/'
 derived='Data/raw/derived/'+t+'/'
 sums=next(p for p in a.iterdir() if re.match('^(SHA256|output.sha|derived.sha|products.sha)',p.name))
 expected={}
 for line in sums.read_text(encoding='utf-8-sig').splitlines():
  h,p=re.fullmatch(r'([a-fA-F0-9]{64})\s+(?:\d+\s+)?(Data/.*)',line.replace(chr(92),'/')).groups()
  expected[p]=h.lower()
 for f in g.glob('*.json'):
  json.loads(f.read_bytes())
  assert sha(f)==expected.setdefault(region+'generated/'+f.name,sha(a/'generated'/f.name)),f
 m=json.loads((g/'world_manifest.json').read_bytes())
 assert m['region']==t
 for c in m['chunks']:
  for x in (c,c['low']):
   assert expected[x['file']]==x['sha256']
 for k,v in m['sources_sha256'].items():
  if not v:continue
  actual=expected.get(derived+'heightmap_2049.r16') if k.startswith('heightmap') else sha(g/Path(k).name if k.startswith('generated/') else Path(region+k))
  if actual!=v:print(t,k,v,actual)
 rows=[]
 for p,h in expected.items():
  b=sha(box/str(i)/p)
  rows.append([p,h,b,'OK' if b==h else 'DIFF' if b else 'MISSING'])
 with (out/(t+'.csv')).open('w',newline='') as f:
  w=csv.writer(f);w.writerow(['path','expected','actual','status']);w.writerows(rows)
 print(t,len(m['chunks']),len(rows),sum(r[-1]=='OK' for r in rows))
