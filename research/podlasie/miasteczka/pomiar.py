from collections import Counter
import osmium as o
from math import cos,radians
p='Data/raw/osm/podlaskie-261108.osm.pbf'
places={}
for n in o.FileProcessor(p,o.osm.NODE).with_filter(o.filter.KeyFilter('place')):
    if n.id in (31574622,31575223,31603232,464006425,1854936941):
        places[n.tags['name']]=(n.location.lon,n.location.lat,n.tags['teryt:simc'],n.id)
counts={k:Counter() for k in places}
roads={k:set() for k in places}
for x in o.FileProcessor(p).with_locations().with_filter(o.filter.KeyFilter('building','highway','amenity','industrial','landuse','craft','man_made','maxheight','maxweight','hgv')):
    if x.is_relation(): continue
    way=x.is_way()
    if way and not x.nodes: continue
    first=x.nodes[0].location if way else x.location
    if not first.valid(): continue
    for town,(lon,lat,*_) in places.items():
        if abs(first.lon-lon)>.15 or abs(first.lat-lat)>.1: continue
        coords=[(v.lon,v.lat) for v in x.nodes if v.location.valid()] if way else [(first.lon,first.lat)]
        def inside(a,b):
            return ((a-lon)*111320*cos(radians(lat)))**2+((b-lat)*111320)**2<=2000**2
        if not any(inside(*pt) for pt in coords): continue
        t=dict(x.tags)
        if way and x.is_closed() and t.get('building','no')!='no' and inside(*coords[0]):
            counts[town][t['building']]+=1
        if t.get('highway') and t.get('ref'):
            roads[town].add((t['ref'],t.get('name','-')))
        limits={k:v for k,v in t.items() if k.startswith(('hgv','maxweight','maxheight'))}
        if limits or t.get('amenity')=='fuel' or t.get('landuse')=='industrial' or t.get('man_made')=='works' or t.get('industrial') or t.get('craft'):
            print(town,x.type_str()+str(x.id),t.get('name','-'),t.get('amenity',''),t.get('industrial',''),t.get('craft',''),limits)
for town in places:
    print(town,places[town],counts[town].total(),counts[town].most_common(8),sorted(roads[town]))
