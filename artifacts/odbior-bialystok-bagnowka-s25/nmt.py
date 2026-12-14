from pathlib import Path
import json,sys,hashlib
root=Path(__file__).resolve().parent/'tmp'
sys.path.insert(0,str(root/'tools/worldgen'))
import terrain
r='bialystok-bagnowka'
t=json.loads((root/f'Data/Regions/{r}/terrain.json').read_text())
s=json.loads((root/f'Data/SourceManifests/wave-offline-nmt-{r}.json').read_text())
z=terrain.mosaic_nodes([root/f['local_path'] for f in s['files']],t['bbox'])
raw=terrain.encode_u16(z)[0].tobytes()
print(z.shape,hashlib.sha256(raw).hexdigest())
assert hashlib.sha256(raw).hexdigest()==t['sha256_r16']
(root/t['encoding']['file']).write_bytes(raw)
