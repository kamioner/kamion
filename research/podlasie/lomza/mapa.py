import json,pathlib,collections,csv
p=pathlib.Path('artifacts/research-podlasie-lomza-s25')
p.mkdir(parents=True,exist_ok=True)
rows=json.loads((p/'osm.json').read_text())
d=pathlib.Path('research/podlasie/lomza')
from PIL import Image,ImageDraw,ImageFont
im=Image.new('RGB',(960,920),'#f6f3eb')
draw=ImageDraw.Draw(im)
def xy(pt):return round((pt[0]-21.94)*4350),round((53.24-pt[1])*7250)-85
def label(x,y,s,size=16,color='#193952'):
 draw.text((x,y),s,font=ImageFont.truetype('arialbd.ttf',size),fill=color,stroke_width=2,stroke_fill='#f6f3eb')
for _,i,t,g in rows:
 c={'forest':'#c3d9b8','industrial':'#edc782','residential':'#dfdfda','meadow':'#e0e9ce'}.get(t.get('landuse'))
 if t.get('water')=='river':c='#63b5cd'
 if c and len(g)>2:draw.polygon(list(map(xy,g)),c)
def style(t):
 h=t.get('highway','').split('_')[0]
 if t.get('waterway')=='river':return 1,'#63b5cd',6 if t.get('name')=='Narew' else 2
 if 'maxweight' in t:return 6,'#cf3934',4
 if h in ('trunk','motorway'):return 5,'#153e56',5
 if h in ('primary','secondary'):return 4,'#537591',3
 if h=='tertiary':return 3,'#8498a6',2
 if h in ('residential','unclassified'):return 2,'#b3b6b5',1
 return 0,'',0
for _,i,t,g in sorted(rows,key=lambda a:style(a[2])):
 z,c,w=style(t)
 if z:draw.line(list(map(xy,g)),c,w)
for x,y,s in [(104,390,'760'),(93,200,'645'),(261,113,'S61 / 63'),(805,114,'64'),(462,787,'677'),(600,638,'679'),(733,572,'645'),(494,826,'63'),(510,319,'ŁOMŻA'),(702,242,'Piątnica'),(555,172,'Narew'),(85,505,'S61 / 63')]:label(x,y,s)
for n,(x,y) in enumerate([(22.0364,53.1609),(22.0309,53.1553),(22.0497,53.1589),(22.0933,53.2001),(22.0193,53.1439)],1):
 x,y=xy((x,y));draw.ellipse((x-11,y-11,x+11,y+11),'#6b3684');draw.text((x,y),str(n),'white',font=ImageFont.truetype('arialbd.ttf',15),anchor='mm')
draw.rectangle((0,0,960,49),'#f6f3eb');label(18,9,'ŁOMŻA   /   Tranzyt i dostawy',25);label(765,15,'1 km                     N ↑')
draw.line((820,25,885,25),'#193952',4)
draw.rectangle((0,850,960,920),'#f6f3eb')
label(16,858,'●  cele 1–5',16,'#6b3684');label(145,858,'maxweight',16,'#cf3934');label(311,858,'■  przemysł',16,'#ac7017')
label(16,888,'© OpenStreetMap contributors  •  openstreetmap.org/copyright  •  ODbL  •  podlaskie-261108',15)
im.save(d/'mapa.png')
