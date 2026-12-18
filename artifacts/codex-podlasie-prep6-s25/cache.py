import csv,json,re,sys,hashlib,shutil,os,subprocess
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
d=Path(__file__).parent
b=Path(r'F:\kamion-archiwum\cache-prep')
ids=(d/'ids.txt').read_text().split()
assert len(set(ids))==len(ids)==36
rows={r['id']:r for r in csv.DictReader(open('Data/Plans/podlasie-s25/coverage.csv',encoding='utf-8-sig'))}
approved=set(rows)
for source in Path('Data/Plans/podlasie-s25').glob('blocked*.csv'):
 for r in csv.DictReader(source.open(encoding='utf-8-sig')):rows.setdefault(r['id'],r)
print(set(ids)-rows.keys())
reg=Path('tools/worldgen/regions.py').read_text('utf8')
def read(name):return json.loads(Path('Data/SourceManifests',name+'.json').read_bytes())
tiles={}
unique={}
for t in ids:
 assert reg.count('"'+t+'": Region(')==1
 row=rows[t]

 index=read(t+'.gugik-availability')
 files=[read('osm-geofabrik-podlaskie')]
 for p in ['nmt','orto']:
  name=f'wave-offline-{p}-{t}'
  fs=read(name)['files']
  assert index['datasets'][p.upper()]==name and len(fs)==int(row[p])
  assert [f['sha256'] for f in fs]==[f['sha256'] for f in index['products'][p.upper()]]
  files+=fs
 fallback=json.loads(Path('Data/Regions',t,'sources.authored.json').read_bytes()).get('nmt_fallback_manifest')
 if fallback:files+=read(fallback)['files']
 for county in row['counties'].split():
  for p in ['bdot10k','lod1-2024','lod2-2017']:files+=read(f'gugik-{p}-{county}')['files']
 tiles[t]=files
 for f in files:
  path=f['local_path']
  assert re.fullmatch(r'Data/raw/(gugik(?:-wave21)?/[a-z0-9-]+|osm)/[\w.-]+',path)
  assert unique.setdefault(path,(t,f))[1]['sha256']==f['sha256']
print(len(unique),sum(f['size_bytes'] for t,f in unique.values()),sum(map(len,tiles.values())))
import zipfile,numpy as np,threading
lock=threading.Lock()
def convert(src,dst):
 with lock:
  with zipfile.ZipFile(src) as z:
   with z.open(z.namelist()[0]) as stream: x,y,h=np.loadtxt(stream).T
  assert np.all(x==x.astype(int)) and np.all(y==y.astype(int))
  x,y=x.astype(int),y.astype(int)
  w,l=np.ptp(x)+1,np.ptp(y)+1
  grid=np.full((l,w),-9999.)
  grid[y.max()-y,x-x.min()]=h
  assert np.sum(grid!=-9999)==len(x)
  np.savetxt(dst,grid,fmt='%.6f',header=f'ncols {w}\nnrows {l}\nxllcenter {x.min()}\nyllcenter {y.min()}\ncellsize 1\nNODATA_value -9999',comments='')
def valid(p,f):
 if not p.is_file() or p.stat().st_size!=f['size_bytes']:return False
 with p.open('rb') as h:return hashlib.file_digest(h,'sha256').hexdigest()==f['sha256']
def fetch(item):
 path,(t,f)=item
 dst=b/t/path
 try:
  if valid(dst,f):return
  assert not dst.exists()
  dst.parent.mkdir(parents=True,exist_ok=True)
  tmp=d/(f['sha256']+'.part')
  if valid(Path(path),f):shutil.copyfile(path,tmp)
  else:
   r=f.get('source',f)
   src=d/(r['sha256']+'.part')
   assert r['url'].startswith('https://opendata.geoportal.gov.pl/')
   for folder in ('codex-podlasie-prep-s25','codex-podlasie-prep2-s25'):
    old=Path('F:/kamion-archiwum/artifacts')/folder/'cache'/r['local_path']
    if valid(old,r):
     shutil.copyfile(old,src)
     break
   if not valid(src,r) and src.exists() and src.stat().st_size<r['size_bytes']:
    subprocess.run(['curl.exe','-fsSL','-C','-','--max-time','1200','-o',src,r['url']])
   if not valid(src,r):
    subprocess.run(['curl.exe','-fsSL','--retry','3','--max-time','1200','-o',src,r['url']],check=True)
   assert valid(src,r),'download SHA'
   if src!=tmp:convert(src,tmp)
  assert valid(tmp,f),'conversion SHA'
  shutil.copyfile(tmp,dst)
  assert valid(dst,f),'disk SHA'
  tmp.unlink()
 except Exception as e:print('ERROR',path,repr(e),flush=True)
if sys.argv[1:] == ['fetch']:
 with ThreadPoolExecutor(10) as pool:list(pool.map(fetch,unique.items()))
 for t,files in tiles.items():
  for f in files:
   path=f['local_path']
   src=b/unique[path][0]/path
   dst=b/t/path
   if src.is_file() and not dst.exists():
    dst.parent.mkdir(parents=True,exist_ok=True)
    os.link(src,dst)

if sys.argv[1:] in (['fetch'],['audit']):
 checked=set()
 with (d/'sha.csv').open('w',newline='') as h:
  out=csv.writer(h)
  out.writerow(['id','path','bytes','sha256'])
  for t,files in tiles.items():
   for f in files:
    p=b/t/f['local_path']
    key=(p.stat().st_ino,f['sha256'],f['size_bytes'])
    if key not in checked:
     assert valid(p,f),p
     checked.add(key)
    out.writerow([t,f['local_path'],f['size_bytes'],f['sha256']])
 print('SHA OK',len(checked))
 (d/'cache-path.txt').write_text(str(b)+'\n')
