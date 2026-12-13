import json,sys,hashlib,math,heapq
from pathlib import Path
import numpy as np,rasterio,shapely
from shapely.geometry import LineString,Point
sys.path.insert(0,'tools/worldgen/qa')
import route_obstacles as ro
r='bialystok-skorupy'
d=Path('Data/Regions')/r
raw=Path('Data/raw/derived')/r
def read(n):return json.loads((d/(n+'.json')).read_bytes())
def verify(p,h):
 with p.open('rb') as f: digest=hashlib.file_digest(f,'sha256').hexdigest()
 assert digest==h,p
 print(p,p.stat().st_size,digest,file=out)
out=open(Path(__file__).with_name('sha256.txt'),'w')
for k,h in read('build_manifest')['sha256'].items():verify(raw/'heightmap_2049.r16' if k.startswith('height') else d/k,h)
o=read('ortho')
verify(Path(o['file']),o['sha256'])
with rasterio.open(o['file']) as f:
 print(f.shape,f.bounds,f.crs)
 assert list(f.bounds)==o['bounds']==read('terrain')['bbox'] and f.shape==(8192,8192)
print(np.fromfile(raw/'heightmap_2049.r16','<u2').reshape(2049,2049).shape)
chunks=read('generated/world_manifest')['chunks']
for tier in ['high','low']:
 rows=chunks if tier=='high' else [x['low'] for x in chunks]
 for x in rows:
  p=Path(x['file']);verify(p,x['sha256']);assert p.stat().st_size==x['bytes']
 b=read('generated/streetscape_qa')['mesh_budget']['frame_estimate']
 vals=[x['tris_'+tier] for x in b]
 print(tier,len(rows),sum(x['bytes'] for x in rows),len(vals),max(vals),sum(v>(2000000 if tier=='high' else 600000) for v in vals))
out.close()
g=read('roads.graph');edges=g['edges'];rt=read('route_start')
print('names',set(e['attrs'].get('name',{}).get('v') for e in edges if e['id'] in set(rt['edge'])))
for way,v in zip([1120729062,263729776,191950495,263787044,175716261,228098035,210488455,253839997,25447110,229136624,279872872,665619497],[782332.78,782382.82,782418.87,782459.75,592895.94,592903.45,781458.92,781916.81,591286.24,591624.65,592328.84,592342.64]):
 n,=[n for n in g['nodes'] if n['id'].startswith('Bw%d:'%way)]
 e=next(e for e in edges if n['id'] in [e['from'],e['to']])
 print(way,n['x'],n['y'],n['z_terrain'],e['attrs']['lanes']['v'],e['attrs']['oneway']['v'],n['id']==e['from'])
 assert min(abs(n[k]-v) for k in ['x','y'])<.006
for xy in [(781910,592689),(781847,591730),(782389,591834)]:
 p=Point(xy);e=min(edges,key=lambda e:LineString(e['geometry']).distance(p))
 print(xy,e['id'],round(p.distance(LineString(e['geometry'])),2),{k:v['v'] for k,v in e['attrs'].items()})
S,_=ro.classify([p for f in (raw/'world').glob('chunk*.glb') if not f.name.endswith('.low.glb') for p in ro.read_glb(str(f))])
tree=shapely.STRtree(shapely.polygons(np.concatenate([S[:,:,:2],S[:,:1,:2]],axis=1)))
z=None
for i,p in enumerate(np.array(rt['points_en'])):
 h=ro._surface_z(S,tree,p,z)
 if h is None:print('miss',i,p,rt['edge'][i])
 else:z=h
for i in [1005,1307]:
 p=Point(rt['points_en'][i]);print('nearest surface',i,p.distance(tree.geometries[tree.nearest(p)]))
adj={}
for e in edges:
 for a,b in [('from','to'),('to','from')]:
  if e['attrs']['oneway']['v'] in (('yes','1') if a=='to' else ('-1',)):continue
  adj.setdefault(e[a],[]).append((e[b],e['length_m'],e['osm_way']))
q=[(0,next(n['id'] for n in g['nodes'] if n['id'].startswith('Bw279872872:')),[])]
seen={}
while q:
 l,n,path=heapq.heappop(q)
 if n in seen:continue
 seen[n]=(l,path)
 for t,w,way in adj.get(n,[]):
  if t not in seen:heapq.heappush(q,(l+w,t,path+[way]))
for way in [618614144,481556115,1378354929]:
 e=next(e for e in edges if e['osm_way']==way)
 print('oneway-only',way,e['geometry'],min(seen.get(e[k],(math.inf,[])) for k in ['from','to']))
ways=[]
for a,b in zip(rt['graph_nodes'],rt['graph_nodes'][1:]):
 es=[e for e in edges if {a,b}=={e['from'],e['to']} and e['id'] in rt['edge']]
 if len(es)!=1: print('ambiguous',a,b,len(es))
 ways.append(es[0]['osm_way'])
for x in read('turn_restrictions')['restrictions']:
 for w,n,t in zip(ways,rt['graph_nodes'][1:],ways[1:]):
  if x['from_way']==w and 'n'+str(x['via_node'])==n:
   print('turn',x['id'],x['restriction'],x['to_way'],t)
print('via-way',sum(x['via_is_way'] for x in read('turn_restrictions')['restrictions']))
for e in edges:
 if e['osm_way']==481556115:
  for a,b,c in zip(e['geometry'],e['geometry'][1:],e['geometry'][2:]):
   area=shapely.Polygon([a,b,c]).area
   print('axis_radius',e['id'],math.dist(a,b)*math.dist(b,c)*math.dist(a,c)/(4*area) if area else None)
