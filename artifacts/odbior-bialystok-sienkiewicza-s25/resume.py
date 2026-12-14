import sys,json
from pathlib import Path
b=Path(__file__).resolve().parent/'b'
sys.path.insert(0,str(b/'tools/worldgen'))
from roads import build_world as bw
from streetscape import far_field as ff
r='bialystok-sienkiewicza'
assert bw.REPO==b==ff.REPO
m=b/'Data/Regions'/r/'generated/world_manifest.json'
manifest=json.loads(m.read_text(encoding='utf8'))
qa=ff.build_far_field(r,out_root=b/'Data/raw/derived'/r/'world')
manifest['far_field']=qa['tiers']
bw.write_json(m,manifest)
print('far_field:',{k:v['total_triangles'] for k,v in qa['tiers'].items()})
