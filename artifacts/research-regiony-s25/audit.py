from ortho import *
import rasterio,numpy as np
from shapely import wkt,get_parts
from PIL import ImageDraw
from scipy.ndimage import map_coordinates
roads=json.loads((D/'roads.json').read_text('utf8'))
classes='motorway trunk primary secondary tertiary motorway_link trunk_link primary_link secondary_link tertiary_link unclassified residential living_street service construction'.split()
def lines(k):
 return [(i,t,l) for i,t,w in roads[k] if t.get('highway') in classes for l in get_parts(wkt.loads(w)) if l.geom_type=='LineString']
def audit(k):
 a=lines(k)
 if not a:return None
 _,x,y,u,v=R[k]
 if dest(k).exists():im=Image.open(dest(k)).convert('RGB')
 else:
  with rasterio.open('Data/raw/derived/'+k+'/ortho_0p25m.tif') as f:
   assert max(abs(b-c) for b,c in zip(f.bounds,(x,y,u,v)))<1
   im=Image.fromarray(f.read(out_shape=(3,2048,2048)).transpose(1,2,0))
 sx=im.width/(u-x)
 gray=np.array(im.convert('L'),dtype=float)
 stats=[]
 rank=min(classes.index(t['highway']) for _,t,l in a)
 for i,t,l in a:
  if classes.index(t['highway'])>max(4,rank) or l.length<25:continue
  for d in np.arange(12,l.length-10,40):
   p=l.interpolate(d)
   if min(p.x-x,u-p.x,p.y-y,v-p.y)<18:continue
   q=l.interpolate(d+5)
   theta=math.atan2(q.y-p.y,q.x-p.x)
   c,s=math.cos(theta),math.sin(theta)
   z,h=np.mgrid[-14:15,-5:6]
   profile=map_coordinates(gray,[(v-p.y-s*h-c*z)*sx-.5,(p.x-x+c*h-s*z)*sx-.5],order=1).mean(axis=1)
   dif=np.abs(profile[2:]-profile[:-2])
   left,right=dif[14:23],dif[3:12][::-1]
   delta=(int(left.argmax())-int(right.argmax()))/2
   score=min(left.max(),right.max())
   stats.append((score,delta,p.x,p.y,i,theta))
 if not stats:return None
 strong=[r for r in stats if r[0]>=20]
 suspect=[r for r in strong if abs(r[1])>=2.5]
 score,delta,e,n,i,theta=max(suspect or strong or stats)
 crop=im.crop(tuple(round(b*sx) for b in (e-x-80,v-n-80,e-x+80,v-n+80))).resize((160,160))
 draw=ImageDraw.Draw(crop)
 for j,t,l in a:
  if j==i:
   for d in np.arange(0,l.length,9):
    p=l.interpolate(d)
    draw.ellipse((p.x-e+79,n-p.y+79,p.x-e+81,n-p.y+81),fill='magenta')
 draw.rectangle((75,75,85,85),outline='yellow')
 return crop,[len(stats),len(strong),len(suspect),round(e,1),round(n,1),i,delta,round(score,1)]
if __name__=='__main__':
 results={}
 for ix,k in enumerate(R):
  if ix%36==0:sheet=Image.new('RGB',(960,960))
  r=audit(k)
  if r:
   crop,results[k]=r
   ImageDraw.Draw(crop).text((2,2),str(ix),fill='white',stroke_width=1,stroke_fill='black')
   sheet.paste(crop,(ix%6*160,ix%36//6*160))
  else:print('empty',k)
  if ix%36==35 or ix==len(R)-1:sheet.save(D/f'sheet{ix//36}.jpg',quality=92)
 (D/'audit.json').write_text(json.dumps(results))
 print(len(results))
