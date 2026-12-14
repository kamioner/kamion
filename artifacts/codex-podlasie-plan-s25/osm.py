from pathlib import Path
import osmium as o, shapely as s, numpy as np, pyogrio.raw as raw
from pyproj import Transformer
D=Path(__file__).parent
P=Path('Data/raw/osm/podlaskie-261108.osm.pbf')
factory=o.geom.WKBFactory()
proj=Transformer.from_crs(4326,2180,always_xy=True).transform
roads=[] 
build=[]
industry=[]
cities=[]
for w in o.FileProcessor(P).with_locations().with_filter(o.filter.KeyFilter('highway','building','landuse','place')):
    t=w.tags
    if w.is_node() and t.get('place') in ('town','city'):
        cities.append([t.get('name'),*proj(w.location.lon,w.location.lat)])
    if not w.is_way(): continue
    h=t.get('highway','').split('_')[0]
    road=h in 'motorway trunk primary secondary tertiary residential unclassified service living street'.split()
    if not (road or (w.is_closed() and ('building' in t or t.get('landuse')=='industrial'))): continue
    try: geom=bytes.fromhex(factory.create_linestring(w))
    except RuntimeError: continue
    if road: roads.append((geom,t.get('ref',''),h,w.id))
    elif 'building' in t: build.append(geom)
    else: industry.append(geom)
def coords(g):
    return s.transform(s.from_wkb(g),proj,interleaved=False)
np.savez(D/'osm.npz',lines=s.to_wkb(coords([r[0] for r in roads])),tags=np.array([r[1:] for r in roads]),build=s.get_coordinates(s.centroid(coords(build))),industry=s.to_wkb(coords(industry)),cities=cities)
print(len(roads),len(build),len(industry))
