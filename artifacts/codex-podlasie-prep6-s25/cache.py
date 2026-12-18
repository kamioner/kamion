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
for path,(t,f) in unique.items():
 if not Path(path).exists() and ('podlasie-s25' not in path or not f['url'].endswith(Path(path).name)):print(path,f['url'])


