import osmium as o,json,pyproj,shapely.geometry as g,csv,rasterio as rio
from rasterio.merge import merge
from PIL import Image
from pathlib import Path
d=Path(__file__).parent
rid=d.name[5:]
B=(781067,589055,783115,591103)
T=pyproj.Transformer.from_crs(4326,2180,always_xy=True).transform
U=pyproj.Transformer.from_crs(2180,4326,always_xy=True).transform
b=g.box(*B)
if __name__=='__main__':
 files=json.load(open('Data/SourceManifests/wave-offline-orto-'+rid+'.json'))['files']
 im=Image.fromarray(merge([rio.open(f['local_path']) for f in files],bounds=B,res=.25,indexes=[1,2,3])[0].transpose(1,2,0))
 raw=Path('Data/raw/refs')/d.name
 im.save(raw/'tile.jpg',quality=95)
 bounds=g.MultiPoint([U(*x) for x in b.exterior.coords]).bounds
 with open(d/'osm.csv','w',encoding='utf8',newline='') as h:
  w=csv.writer(h); w.writerow(['id','name','tags','WKT_2180'])
  for a in o.FileProcessor('Data/raw/osm/podlaskie-261108.osm.pbf').with_locations().with_filter(o.filter.EntityFilter(o.osm.NODE|o.osm.WAY)):
   n=a.is_node()
   if n and not len(a.tags):continue
   if not n and len(a.nodes)<2:continue
   l=a.location if n else a.nodes[0].location
   if not l.valid() or not(bounds[0]-.02<l.lon<bounds[2]+.02 and bounds[1]-.02<l.lat<bounds[3]+.02):continue
   t=dict(a.tags)
   if not set(t)&set('highway barrier traffic_sign crossing public_transport railway landuse entrance amenity'.split()) and a.id not in [318838827,234838470,884075752]:continue
   s=g.Point(T(l.lon,l.lat)) if n else g.LineString([T(x.lon,x.lat) for x in a.nodes])
   if not b.intersects(s):continue
   name=t.pop('name','') if 'highway' in t else ''
   w.writerow([('n' if n else 'w')+str(a.id),name,' '.join(k+'='+v for k,v in t.items() if k.split(':')[0] in 'ref highway lanes oneway turn junction access hgv maxspeed maxweight maxheight maxwidth maxlength maxaxleload motor_vehicle vehicle surface lit sidewalk crossing traffic_signals traffic_sign barrier bus_bay bus public_transport railway landuse entrance service amenity direction width priority'.split()),s.wkt])
