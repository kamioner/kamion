import osmium,json
from pathlib import Path
from pyproj import Transformer
from shapely.geometry import LineString,Polygon,Point
a=Path(__file__).parent
d=Path('Data/Regions')/a.name
g=json.loads((d/'roads.graph.json').read_text(encoding="utf8"))
tr=Transformer.from_crs(4326,2180,always_xy=True).transform
ids={318838827,234838470,884075752}
roads={e['osm_way'] for e in g['edges']}
plots={}; gates={}; tags={}
def attrs(o):
    return {k:v for k,v in o.tags if k.split(':')[0] in 'access barrier vehicle motor_vehicle hgv maxweight maxlength maxheight maxwidth width oneway landuse highway service'.split()}
class Handler(osmium.SimpleHandler):
    def node(self,n):
        if 'barrier' in n.tags and 23<n.location.lon<24 and 52<n.location.lat<54:
            x,y=tr(n.location.lon,n.location.lat)
            if 780990<x<781900 and 590000<y<591103:gates[n.id]=(x,y,attrs(n))
    def way(self,w):
        if w.id in ids:plots[w.id]=Polygon([tr(n.lon,n.lat) for n in w.nodes])
        if w.id in roads|ids:tags[w.id]=attrs(w)
Handler().apply_file('Data/raw/osm/podlaskie-261108.osm.pbf',locations=True)
out={}
for i,p in plots.items():
    out[i]=dict(tags=tags[i],gates={k:v for k,v in gates.items() if p.distance(Point(*v[:2]))<10},crossings=[])
    for e in g['edges']:
        l=LineString(e['geometry'])
        if l.crosses(p):
            out[i]['crossings'].append([e['osm_way'],str(l.intersection(p.boundary)),e['attrs'].get('width'),tags.get(e['osm_way'])])
(a/'yards.json').write_text(json.dumps(out,indent=2))
(a/'access.json').write_text(json.dumps(tags,indent=2))
for k,v in out.items():print(k,v)
