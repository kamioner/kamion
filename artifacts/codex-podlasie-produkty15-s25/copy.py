from pathlib import Path as P
import sys,csv,hashlib,struct,shutil,json,os,subprocess
a=P(r'C:\Users\matma\Documents\Claude\kamion\artifacts')
d=P(__file__).parent
for w,k,sha in list(csv.reader(open(d/sys.argv[1])))[1:]:
 w=P(w); b='tile-'+k+'-s25'; f=P('F:/kamion-archiwum/produkty-podlasie')/k; j=a/'produkty-podlasie'/k
 assert (a/b/'cli.status').read_text().startswith('exit=0 ') and not os.path.lexists(j)
 assert subprocess.call(['git','merge-base','--is-ancestor',b,'main'])==0
 assert (f/'owner.txt').read_text().strip()==d.name
 assert not (f/'manifest.json').exists()
 files={}; worlds=[]; routes=[]; manifests=[]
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
 for t in ['Data/raw/derived/'+k,'Data/Regions/'+k+'/generated','Data/raw/gugik','Data/raw/osm','artifacts/'+b+'/stage','artifacts/'+b+'/cache']:
  if (w/t).resolve().is_relative_to(w.resolve()):add(w/t,t)
 add(w/'game/Assets/_Project/UI/Resources/CabDisplay/Nav'/(k+'_route.bytes'),'nav/'+k+'_route.bytes')
 for p in (w/'artifacts'/b).rglob('*'):
  if p.is_file() and p.suffix.lower() in ['.bytes','.krtg']:add(p,'local/'+p.relative_to(w/'artifacts'/b).as_posix())
 for p in (a/b).iterdir():
  if p.suffix.lower() in ['.bytes','.krtg','.json','.png','.csv'] or p.name in ['WYNIKI.md','stage']:add(p,'evidence/'+p.name)
 assert not worlds or routes, k
 assert files and 'evidence/WYNIKI.md' in files
 total=sum(v[0] for v in files.values())
 m=dict(tile=k,commit=sha,files=files,total=total,glb=len(worlds),worlds=worlds,routes=routes,manifests=manifests)
 (f/'manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8')
 subprocess.run(['pwsh','-NoProfile','-Command',f"New-Item -ItemType Junction -Path '{j}' -Target '{f}' -ErrorAction Stop | Out-Null"],check=True)
 assert j.resolve()==f.resolve() and json.loads((j/'manifest.json').read_bytes())==m
 shutil.copyfile(f/'manifest.json',a/d.name/(k+'.json'))
 print(k,total,len(files),len(worlds),routes,manifests,flush=True)





