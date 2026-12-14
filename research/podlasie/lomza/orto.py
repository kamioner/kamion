import sys,requests,pathlib,io,csv,hashlib
from PIL import Image,ImageDraw
sys.path.insert(0,'tools/refs')
import gugik_ortho as ort
d=pathlib.Path('research/podlasie/lomza')
a=pathlib.Path('artifacts/research-podlasie-lomza-s25')
pts=[
('S61 i 760, węzeł zachodni',21.9799,53.1669,490),
('Baza transportowa',22.01931,53.14390,280),
('Wojska Polskiego 179, paliwa',22.0194,53.1721,240),
('Magazyn Mała Kraska',22.03093,53.15532,330),
('Poznańska 121, przetwórstwo',22.0364,53.1609,410),
('Piątnica, mleczarnia',22.0933,53.2001,390),
('Legionów 155A, stacja i plac',22.0526,53.1556,240),
('DW645, węzeł z S61',21.991,53.1965,580)]
for i,(title,x,y,w) in enumerate(pts[:int(sys.argv[1])],1):
 f=d/f'orto{i:02}.jpg'
 if f.exists():continue
 params=ort.wms_params(ort.shot_bbox_2180(x,y,w)[0],960)
 try:r=requests.get(ort.WMS,params=params,timeout=15)
 except requests.RequestException:continue
 print(i,r.status_code,len(r.content))
 im=Image.open(io.BytesIO(r.content)).convert('RGB')
 if im.convert('L').getextrema()[0]<245:im.save(f,quality=92)
out=Image.new('RGB',(960,480))
for i,f in enumerate(sorted(d.glob('orto*.jpg'))):
 out.paste(Image.open(f).resize((240,240)),(i%4*240,i//4*240))
out.save(a/'orto.jpg')
manifest=d/'attribution.csv'
existing=list(csv.reader(manifest.open(encoding='utf8'))) if manifest.exists() else []
with manifest.open('w',encoding='utf8',newline='') as stream:
 writer=csv.writer(stream)
 writer.writerow(['file','title','author','license','license_url','source_url','date_taken','changes','sha256'])
 for i,(title,x,y,w) in enumerate(pts,1):
  f=d/f'orto{i:02}.jpg'
  params=ort.wms_params(ort.shot_bbox_2180(x,y,w)[0],960)
  url=requests.Request('GET',ort.WMS,params=params).prepare().url
  writer.writerow([f.name,title,ort.ATTRIBUTION,ort.LICENSE,'https://www.geoportal.gov.pl/pl/dane/ortofotomapa-orto/',url,'UNVERIFIED','WMS crop, JPEG',hashlib.sha256(f.read_bytes()).hexdigest()])
 writer.writerows(r for r in existing[1:] if r[0].startswith("wm"))
