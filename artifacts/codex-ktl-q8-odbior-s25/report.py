from pathlib import Path
import csv,math
from PIL import Image,ImageDraw,ImageStat
o=Path('../../../artifacts/codex-ktl-q8-odbior-s25')
b=Path('../../../artifacts/codex-ktl-q7-odbior-s25')
def read(p):return list(csv.DictReader(p.open(encoding='utf-8-sig')))
for group in ('photos','seams'):
 def cams(d):return (d/group/'cameras.txt').read_text(encoding='utf-8-sig').splitlines()
 print(group,len(cams(o)),len(set(cams(o))-set(cams(b))))
 for weather in ('clear','overcast'):
  sheet=Image.new('RGB',(800,868))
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
   sheet.paste(Image.open(d/'photos'/p.name).resize((400,225)),(400*j,243*i))
  ImageDraw.Draw(sheet).text((0,243*i+225),p.name)
 sheet.save(o/f'road-{w}.png')

from PIL import ImageChops
for group in ('photos','seams'):
 for p in (o/group).glob('*.png'):
  diff=ImageChops.difference(Image.open(p).convert('RGB'),Image.open(b/group/p.name).convert('RGB'))
  if diff.getbbox(): print('diff',p.name,round(sum(ImageStat.Stat(diff).mean)/3,4))
for run in ('cold','drive','repeat2','repeat3'):
 for root in (b,o):
  d=root/run
  frames=read(d/'frames.csv')
  pub=read(d/'publication.csv')
  steps=read(d/'steps.csv')
  assert len({r['frame'] for r in pub})==len(pub)
  assert len(read(d/'ready.csv'))==6
  peak=max(pub,key=lambda r:float(r['publication_ms']))
  print(run,root.name,peak['frame'],peak['publication_ms'],sum(float(r['publication_ms'])>4 for r in pub),
    max(float(r['ms']) for r in frames),sum(float(r['ms'])>100 for r in frames),
    round(max(int(r['allocated_bytes']) for r in frames)/1048576,2),
    max(float(r['ms']) for r in steps if r['tile'].endswith('092-092') and r['phase'].startswith('Seam')),
    max(float(r['ms']) for r in steps if r['tile'].endswith('092-091') and r['phase'].startswith('Point')),
    (d/'gate.txt').read_text(),(d/'stream.txt').read_text())
