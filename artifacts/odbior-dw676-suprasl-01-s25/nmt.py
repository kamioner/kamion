import sys,json,hashlib
from pathlib import Path
sys.path.insert(0,'tools/worldgen')
import terrain
r='dw676-suprasl-01'
t=json.loads(Path('Data/Regions',r,'terrain.json').read_text())
s=json.loads(Path('Data/SourceManifests/wave-offline-nmt-'+r+'.json').read_text())
z=terrain.mosaic_nodes([Path(f['local_path']) for f in s['files']],t['bbox'])
data=terrain.encode_u16(z)[0].tobytes()
sha=hashlib.sha256(data).hexdigest()
print(sha,len(data))
assert sha==t['sha256_r16']
(Path(__file__).parent/'s'/t['encoding']['file']).write_bytes(data)
