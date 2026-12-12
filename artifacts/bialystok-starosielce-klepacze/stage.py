"""Private offline build in artifacts. No writes through worktree junctions."""
import json,shutil,hashlib
from pathlib import Path
out=Path(__file__).resolve().parent
rid=out.name
tmp=out/'scratch'
root=tmp/'run'
def copy(p,d=None):
    target=root/(d or p)
    target.parent.mkdir(parents=True,exist_ok=True)
    if not target.exists(): shutil.copyfile(p,target)
for folder in ['tools/worldgen','tools/navgraph','scripts','Data/Admin','Data/SourceManifests','Data/Overrides','Data/Plans','Data/Streaming','art-source/world','Data/raw/cc0','Data/Regions/'+rid,'Data/Regions/dw669-paderewskiego']:
    if Path(folder).exists():
        shutil.copytree(folder,root/folder,dirs_exist_ok=True,ignore=shutil.ignore_patterns('.venv','__pycache__','.git'))
for p in Path('Data').glob('*.json'): copy(p)
for p in Path('Data/Regions').glob('*/region.yaml'): copy(p)
for p in (tmp/'cache').glob('*.pkl'): copy(p,'Data/raw/derived/'+p.name)
for p in (tmp/'products'/rid).iterdir(): copy(p,'Data/raw/derived/'+rid+'/'+p.name)
with (out/'inputs.sha256').open('w',encoding='utf8') as log:
    for name in ['osm-geofabrik-podlaskie','wave-offline-nmt-'+rid,'wave-offline-orto-'+rid,'gugik-nmt-2025-'+rid+'-gap-fill']+['gugik-'+k+'-'+t for k in ['bdot10k','lod1-2024','lod2-2017'] for t in ['2061','2002']]:
        m=json.loads(Path('Data/SourceManifests',name+'.json').read_text(encoding='utf8'))
        for f in m.get('files',[m]):
            p=Path(f['local_path'])
            copy(p)
            h=hashlib.sha256((root/p).read_bytes()).hexdigest()
            assert h==f['sha256'],p
            print(h,p.as_posix(),file=log)
copy(Path('game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming/route_links.json'))
