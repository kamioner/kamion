from pathlib import Path
import csv,math
from PIL import Image,ImageDraw,ImageStat
o=Path('../../../artifacts/codex-ktl-q7-odbior-s25')
b=o.parent/'codex-ktl-q6-odbior-s25'
def read(p):return list(csv.DictReader(p.open(encoding='utf-8-sig')))
for group in ('photos','seams'):
 def cams(d):return (d/group/'cameras.txt').read_text(encoding='utf-8-sig').splitlines()
 print(group,len(cams(o)),len(set(cams(o))-set(cams(b))))
 for weather in ('clear','overcast'):
  sheet=Image.new('RGB',(800,744))
  for i,p in enumerate(sorted(p for p in (o/group).glob('*'+weather+'.png') if '-road-' not in p.name and '-margin-' not in p.name)):
   if '-road-' in p.name:continue
   for j,d in enumerate((b,o)):
    im=Image.open(d/group/p.name).convert('RGB')
    assert im.size==(1280,720) and ImageStat.Stat(im.convert('L')).stddev[0]>0
    x,y=(i%2*2+j)*200,i//2*124
    sheet.paste(im.resize((200,112)),(x,y))
    if not j:ImageDraw.Draw(sheet).text((x,y+111),p.name)
  sheet.save(o/f'{group}-{weather}.png')
for p in (o/'photos').glob('*wheel.csv'):
 rows=read(p)
 for r in (rows[:1024],rows[1024:]):
  if r:
   dif=[abs(float(i['sceneTop'])-float(i['ktlTop'])) for i in r]
   print(p.name,len(r),max(dif),sum(x>.02 for x in dif),r[dif.index(max(dif))]['along'])
for d in (b,o):
 rows=read(d/'drive/frames.csv')
 v=sorted(float(i['ms']) for i in rows)
 print(len(v),[v[math.ceil(q*len(v))-1] for q in (.5,.95,.99,1)],sum(x>100 for x in v),max(int(i['allocated_bytes']) for i in rows)/1048576)
v=[float(i['publication_ms']) for i in read(o/'drive/publication.csv')]
print('pub',len(v),sum(x>4 for x in v),sum(x>100 for x in v))
for p in sorted((o/'seams').glob('edge*.csv')):
 rows=read(p)
 print(p.name,len(rows),sum('MISS' in r.values() for r in rows),max(abs(float(i['north_z'])-float(i['south_z'])) for i in rows))

for w in ('clear','overcast'):
 files=sorted((o/'photos').glob('*-road-*'+w+'.png'))+sorted((o/'photos').glob('*-margin-*'+w+'.png'))
 sheet=Image.new('RGB',(800,len(files)*243))
 for i,p in enumerate(files):
  for j,d in enumerate((b,o)):
   sheet.paste(Image.open((d if j else d/'fixed')/'photos'/p.name).resize((400,225)),(400*j,243*i))
  ImageDraw.Draw(sheet).text((0,243*i+225),p.name)
 sheet.save(o/f'road-{w}.png')
