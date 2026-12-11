from teren import *
from shapely.wkt import loads
from shapely.geometry import Polygon
rows=[(i,json.loads(z),loads(g)) for k,i,z,g,_ in list(csv.reader((p/'osm.csv').open(encoding='utf8')))[1:]]
for i,z,l in rows:
 h=z.get('highway')
 if h=='tertiary' or i in ['163054273','764576078','41529017'] or h=='bus_stop' or h=='crossing' or 'maxheight' in z or h in ['residential','service','unclassified'] and l.intersects(b.boundary):
  print(i,z.get('name',h),z.get('lanes','-'),z.get('maxspeed','-'),z.get('oneway','-'),z.get('bus_bay',''),xy(*l.coords[0]),xy(*l.coords[-1]))
 if i in ['686846911','686846915','764576064']:
  g=Polygon(l)
  print(i,g.bounds,g.intersection(b).area)
  for j,u,r in rows:
   if u.get('highway') in ('service','tertiary','unclassified') and r.distance(g)<10:print(j,u.get('access'),str(r.intersection(g.buffer(10)))[:85])
from collections import Counter
print(Counter(z.get('crossing') for i,z,l in rows if z.get('highway')=='crossing'))
for i,z,l in rows:
 if i in ['806066937','986449121','986449123','1559862408','1012348101','764576078','686846911']:
  print(i,[(j,u.get('highway'),u.get('access')) for j,u,r in rows if 'highway' in u and j!=i and set(l.coords)&set(r.coords)])
print([(i,z.get('name')) for i,z,l in rows if z.get('oneway')=='yes' and z.get('highway')!='tertiary'])
print([(i,z.get('bus_bay')) for i,z,l in rows if 'bus_bay' in z])
with (p/'drogi.csv').open('w',encoding='utf8',newline='') as h:
 w=csv.writer(h)
 keys='highway name surface lanes turn:lanes oneway maxspeed maxspeed:forward maxspeed:backward maxweight maxheight hgv access'.split()
 w.writerow(['id',*keys,'E1','N1','E2','N2','szew'])
 for i,z,l in rows:
  if l.geom_type=='LineString' and z.get('highway') in ('primary','secondary','tertiary','unclassified','residential','service','living_street'):
   w.writerow([i,*[z.get(k,'') for k in keys],*l.coords[0],*l.coords[-1],l.intersection(b.boundary).wkt])
