from pathlib import Path
import sys,json,hashlib
out=Path(__file__).parent/'scratch'
sys.path.insert(0,str(out/'tools/worldgen'))
import terrain
rid='bialystok-bema'
meta=json.loads(Path(f'Data/Regions/{rid}/terrain.json').read_text())
files=json.loads(Path(f'Data/SourceManifests/wave-offline-nmt-{rid}.json').read_text())['files']
sheets=[]
for f in files:
    p=Path(f['local_path'])
    assert hashlib.sha256(p.read_bytes()).hexdigest()==f['sha256']
    sheets.append(p)
raw=terrain.encode_u16(terrain.mosaic_nodes(sheets,meta['bbox']))[0].tobytes()
sha=hashlib.sha256(raw).hexdigest()
print('NMT',len(files),len(raw),sha)
assert sha==meta['sha256_r16']
dst=out/meta['encoding']['file']
dst.parent.mkdir(parents=True,exist_ok=True)
dst.write_bytes(raw)
