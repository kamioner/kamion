from check import *
import subprocess,struct,hashlib,sys
assert git('branch','--show-current')==d.name
def archive(w,k,sha):
 w=P(w); b='tile-'+k+'-s25'; f=P('F:/kamion-archiwum/produkty-podlasie')/k; j=a/'produkty-podlasie'/k
 versioned=os.path.lexists(j)
 if versioned:
  assert j.resolve()==f.resolve() and (f/'manifest.json').exists()
  f=f/'revisions'/sha
  j=j/'revisions'/sha
  assert not f.exists() and f.resolve().is_relative_to((F/k).resolve())
 assert subprocess.call(['git','merge-base','--is-ancestor',b,'main'])==0
 assert not (f/'manifest.json').exists()
 files={}; worlds=[]; routes=[]; manifests=[]
 def add(p,t):
  if not p.exists() or not (p.resolve().is_relative_to(w.resolve()) or p.resolve().is_relative_to((a/b).resolve())):return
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
 for t in ['Data/raw/derived/'+k,'Data/Regions/'+k+'/generated','Data/raw/gugik','Data/raw/osm','artifacts/'+b]:
  if (w/t).resolve().is_relative_to(w.resolve()):add(w/t,t)
 for p in (a/b).iterdir():
  if p.suffix.lower() in ['.bytes','.krtg','.json','.png','.csv'] or p.name in ['WYNIKI.md','stage']:add(p,'evidence/'+p.name)
 assert files and 'evidence/WYNIKI.md' in files
 total=sum(v[0] for v in files.values())
 m=dict(tile=k,commit=sha,files=files,total=total,glb=len(worlds),worlds=worlds,routes=routes,manifests=manifests)
 (f/'manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8')
 if not versioned:subprocess.run(['pwsh','-NoProfile','-Command',f"New-Item -ItemType Junction -Path '{j}' -Target '{f}' -ErrorAction Stop | Out-Null"],check=True)
 assert j.resolve()==f.resolve() and json.loads((j/'manifest.json').read_bytes())==m
 shutil.copyfile(f/'manifest.json',a/d.name/(k+'.json'))
 return m



def process(w,k,sha):
 b='tile-'+k+'-s25'
 path=P(w)
 assert path.name==b and path.parent==P(w[:3])/'kamion-wt'
 def verify():
  assert git('rev-parse',b)==sha==git('-C',w,'rev-parse','HEAD')
  assert git('-C',w,'branch','--show-current')==b
  assert (a/b/'cli.status').read_text().startswith('exit=0 ')
  git('merge-base','--is-ancestor',b,'main')
 verify()
 print('copy',k,flush=True)
 m=archive(w,k,sha)
 cmd=['pwsh','-NoProfile','scripts/cli-jobs/rmwt.ps1','-Names',b]
 plan=s.check_output(cmd+['-DryRun'],text=True)
 (out/(k+'.plan')).write_text(plan)
 assert 'would remove git worktree '+str(path) in plan.splitlines()
 verify()
 before=shutil.disk_usage(w).free
 s.run(cmd,check=True)
 assert not path.exists()
 after=shutil.disk_usage(w[:3]).free
 assert git('rev-parse',b)==sha
 git('merge-base','--is-ancestor',b,'main')
 git('branch','-D',b)
 row=[k,sha,w[0],m['total'],m['glb'],len(m['routes']),before,after]
 print(row,flush=True)
 with open(d/'removed.csv','a',newline='') as h:csv.writer(h).writerow(row)
 shutil.copyfile(d/'removed.csv',out/'removed.csv')
rows=[r[:3] for r in csv.reader(open(d/sys.argv[2])) if r[3] in ('ready','exists')]
for r in rows[int(sys.argv[1]):int(sys.argv[1])+10]:
 try:process(*r)
 except Exception as e:
  import traceback
  traceback.print_exc()
  with open(d/'errors.log','a') as h:h.write(str(r)+repr(e)+'\n')
print(space())
with open(d/'space.csv','a',newline='') as h:csv.writer(h).writerow([sys.argv[1],*space()])




