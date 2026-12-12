import sys,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent/'stage/tools/worldgen'))
import build_region as br
r=br.regions.get('bialystok-pieczurki')
d=br.DERIVED/r.id
d.mkdir(parents=True,exist_ok=True)
o=br.REGIONS_DIR/r.id
meta,z=br.build_terrain(r,o,d,'wave-offline-nmt-'+r.id)
assert meta['sha256_r16']==json.loads((o/'terrain.json').read_text())['sha256_r16']
print(meta['sha256_r16'])
print(br.build_ortho(r,d,'wave-offline-orto-'+r.id))
