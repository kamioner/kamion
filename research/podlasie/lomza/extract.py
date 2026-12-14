import osmium as o,json,pathlib
p=pathlib.Path('artifacts/research-podlasie-lomza-s25')
p.mkdir(parents=True,exist_ok=True)
rows=[]
def inside(x,y):return 21.94<x<22.16 and 53.10<y<53.24
keys=('maxweight','maxheight','hgv','maxweightrating')
def keep(t):return any(k.startswith(keys) for k in t) or t.get('amenity')=='fuel' or t.get('office') or t.get('industrial') or t.get('man_made')=='works'
class Extract(o.SimpleHandler):
 def node(self,n):
  if n.tags and inside(n.location.lon,n.location.lat) and keep(dict(n.tags)):rows.append(['node',n.id,dict(n.tags),[[n.location.lon,n.location.lat]]])
 def way(self,w):
  if not w.nodes or not w.nodes[0].location.valid() or not inside(w.nodes[0].lon,w.nodes[0].lat):return
  t=dict(w.tags)
  if keep(t) or set(t)&{'building','highway','landuse','waterway','water','railway'}:rows.append(['way',w.id,t,[[n.lon,n.lat] for n in w.nodes if n.location.valid()]])
Extract().apply_file('Data/raw/osm/podlaskie-261108.osm.pbf',locations=True,idx='sparse_mem_array')
(p/'osm.json').write_text(json.dumps(rows))
print(len(rows))
