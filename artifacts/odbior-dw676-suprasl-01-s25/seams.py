import json,math
from pathlib import Path
r='dw676-suprasl-01'
def read(name):
 g=json.loads(Path('Data/Regions',name,'roads.graph.json').read_bytes())
 return [(n,e) for n in g['nodes'] if n.get('boundary') for e in g['edges'] if n['id'] in (e['from'],e['to'])]
a=read(r)
for side,name,k,v in [('S','bialystok-wygoda','y',597247),('E','dw676-suprasl-02','x',781067),('W','dk8-wasilkow-01','x',779019)]:
 b=read(name)
 print(side,name,'way dxym dzm lanes01 lanesOther')
 for n,e in a:
  if n[k]!=v: continue
  def d(m): return math.hypot(n['x']-m['x'],n['y']-m['y'])
  near=[(d(m),m,f) for m,f in b if f['osm_way']==e['osm_way']]
  if not near: print(e['osm_way'],'missing');continue
  dist,m,f=min(near,key=lambda t:t[0])
  print(e['osm_way'],round(dist,4),round(n['z_terrain']-m['z_terrain'],4) if None not in (n['z_terrain'],m['z_terrain']) else 'UNVERIFIED',*[q['attrs'].get('lanes',{}).get('v') for q in (e,f)])

