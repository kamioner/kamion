import osmium,json,networkx as nx
from pathlib import Path as P
g=json.loads(P('Data/Regions/podlaskie-095-161/roads.graph.json').read_bytes())
ids={e['osm_way'] for e in g['edges']}
class Tags(osmium.SimpleHandler):
 def way(self,w):
  if w.id in ids:
   t={k:v for k,v in w.tags if k.startswith(('hgv','access','maxweight','maxaxleload','maxheight','motor_vehicle','construction','ref','oneway','opening_date','bridge','highway'))}
   print(w.id,t)
Tags().apply_file('Data/raw/osm/podlaskie-261108.osm.pbf')
G=nx.Graph([(e['from'],e['to']) for e in g['edges']])
for c in nx.connected_components(G):print('component',len(c),[k.split(':')[0] for k in c if k.startswith('B')])
