"""Uruchom z korzenia repo przez wgpy.cmd."""
import csv
from pathlib import Path
import osmium as o
import shapely as sh

root = Path(__file__).parent
p = "Data/raw/osm/podlaskie-261108.osm.pbf"
cities = {3092528:"choroszcz",1745177:"zabludow",3091200:"wasilkow",
          3091199:"suprasl",3091197:"czarna-bialostocka"}
factory = o.geom.WKBFactory()
areas = {}
for obj in o.FileProcessor(p).with_areas(o.filter.IdFilter(list(cities))).with_filter(o.filter.EntityFilter(o.osm.AREA)):
    if not obj.from_way() and obj.orig_id() in cities:
        areas[cities[obj.orig_id()]] = sh.from_wkb(factory.create_multipolygon(obj))
assert len(areas)==5
for area in areas.values():
    sh.prepare(area)
rows = {c:[] for c in areas}
counts = dict.fromkeys(areas,0)
keys = ("maxheight","maxweight","hgv","maxaxleload")
for x in o.FileProcessor(p,o.osm.NODE|o.osm.WAY).with_locations().with_filter(
        o.filter.KeyFilter("building","highway","amenity","landuse","industrial","craft",*keys)):
    way = x.is_way()
    pt = x.nodes[0].location if way else x.location
    # Wstępny filtr obejmujący pięć miast i zapas na odcinki graniczne.
    if not (22.88<pt.lon<23.5 and 52.93<pt.lat<53.4):
        continue
    t = dict(x.tags)
    building = way and x.is_closed() and t.get("building","no")!="no"
    tags = [k+"="+v for k,v in t.items() if k.startswith(keys)]
    fuel = t.get("amenity")=="fuel"
    plant = t.get("landuse")=="industrial" or "industrial" in t or t.get("building") in ("industrial","warehouse") or "craft" in t
    road = "highway" in t and "ref" in t and way
    if not any((building,tags,fuel,plant,road)):
        continue
    if way and len(x.nodes)<2:
        continue
    geom = sh.from_wkb(factory.create_linestring(x)) if way else sh.Point(pt.lon,pt.lat)
    center = sh.Polygon(geom).representative_point() if building and len(x.nodes)>=4 else geom.centroid
    for city,area in areas.items():
        if not area.intersects(geom) and not area.contains(center):
            continue
        if building and area.contains(center):
            counts[city]+=1
        if tags or fuel or plant or road:
            kind = "fuel" if fuel else "industry" if plant else "road"
            if plant and t.get("name"):
                print(city,x.id,t["name"])
            rows[city].append([kind,"https://www.openstreetmap.org/"+("way/" if way else "node/")+str(x.id),
                               t.get("ref","") if road else "",t.get("name","") if "highway" in t else "",
                               round(center.x,6),round(center.y,6)," | ".join(tags),t.get("industrial") or t.get("craft") or t.get("building",""),t.get("highway","")])
for city,items in rows.items():
    (root/city).mkdir(exist_ok=True)
    with (root/city/"osm.csv").open("w",encoding="utf8",newline="") as f:
        csv.writer(f,lineterminator="\n").writerows([["typ","osm","ref","ulica","lon","lat","limity","podtyp","highway"],*items])
    print(city,counts[city],sum(bool(i[6]) for i in items),sum(i[0]=="fuel" for i in items),sorted(set(i[2]+" "+i[3] for i in items if i[2])))
