import osmium as o
from shapely.geometry import LineString,box
from pyproj import Transformer
t=Transformer.from_crs(4326,2180,always_xy=True)
a=box(701195,609535,703243,611583)
for x in o.FileProcessor('Data/raw/osm/podlaskie-261108.osm.pbf').with_locations().with_filter(o.filter.EntityFilter(o.osm.WAY|o.osm.RELATION)):
 if x.is_relation():
  if x.tags.get('type')=='restriction' and any(m.type=='w' and m.ref==287235536 for m in x.members):print(x.id,dict(x.tags),list(map(str,x.members)))
 elif x.id==287235536:
  l=LineString([t.transform(n.lon,n.lat) for n in x.nodes])
  s=l.intersection(a)
  print(dict(x.tags),s,s.length)
  for b in [box(701195,607487,703243,609535),box(699147,609535,701195,611583)]:
   print(s.intersection(l.intersection(b)),s.distance(l.intersection(b)))
