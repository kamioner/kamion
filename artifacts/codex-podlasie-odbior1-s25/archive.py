from pathlib import Path as P
import hashlib,json,shutil,csv,struct
out=P(__file__).resolve().parent
root=P.cwd().parents[2]
dest=root/'artifacts'/out.name/'produkty'
ids=['podlaskie-'+s for s in '104-096 104-095 105-095 105-094 105-093 106-093 106-092 106-091'.split()]
def sha(p):
 with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def read(p):return json.loads(p.read_bytes())
if __name__=='__main__':
 for i in ids:
  t='tile-'+i+'-s25'
  b=root/'.claude/worktrees'/t
  if i.endswith('105-093'):b=b/'artifacts'/t/'stage'
  r=P('Data/Regions')/i
  d=P('Data/raw/derived')/i
  errors=[]
  with (out/(i+'.csv')).open('w',newline='') as f:
   w=csv.writer(f)
   w.writerow(['file','bytes','sha256','checkout'])
   for folder in (r,d):
    for p in sorted((b/folder).rglob('*')):
     if not p.is_file():continue
     n=p.relative_to(b)
     q=dest/n
     q.parent.mkdir(parents=True,exist_ok=True)
     h=sha(p)
     if not q.exists():shutil.copyfile(p,q)
     assert sha(q)==h,q
     w.writerow([n,p.stat().st_size,h,'private' if folder==d else 'missing' if not n.exists() else 'same' if sha(n)==h else 'diff'])
  m=read(dest/r/'generated/world_manifest.json')
  items=[v for c in m['chunks'] for v in (c,c['low'])]+list(m['far_field'].values())
  assert m['region']==i and len(set(v['file'] for v in items))==130
  for v in items:
   p=dest/v['file']
   with p.open('rb') as f:assert struct.unpack('<4sII',f.read(12))==(b'glTF',2,v['bytes'])
   assert sha(p)==v['sha256'] and p.stat().st_size==v['bytes']
  for k,h in m['sources_sha256'].items():
   p=dest/d/'heightmap_2049.r16' if k.startswith('heightmap') else dest/r/k
   if not h and not p.exists():continue
   if not p.exists() or (sha(p)!=h and (k!='overrides.yaml' or hashlib.sha256(p.read_bytes().replace(b'\r\n',b'\n')).hexdigest()!=h)):errors.append(k)
  assert sha(dest/d/'ortho_0p25m.tif')==read(dest/r/'ortho.json')['sha256']
  print(i,len(items),errors,flush=True)

