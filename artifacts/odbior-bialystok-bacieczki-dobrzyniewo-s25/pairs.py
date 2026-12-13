from PIL import Image,ImageDraw
from pathlib import Path
import math,csv,json
a=Path(__file__).parent
ref=Path('research/refs-bialystok-bacieczki-dobrzyniewo')
rows=list(csv.DictReader((ref/'manifest.csv').open(encoding='utf-8-sig')))
def put(out,p,x,y,w,h):
 im=Image.open(p).convert("RGB");im.thumbnail((w,h));out.paste(im,(x,y))
for light in ('clear','overcast'):
 files=sorted((a/light).glob('*.png'))
 out=Image.new("RGB",(960,11*90))
 for i,p in enumerate(files):put(out,p,i%5*192,i//5*90,192,90)
 out.save(a/(light+'-all.png'))
files=sorted((a/'clear').glob('route-*.png'))+sorted((a/'clear').glob('edge-*.png'))
for k,group in enumerate([files[:4],files[4:7],files[7:]]):
 out=Image.new("RGB",(960,len(group)*244))
 for i,p in enumerate(group):
  for j,l in enumerate(('clear','overcast')):put(out,a/l/p.name,480*j,i*244,480,222)
  ImageDraw.Draw(out).text((5,i*244+222),p.stem,'white')
 out.save(a/f'qa{k}.png')
for c in json.loads((a/'control_cameras.json').read_bytes())['cameras']:
 if not c['id'].startswith('route'):continue
 name=c['id'].replace('_','-')
 x,y,_=c['pos'];x+=771851;y+=598271
 dist=lambda r: math.hypot(x-float(r['E']),y-float(r['N']))
 r=min((r for r in rows if r['id'].startswith('O')),key=dist)
 print(name,r['id'],round(dist(r)),x,y)
 out=Image.new('RGB',(960,480))
 put(out,ref/r['plik'],0,0,480,480)
 for j,l in enumerate(('clear','overcast')):put(out,a/l/(name+'.png'),480,j*222,480,222)
 ImageDraw.Draw(out).text((488,450),f"{name}   High clear / overcast   {r['id']}   d = {dist(r):.0f} m",'white')
 out.save(a/(name+'.png'))
for key,cam in [('7451024','route-s1681'),('8405936','qa-bridge'),('O16','qa-return')]:
 out=Image.new('RGB',(960,480))
 put(out,ref/(key+'.jpg'),0,0,480,450)
 for j,l in enumerate(('clear','overcast')):put(out,a/(('final-' if cam.startswith('qa') else '')+l)/(cam+'.png'),480,j*222,480,222)
 label='GUGiK 2024' if key=='O16' else 'Athantor / Wikimedia Commons / CC BY-SA 4.0'
 ImageDraw.Draw(out).text((5,454),label+'  '+key+'                         '+cam+'   High clear / overcast','white')
 out.save(a/('ref-'+key+'.png'))
