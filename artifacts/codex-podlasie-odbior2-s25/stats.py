from archive import *
from PIL import Image,ImageDraw
import re,numpy as np
out=proof
allrows=[]
for j,i in enumerate(ids):
 s=i[-7:]
 comp=Image.new('RGB',(960,4*180))
 for row,mode in enumerate(('High-clear','High-overcast','Low-clear','Low-overcast')):
  d=out/s/mode
  frames=sorted(d.glob('route-*.png'))
  if not frames:frames=sorted(d.glob("*.png"))
  if not frames or not (d/"stats.txt").exists():continue
  for k,p in enumerate([frames[0],frames[len(frames)//2],frames[-1]]):
   with Image.open(p) as im:comp.paste(im.resize((320,180)),(320*k,row*180))
   ImageDraw.Draw(comp).text((320*k+2,row*180+2),s+' '+mode+' '+p.stem,stroke_width=1,stroke_fill='black')
  stats=[]
  for line in (d/'stats.txt').read_text(encoding='utf-8-sig').splitlines():
   a=re.search(r'^(.*): objects=.*drawsEst=(\d+).*trisExact=(\d+)',line)
   if a:stats.append([a[1],int(a[2]),int(a[3])])
   b=re.search(r'instanced .*: draws (\d+).*trianglesExact (\d+)',line)
   if b:stats[-1][1]+=int(b[1]);stats[-1][2]+=int(b[2])
  allrows.extend([[s,mode]+x for x in stats])
  if row%2==0:
   p=np.percentile([x[1:] for x in stats],95,axis=0)
   print(s,mode,len(stats),len(list(d.glob('*.png'))),*np.ceil(p).astype(int),max(x[2] for x in stats),max(stats,key=lambda x:x[2])[0])
 comp.save(out/(s+'.jpg'),quality=92)
 if j%4==0:sheet=Image.new('RGB',(960,4*180))
 for k,p in enumerate([out/(i+'.jpg'),out/(s+'.jpg')]):
  if not p.exists():continue
  im=Image.open(p)
  if k==0:im=im.crop((0,0,960,320))
  else:im=im.crop((0,0,960,360))
  sheet.paste(im.resize((480,180)),(480*k,j%4*180))
 if j%4==3:sheet.save(out/('review'+str(j)+'.jpg'),quality=94)
with (out/'stats.csv').open('w',newline='') as f:
 w=csv.writer(f);w.writerow(['tile','mode','camera','drawsEstWithInstances','trisWithInstances']);w.writerows(allrows)

