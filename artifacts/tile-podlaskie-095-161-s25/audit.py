import json,math,networkx as nx,rasterio,numpy as np
from pathlib import Path as P
from shapely.geometry import LineString,shape
from PIL import Image,ImageDraw
d=P(__file__).parent
r=P('Data/Regions/podlaskie-095-161')
def save(n,o):(r/(n+'.json')).write_text(json.dumps(o,indent=2)+'\n')
g=json.loads((r/'roads.graph.json').read_bytes())
N={n['id']:[n['x'],n['y']] for n in g['nodes']}
G=nx.DiGraph()
with rasterio.open(json.loads((r/'ortho.json').read_bytes())['file']) as src: im=Image.fromarray(src.read([1,2,3],out_shape=(3,1200,1200)).transpose(1,2,0))
draw=ImageDraw.Draw(im)
def xy(p):return ((p[0]-766731)*1200/2048,(722175-p[1])*1200/2048)
lines=[]
for e in g['edges']:
 a={k:t['v'] for k,t in e['attrs'].items()}
 u,v=e['from'],e['to']
 if a['oneway']!='-1':G.add_edge(u,v)
 if a['oneway']=='no':G.add_edge(v,u)
 if u.startswith('B') or v.startswith('B'):print('seam',e['osm_way'],N[u if u.startswith('B') else v],a['highway'],a['oneway'])
 if a.get('ref') or any(k in a for k in ('hgv','access','construction','maxweight')):print(e['osm_way'],a)
 lines.append(LineString(e['geometry']))
 draw.line(list(map(xy,e['geometry'])),fill='cyan' if a.get('ref') else 'yellow')
bs=[shape(f['geometry']) for f in json.loads((r/'buildings.geojson').read_bytes())['features']]
for b in bs:
 for poly in getattr(b,'geoms',[b]):draw.line(list(map(xy,poly.exterior.coords)),fill='red')
im.save(d/'overlay.png')
print('distance nearest road min median max',np.percentile([min(b.distance(l) for l in lines) for b in bs],[0,50,100]))
print('components',list(map(len,nx.weakly_connected_components(G))))
for ref in ['S61','662',None]:print(ref,sum(e['length_m'] for e in g['edges'] if not ref or e['attrs'].get('ref',{}).get('v')==ref))
def node(i):return next(k for k in N if k.startswith('Bw'+str(i)+':') and (i!=68268441 or N[k][1]==720127))
cams=[];js=[]
for i,j,name in [(192146588,1527870935,'s61_n'),(1124124994,265225400,'s61_s'),(68268441,0,'dw662_n')]:
 u=node(i);v=node(j) if j else next(k for k in N if k.startswith('Bw68268441') and k!=u)
 print(name,N[u],N[v],nx.has_path(G,u,v),nx.has_path(G,v,u),nx.has_path(G,u,node(68268441)))
 if name=='s61_n':save('route_endpoints',dict(description='S61 S-N Sadzawki',start_epsg2180=N[u],end_epsg2180=N[v]))
 path=nx.shortest_path(G,u,v)
 pts=[]
 for x,y in zip(path,path[1:]):
  e=next(e for e in g['edges'] if {e['from'],e['to']}=={x,y})
  pts.extend(e['geometry'][::1 if e['from']==x else -1])
 l=LineString(pts)
 for k,t in enumerate([25,l.length/2,l.length-40]):
  p=l.interpolate(t);q=l.interpolate(t+10)
  cams.append(dict(id=name+str(k),pos_en=[round(p.x-767755,3),round(p.y-721151,3)],heading_deg=round(math.degrees(math.atan2(q.x-p.x,q.y-p.y))%360,2),eye_m=1.6,fov_deg=65,pitch_deg=-2,note=name))
for n in g['nodes']:
 if n['degree']>=3 and any(e['attrs'].get('ref') and n['id'] in (e['from'],e['to']) for e in g['edges']):js.append(dict(id='junction-'+n['id'],center_2180=N[n['id']],size_m=160,note='OSM WORKING_VALUE'))
save('control_cameras_place.authored',dict(schema='truck-sim-pl/place-cameras/1',provenance='OSM 261108, framing WORKING_VALUE',cameras=cams))
save('junction_checks.authored',dict(junctions=js))
print(len(js))
