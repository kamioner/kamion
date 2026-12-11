import rasterio,glob,json
from rasterio.merge import merge
from PIL import Image,ImageDraw
from shapely.geometry import shape,box
import pathlib
d=pathlib.Path(__file__).parent
b=(781067,597247,783115,599295)
src=[rasterio.open(x) for x in glob.glob('Data/raw/gugik/*orto*/*.tif') if not rasterio.coords.disjoint_bounds(rasterio.open(x).bounds,b)]
a,t=merge(sorted(src,key=lambda x:x.name),bounds=b,res=1,indexes=[1,2,3],method='last')
im=Image.fromarray(a.transpose(1,2,0));im.save(d/'full.png')
dr=ImageDraw.Draw(im)
for f in json.load(open('research/refs-dw676-suprasl-02/osm.json',encoding='utf8'))['features']:
    g=shape(f['geometry']);p=f['properties'];h=p.get('highway')
    if h in ['secondary','tertiary','service','residential','unclassified']:
        dr.line([(x-b[0],b[3]-y) for x,y in g.coords],fill='cyan',width=2)
    if h in ['crossing','bus_stop'] or p.get('landuse')=='industrial' or p.get('building') in ['industrial','warehouse'] or p.get('junction')=='roundabout' or p.get('name')=='Sadzawki' or (h=='service' and g.distance(shape({'type':'Point','coordinates':[782025,597480]}))<70):
        print(f['id'],h,round(g.centroid.x),round(g.centroid.y),p.get('name',''),p.get('access',''))
im.resize((820,820)).save(d/'map.png')
