from pathlib import Path
import osmium, json, pyproj, shapely.geometry as geo
out=Path(__file__).parent
tr=pyproj.Transformer.from_crs(4326,2180,always_xy=True)
box=geo.box(770827,589055,772875,591103)
roads=[]
for w in osmium.FileProcessor('Data/raw/osm/podlaskie-261108.osm.pbf').with_locations().with_filter(osmium.filter.EntityFilter(osmium.osm.WAY)).with_filter(osmium.filter.KeyFilter('highway')):
    if len(w.nodes)<2: continue
    n=w.nodes[0]
    if not (22.8<n.lon<23.4 and 52.9<n.lat<53.35): continue
    line=geo.LineString([tr.transform(n.lon,n.lat) for n in w.nodes])
    if not line.intersects(box): continue
    g=line.intersection(box)
    tags={k:v for k,v in w.tags if k in 'name highway oneway access hgv weight maxweight width maxwidth maxheight vehicle motor_vehicle surface lanes'.split()}
    roads.append(dict(id=w.id,tags=tags,geometry=geo.mapping(g),seams=geo.mapping(g.intersection(box.boundary))))
(out/'osm.json').write_text(json.dumps(roads,ensure_ascii=False),encoding='utf8')
