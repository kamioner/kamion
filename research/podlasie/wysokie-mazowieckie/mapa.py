"""Run from this directory with a local OSM JSON export as argument."""
import csv
import json
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

root = Path(__file__).parent
elements = json.loads(Path(sys.argv[1]).read_bytes())['elements']
nodes = {e['id']: (e['lon'], e['lat']) for e in elements if e['type']=='node'}
im = Image.new('RGB',(960,840),'#faf7ed')
draw = ImageDraw.Draw(im)
font = ImageFont.truetype('arial.ttf',16)
bold = ImageFont.truetype('arialbd.ttf',18)

def xy(point):
    lon, lat = point
    return (round(480+(lon-22.51)*11600),round(395-(lat-52.916)*19200))

def label(point, s, color='#16334b'):
    draw.text(point,s,font=bold,fill=color,stroke_width=3,stroke_fill='#faf7ed')

roads = []
marks = []
rows = []
for e in elements:
    t = e.get('tags',{})
    pts = [nodes[i] for i in e.get('nodes',[]) if i in nodes]
    if e['type']=='node':
        pts = [nodes[e['id']]]
    if not pts:
        continue
    center = tuple(sum(a)/len(a) for a in zip(*pts))
    if 'highway' not in t and not (22.47 <= center[0] <= 22.55 and 52.897 <= center[1] <= 52.935):
        continue
    line = list(map(xy,pts))
    if t.get('landuse')=='industrial' and len(line)>2:
        draw.polygon(line,'#e0cce3')
    if t.get('waterway')=='river' and len(line)>1:
        draw.line(line,'#69bddd',3)
    if 'highway' in t and len(line)>1:
        typ = {'66':3,'678':2}.get(t.get('ref'),int(t.get('highway')=='tertiary'))
        roads.append((typ,line))
    if not (22.47 <= center[0] <= 22.55 and 52.897 <= center[1] <= 52.935):
        continue
    tags = {k:v for k,v in t.items() if k.startswith(('hgv','maxheight','maxweight','maxaxleload','traffic_sign','direction'))}
    if any(k.startswith(('hgv','maxheight','maxweight','maxaxleload')) for k in tags) or t.get('amenity')=='fuel' or t.get('junction')=='roundabout':
        rows.append([f"https://www.openstreetmap.org/{e['type']}/{e['id']}",t.get('name','') if t.get('amenity')!='fuel' else 'stacja',t.get('ref',''),*center,json.dumps(tags,ensure_ascii=False)])
    marker = {295708214:'B',295711633:'A',282476778:'C'}.get(e['id'])
    if marker or t.get('hgv')=='no' or t.get('amenity')=='fuel' or t.get('junction')=='roundabout':
        marks.append((marker or ('!' if 'hgv' in t else 'F' if 'amenity' in t else ''),xy(center)))
with (root/'osm.csv').open('w',encoding='utf8',newline='') as f:
    csv.writer(f).writerows([['osm','name','ref','mean_lon','mean_lat','tags'],*rows])
for i,line in sorted(roads):
    draw.line(line,['#c2c9c8','#527481','#c08409','#bb4331'][i],[1,3,5,6][i])
draw.rectangle((0,0,960,44),'#16334b')
draw.text((18,10),'WYSOKIE MAZOWIECKIE    /    Układ drogowy i punkty dostaw                                      N ↑',font=bold,fill='white')
for s,(u,v) in sorted(marks):
    r = 11 if s else 4
    draw.ellipse((u-r,v-r,u+r,v+r),{'!':'#a61625','F':'#007467','':'white'}.get(s,'#16334b'),outline='#16334b')
    draw.text((u,v),s,font=font,anchor='mm',fill='white')
for u,v,s in [(75,136,'← Zambrów'),(330,275,'Zambrowska'),(655,170,'Warszawska'),(526,517,'1 Maja'),(295,498,'Ludowa'),(20,300,'al. Samorządu'),(20,321,'Terytorialnego'),(299,594,'al. Niepodległości'),(534,682,'DK66 ↓')]:
    label((u,v),s)
draw.rectangle((0,758,960,840),'#faf7ed')
for u,s,c in [(15,'DK66','#bb4331'),(93,'DW678','#986000'),(182,'drogi lokalne klasy tertiary','#527481'),(433,'F  paliwo','#007467'),(538,'!  B-5','#a61625'),(620,'○  ronda     lila = przemysł','#693f77')]:
    label((u,762),s,c)
draw.text((15,790),'A   mleczarnia                 B   skład budowlany                 C   szpital                   Punkty adresowe, bez lokalizacji bram',font=font,fill='#16334b')
draw.text((15,815),'© OpenStreetMap contributors  •  openstreetmap.org/copyright  •  ODbL 1.0   |   14 XII 2026   |   Do projektowania gry',font=font,fill='#16334b')
im.save(root/'mapa.png')


