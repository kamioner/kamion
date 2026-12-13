import json,csv,pathlib
P=pathlib.Path
r='bialystok-dojlidy-solniczki'
g=json.loads(P('Data/Regions',r,'roads.graph.json').read_text(encoding='utf8'))
nodes={n['id']:n for n in g['nodes']}
with (P(__file__).parent/'boundary.csv').open('w',newline='') as f:
 w=csv.writer(f)
 w.writerow(['id','E','N','terrain','class','oneway','lanes'])
 for e in g['edges']:
  for k in ['from','to']:
   n=nodes[e[k]]
   if n.get('boundary'):
    w.writerow([n['id'],n['x'],n['y'],n['z_terrain'],*[e['attrs'].get(a,{}).get('v') for a in ('highway','oneway','lanes')]])
for p in ['Data/Streaming/route_links.yaml','game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming/route_links.json','Data/Streaming/route_links.bialystok-candidates.csv']:
 print(p, [s for s in P(p).read_text(encoding='utf8').splitlines() if r in s])
print('north graph',P('Data/Regions/bialystok-dojlidy-gorne/roads.graph.json').exists())
