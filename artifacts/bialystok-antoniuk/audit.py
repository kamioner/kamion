from pathlib import Path
import json,re,math
from shapely.geometry import LineString,Point
from tools.worldgen.qa import route_obstacles as o
r='bialystok-antoniuk'
d=Path('Data/Regions')/r
w=Path('Data/raw/derived')/r/'world'
g=json.loads((d/'roads.graph.json').read_text(encoding='utf8'))['edges']
for low in (False,True):
 fs=[p for p in w.glob('chunk_*.glb') if p.name.endswith('.low.glb')==low]
 print('low',low,len(fs),sum(p.stat().st_size for p in fs))
f=json.loads((d/'generated/streetscape_qa.json').read_text(encoding='utf8'))['mesh_budget']['frame_estimate']
for k,t in [('tris_high',2000000),('tris_low',600000)]:
 print(k,max(i[k] for i in f),sum(i[k]>t for i in f),len(f))
card=Path('artifacts/codex-bialystok-plan-s25/zadania/'+r+'.md').read_text(encoding='utf8')
for way,x,y in re.findall(r'\[(\d+)\] \(([\d.]+), ([\d.]+)\)',card):
 print(way,min([math.dist(q,(float(x),float(y))) for e in g if str(e['osm_way'])==way for q in (e['geometry'][0],e['geometry'][-1])],default=None))
route=json.loads((d/'route_start.json').read_text(encoding='utf8'))
print(list(dict.fromkeys(e['attrs'].get('name',{}).get('v') for id in route['edge'] for e in g if e['id']==id)))
for p in [(775308,593276),(775000,593186),(776820,593590)]:
 for dist,i in sorted((LineString(e['geometry']).distance(Point(p)),i) for i,e in enumerate(g) if e['attrs']['highway']['v']=='service')[:2]:
  e=g[i];print(p,round(dist,2),e['osm_way'],{k:v['v'] for k,v in e['attrs'].items() if v['src']=='osm'})
orig=o._surface_z
def check(s,t,p,z):
 h=orig(s,t,p,z)
 if h is None: print('missing',p, 'ends',route['points_en'][0],route['points_en'][-1])
 return h
o._surface_z=check
print(o.run_tile(r,[]))

