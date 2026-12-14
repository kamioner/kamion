from pathlib import Path
import numpy as np,shapely as s,pyogrio.raw as raw,csv
from PIL import Image,ImageDraw,ImageFont
D=Path(__file__).parent
rows=list(csv.DictReader((D/'plan.csv').open(encoding='utf-8-sig')))
osm=np.load(D/'osm.npz',allow_pickle=True)
im=Image.new('RGB',(1690,2000),'#faf8f1')
g=ImageDraw.Draw(im)
def pt(x,y):return round((x-672000)*.0074)+65,round((735000-y)*.0074)+140
def label(x,y,t,z=22,b=False):
    g.text((x,y),t,font=ImageFont.truetype('arialbd.ttf' if b else 'arial.ttf',z),fill='#142f39',stroke_width=2,stroke_fill='#faf8f1')
colors=['#238673','#f0b765','#c790c2','#99bed9','#e5e6df','#fa6551']
for r in rows:
    a,b,c,d=map(int,r['bbox'].split())
    g.rectangle([pt(a,d),pt(c,b)],colors[5 if 0<int(r['priorytet'])<=20 else int(r['etap'])])
for line,t in zip(s.from_wkb(osm['lines']),osm['tags']):
    if t[1] in ('motorway','primary','trunk','secondary','tertiary'):
        g.line([pt(*p) for p in line.coords],'#293c47' if t[0] else '#929896',2 if t[0] and len(t[0])<3 else 1)
for name in ['pow','woj']:
    a=raw.read(D/(name+'.xml'))
    for code,geom in zip(a[3][1],a[2]):
        if code.startswith('20'):
            for poly in s.get_parts(s.from_wkb(geom)):
                g.line([pt(*p) for p in poly.exterior.coords],'#536871' if name=='pow' else '#102d3a',1 if name=='pow' else 4)
for n,x,y in osm['cities']:
    if n in [r['centrum'] for r in rows]:
        u,v=pt(float(x),float(y))
        g.ellipse((u-6,v-6,u+6,v+6),'#132537','white')
        label(u+9,v-26,n,23,True)
label(55,28,'Podlaskie   /   pokrycie i kolejność prac',44,True)
label(56,88,'EPSG:2180    •    pole 2048 × 2048 m    •    granice województwa i powiatów    •    wybrane drogi OSM')
for i,name in enumerate(['Istniejące bbox','S i DK','Miasta i przemysł','DW','Pozostałe','Pierwsze 20']):
    g.rectangle((1320,480+i*55,1354,514+i*55),colors[i])
    label(1370,484+i*55,name)
g.line((1320,850,1468,850),'black',5)
label(1320,867,'20 km')
label(55,1950,'© OpenStreetMap contributors (ODbL)   •   GUGiK, Państwowy Rejestr Granic   •   plan s25')
im.save(D/'mapa-pokrycia.png')
im.thumbnail((560,660))
im.save(D/'podglad.png')
