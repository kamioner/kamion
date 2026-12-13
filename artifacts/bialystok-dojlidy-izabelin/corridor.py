import json,math,pathlib,heapq
p=pathlib.Path(__file__).parent
g=json.loads((p.parent.parent/'Data/Regions'/p.name/'roads.graph.json').read_text())
adj={}
for e in g['edges']:
 a,b=e['from'],e['to']
 if e['attrs']['oneway']['v']=='no':
  for i,j in [(a,b),(b,a)]:adj.setdefault(i,[]).append((j,e['length_m'],e['osm_way']))
def node(w):return next(n['id'] for n in g['nodes'] if n['id'].startswith('Bw'+str(w)+':'))
q=[(0,node(1390698138),[])]
seen=set()
while q:
 d,i,path=heapq.heappop(q)
 if i in seen:continue
 seen.add(i)
 if i==node(208415200):
  print('W-E graph bidirectional only, m',round(d,3),path)
  break
 for j,l,w in adj.get(i,[]):heapq.heappush(q,(d+l,j,path+[w]))
else:print('W-E disconnected')
for e in g['edges']:
 if e['osm_way'] in (977514050,977514049,208415200,1390698138):
  print(e['id'],{k:v['v'] for k,v in e['attrs'].items()})
  xy=e['geometry']
  radii=[]
  for a,b,c in zip(xy,xy[1:],xy[2:]):
   cross=abs((b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1]))
   if cross:radii.append(math.dist(a,b)*math.dist(b,c)*math.dist(c,a)/(2*cross))
  if radii:print('min R 3 OSM vertices, m',round(min(radii),2))
