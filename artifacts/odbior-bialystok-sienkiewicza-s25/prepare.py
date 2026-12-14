from pathlib import Path
import hashlib,json,shutil,sys
a=Path(__file__).resolve().parent
b=a/'b'
r='bialystok-sienkiewicza'
sys.path.insert(0,str(Path('tools/worldgen').resolve()))
import terrain
def read(p): return json.loads(Path(p).read_text(encoding='utf8'))
d=Path('Data/Regions')/r
tm=read(d/'terrain.json')
sheets=[Path(f['local_path']) for f in read('Data/SourceManifests/wave-offline-nmt-'+r+'.json')['files']]
q,_=terrain.encode_u16(terrain.mosaic_nodes(sheets,tm['bbox']))
raw=q.astype('<u2').tobytes()
print(hashlib.sha256(raw).hexdigest(),tm['sha256_r16'])
assert hashlib.sha256(raw).hexdigest()==tm['sha256_r16']
out=b/tm['encoding']['file']
out.parent.mkdir(parents=True,exist_ok=True)
out.write_bytes(raw)
for p in ['tools/worldgen','Data/SourceManifests',str(d)]:
    shutil.copytree(p,b/p,dirs_exist_ok=True,ignore=shutil.ignore_patterns('.venv','__pycache__'))
for p in Path('Data/Regions').glob('*/region.yaml'):
    if p.parent!=d:
        (b/p.parent).mkdir(exist_ok=True)
        for f in ['region.yaml','roads.graph.json','overrides.yaml','route_endpoints.json','terrain.json']:
            if (p.parent/f).exists(): shutil.copyfile(p.parent/f,b/p.parent/f)
