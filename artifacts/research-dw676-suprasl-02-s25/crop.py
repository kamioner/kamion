from PIL import Image
import pathlib, json,shapely.geometry as s
d=pathlib.Path(__file__).parent
im=Image.open(d/'full.png')
out=Image.new('RGB',(800,400))
for i,(x,y) in enumerate([(781109,597340),(781477,597636),(782455,598690),(782025,597490),(781270,597475),(782321,598435),(782870,598730),(781790,597470)]):
    a=x-781067;b=599295-y
    out.paste(im.crop((a-100,b-100,a+100,b+100)),(200*(i%4),200*(i//4)))
out.save(d/'tiles.png')
B=s.box(781067,597247,783115,599295)
for f in json.load(open('research/refs-dw676-suprasl-02/osm.json',encoding='utf8'))['features']:
    g=s.shape(f['geometry']);p=f['properties'];h=p.get('highway')
    if f['id'] in ['w985270439','w314135167','w755592694','w1470061759','w1470061760'] or (h and h not in ['path','footway','cycleway'] and g.intersects(B.boundary)):
        print(f['id'],h,p.get('name',''),p.get('building',''),str(g.intersection(B.boundary) if g.intersects(B.boundary) else g)[:85])
