import xml.etree.ElementTree as ET,collections
root=ET.parse('wide.tmp').getroot()
def tags(e):return {t.get('k'):t.get('v') for t in e.findall('tag')}
ways=[(w,tags(w)) for w in root.findall('way')]
from PIL import Image,ImageDraw,ImageFont
im=Image.new('RGB',(960,900),'#f6f3eb')
d=ImageDraw.Draw(im)
def label(x,y,s,size=16,c='#183447'):
 d.text((x,y),s,c,font=ImageFont.truetype('arialbd.ttf',size))
nodes={n.get('id'):((float(n.get('lon'))-21.875)*8700,70+(53.432-float(n.get('lat')))*14600) for n in root.findall('node')}
def pts(w):return [nodes[n.get('ref')] for n in w.findall('nd') if n.get('ref') in nodes]
for w,t in ways:
 p=pts(w)
 if len(p)<3:continue
 if t.get('landuse') in ('industrial','forest') or 'building' in t:
  d.polygon(p,{'industrial':'#decde0','forest':'#d7e5cd'}.get(t.get('landuse'),'#c8c0b3'))
for tier in range(3):
 for w,t in ways:
  if t.get('highway') not in ('primary','secondary','tertiary','unclassified','residential','service','living_street'):continue
  k={'63':2,'647':1,'63;647':2}.get(t.get('ref'),0)
  if tier==k:d.line(pts(w),['#939a9d','#00877d','#c44825'][k],[1,5,5][k])
for i,s in [('11294019494','C'),('3458560417','A'),('3458565207','B'),('2961949773','S'),('2963338548','S')]:
 x,y=nodes[i];print(i,x,y)
 d.ellipse((x-9,y-9,x+9,y+9),'#183447');label(x-5,y-9,s,15,'white')
d.rectangle((0,0,960,65),'#183447')
label(22,12,'KOLNO   /   tranzyt',28,'white')
label(335,22,'A  Kolejowa 1      B  Mickiewicza 34      C  Wojska Polskiego 56    S  paliwo      N ↑',16,'white')
d.rectangle((0,857,960,900),'white')
label(20,868,'DK63',18,'#c44825');label(105,868,'DW647',18,'#00877d')
label(250,870,'© OpenStreetMap contributors   •   openstreetmap.org/copyright   •   ODbL',15)
im.save('mapa.png')
print(len(ways),sum('highway' in t for w,t in ways))
print('Restrictions:',[(e.get('id'),k,v) for e in root for k,v in tags(e).items() if k.startswith(('maxheight','maxweight','hgv'))])
