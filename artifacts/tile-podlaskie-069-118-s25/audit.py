import osmium as o,json,hashlib,pyproj,shapely.geometry as g
from pathlib import Path
m=json.load(open('Data/SourceManifests/osm-geofabrik-podlaskie.json',encoding='utf8'))
p=Path(m['local_path'])
assert hashlib.sha256(p.read_bytes()).hexdigest()==m['sha256']
t=pyproj.Transformer.from_crs(4326,2180,always_xy=True)
b=g.box(713483,632063,715531,634111)
ways={}; nodes={}; relations=[]; buildings=0
for w in o.FileProcessor(str(p)).with_locations().with_filter(o.filter.KeyFilter('highway','building','barrier','restriction','construction')):
 if w.is_relation():
  if any(i.type=='w' and i.ref in ways for i in w.members): relations.append([w.id,dict(w.tags)])
 elif w.is_node():
  if 22.17<w.location.lon<22.31 and 53.47<w.location.lat<53.56 and b.covers(g.Point(t.transform(w.location.lon,w.location.lat))): nodes[w.id]=dict(w.tags)
 elif w.is_way() and len(w.nodes)>1:
  u=w.nodes[0].location
  if not u.valid() or not (21.95<u.lon<22.52 and 53.35<u.lat<53.7):continue
  l=g.LineString([t.transform(n.lon,n.lat) for n in w.nodes if n.location.valid()])
  if not l.intersects(b):continue
  if 'building' in w.tags: buildings+=1
  if 'highway' not in w.tags:continue
  c=l.intersection(b); x=l.intersection(b.boundary)
  ways[w.id]=dict(tags=dict(w.tags),length=c.length,seams=x.wkt,inside=[n.ref for n,xy in zip(w.nodes,l.coords) if b.covers(g.Point(xy))],geometry=c.wkt)
for i,v in ways.items():
 v['links']=[j for j,r in ways.items() if i!=j and set(v['inside']).intersection(r['inside'])]
 print(i,v['tags']['highway'],round(v['length']),v['links'],v['seams'] if 'EMPTY' not in v['seams'] else '',v['tags'] if 'ref' in v['tags'] or 'access' in v['tags'] else '')
print(nodes,relations,buildings,sum(v['length'] for v in ways.values()))
Path(__file__).with_suffix('.json').write_text(json.dumps([ways,nodes,relations,buildings],indent=2))
