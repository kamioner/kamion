from photos import *
from PIL import Image
import io
W='https://mapy.geoportal.gov.pl/wss/service/PZGIK/ORTO/WMS/HighResolution'
def url(k):
 return (W.replace('HighResolution','StandardResolution') if k in ['dk65-grajewo-0'+str(n) for n in range(5,10)]+['dw670-01'] else W)+'?SERVICE=WMS&VERSION=1.1.1&REQUEST=GetMap&LAYERS=Raster&STYLES=&SRS=EPSG:2180&BBOX='+','.join(str(int(v)) for v in R[k][1:])+'&WIDTH=1536&HEIGHT=1536&FORMAT=image/jpeg'
def dest(k):return Path('Data/raw/refs/refs-'+k+'/orto.jpg')
if __name__=='__main__':
 done=[f.stem for f in D.glob('*.photo')]
 last=0
 for k in R:
  if dest(k).exists() or Path('Data/raw/derived',k,'ortho_0p25m.tif').exists():continue
  try:
   if time.time()-last>7:
    _,j=max((min(math.dist(c,centers[n]) for n in done),j) for j,c in centers.items())
    done.append(j)
    try:fetch(j)
    except Exception as e: print(e)
    last=time.time()
   r=S.get(url(k),timeout=15)
   im=Image.open(io.BytesIO(r.content))
   assert im.size==(1536,1536) and im.convert('L').getextrema()[1]-im.convert('L').getextrema()[0]>25
   dest(k).parent.mkdir(exist_ok=True)
   dest(k).write_bytes(r.content)
  except Exception as e:print(k,str(e)[:70])
 print(sum(dest(k).exists() for k in R))

