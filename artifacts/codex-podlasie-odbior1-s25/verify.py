from archive import *
import sys
for i in ids:
 r=dest/'Data/Regions'/i
 m=read(r/'generated/world_manifest.json')
 assert not (r/'overrides.ortho_lanes.json').exists()
 assert hashlib.sha256((r/'overrides.yaml').read_bytes().replace(b'\r\n',b'\n')).hexdigest()==m['sources_sha256']['overrides.yaml']
 assert sha(dest/'Data/raw/derived'/i/'heightmap_2049.r16') in (r/'terrain.json').read_text()
 assert sha(r/'buildings.geojson')==read(r/'build_manifest.json')['sha256']['buildings.geojson']
 print(i,'OK')
