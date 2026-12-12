import json,pathlib,math,yaml
p=pathlib.Path('Data/Regions/bialystok-starosielce-zachod')
q=pathlib.Path(__file__).parent/'run'/p
def read(f): return json.loads(f.read_bytes())
for d in (p,q):
 c=read(d/'generated/road_consistency_qa.json')
 print(c['by_kind'])
 print([z for z in c['cases'] if z['kind']=='obstacle_in_lane'])
 print(str(read(d/'generated/terrain_walls_qa.json'))[:210])
def points(d):
 t=read(d/'route_start.json')
 o=yaml.safe_load((d/'region.yaml').read_bytes())['origin']
 return [(round(x+o['x'],3),round(y+o['y'],3)) for x,y in t['points_en']]
a=points(q)
print('start/end',a[0],a[-1])
for i,src in [('dw669-starosielce',a[0]),('bialystok-porosly',a[-1])]:
 b=points(p.parent/i)
 print(i,b[0],b[-1],'gap start/end/min [m]',*[round(math.dist(src,t),3) for t in (b[0],b[-1],min(b,key=lambda t:math.dist(t,src)))])
