from pathlib import Path as P
import csv,hashlib,struct,shutil,json,os,subprocess
a=P(r'C:\Users\matma\Documents\Claude\kamion\artifacts')
d=P(__file__).parent
for w,k,sha in list(csv.reader(open(d/'list3.csv')))[1:]:
 w=P(w); b='tile-'+k+'-s25'; f=P('F:/kamion-archiwum/produkty-podlasie')/k; j=a/'produkty-podlasie'/k
 if k not in ['podlaskie-089-147']:continue
 assert j.resolve()==f.resolve()
 m=json.loads((f/'manifest.json').read_bytes())
 assert sha==m['commit']
 files=m['files']; worlds=m['worlds']; routes=m['routes']; manifests=m['manifests']
 def add(p,t):
  if not p.exists():return
  assert p.resolve().is_relative_to(w.resolve()) or p.resolve().is_relative_to((a/b).resolve()),p
  if p.is_dir():
   for c in p.iterdir():add(c,t+'/'+c.name)
   return
  q=f/t;q.parent.mkdir(parents=True,exist_ok=True)
  def digest(x):
   with x.open('rb') as h:return hashlib.file_digest(h,'sha256').hexdigest()
  h=digest(p); size=p.stat().st_size
  if not q.exists():shutil.copyfile(p,q)
  assert q.stat().st_size==size and digest(q)==h,q
  with q.open('rb') as stream:header=stream.read(12)
  if t.lower().endswith('.glb'):
   assert struct.unpack('<4sII',header)==(b'glTF',2,size)
   if '/world/' in t:worlds.append(t)
  if t.endswith('_route.bytes') or header.startswith(b'KRTG'):
   assert header.startswith(b'KRTG');routes.append(t)
  if p.name=='world_manifest.json':manifests.append(t)
  files[t]=[size,h,str(p)]
 base=w
 if k.endswith('089-147'):
  base=w/'artifacts'/b/'products'
  for sub in ['raw/derived/'+k,'Regions/'+k]:add(base/'Data'/sub,'stage/Data/'+sub)
 add(base/'game/Assets/_Project/UI/Resources/CabDisplay/Nav'/(k+'_route.bytes'),'evidence/'+k+'_route.bytes')
 assert files and 'evidence/WYNIKI.md' in files
 total=sum(v[0] for v in files.values())
 m=dict(tile=k,commit=sha,files=files,total=total,glb=len(worlds),worlds=worlds,routes=routes,manifests=manifests)
 (f/'manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8')

 assert j.resolve()==f.resolve() and json.loads((j/'manifest.json').read_bytes())==m
 shutil.copyfile(f/'manifest.json',a/d.name/(k+'.json'))
 print(k,total,len(files),len(worlds),routes,manifests,flush=True)


