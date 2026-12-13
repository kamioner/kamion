from report import *
from PIL import ImageOps
def overlay(k):
 _,x,y,u,v=R[k]
 if dest(k).exists():im=Image.open(dest(k)).convert('RGB')
 else:
  with rasterio.open('Data/raw/derived/'+k+'/ortho_0p25m.tif') as f:
   im=Image.fromarray(f.read(out_shape=(3,1536,1536)).transpose(1,2,0))
 sx=im.width/(u-x)
 d=ImageDraw.Draw(im)
 def xy(p):return ((p.x-x)*sx,(v-p.y)*sx)
 for i,t,l in lines(k):
  if t.get('highway') in classes[:10]+['construction']:
   for a in np.arange(0,l.length,12):
    b,c=xy(l.interpolate(a))
    d.ellipse((b-1,c-1,b+1,c+1),fill='magenta')
 for i,t,g in F[k]:
  color='cyan' if t.get('barrier') else 'yellow' if t.get('railway')=='level_crossing' else None
  if color:
   b,c=xy(midpoint(g))
   d.rectangle((b-5,c-5,b+5,c+5),outline=color,width=2)
 for r in csv.DictReader(Path('research/refs-'+k+'/manifest.csv').open(encoding='utf8')):
  if r['zakres']=='lokalne':
   b,c=xy(Point(float(r['E2180']),float(r['N2180'])))
   d.ellipse((b-4,c-4,b+4,c+4),outline='lime',width=2)
 im.save(dest(k).parent/'kontrola.jpg',quality=90)
if __name__=='__main__':
 render()
 sample=Image.new('RGB',(960,720))
 for j,k in enumerate(R):
  overlay(k)
  if j%5==0 and j<180:
   rows=list(csv.DictReader(Path('research/refs-'+k+'/manifest.csv').open(encoding='utf8')))
   sample.paste(ImageOps.contain(Image.open(dest(k).parent/rows[0]['plik']),(160,120)),(j//5%6*160,j//30*120))
 sample.save(D/'proba.jpg')
