from archive import *
import numpy as np,pyogrio,shapely,rasterio,re
from PIL import Image,ImageDraw
from collections import Counter
def mask(m,low):
 im=Image.new('1',(8192,8192))
 draw=ImageDraw.Draw(im)
 for c in m['chunks']:
  with (dest/(c['low'] if low else c)['file']).open('rb') as f:
   f.seek(12);n=struct.unpack('<I',f.read(4))[0];f.read(4);g=json.loads(f.read(n));f.read(8);buf=f.read()
  def array(k):
   a=g['accessors'][k];v=g['bufferViews'][a['bufferView']]
   assert 'byteStride' not in v
   return np.frombuffer(buf,{5126:'<f4',5125:'<u4',5123:'<u2'}[a['componentType']],a['count']*(3 if a['type']=='VEC3' else 1),v.get('byteOffset',0)+a.get('byteOffset',0))
  for node in g['nodes']:
   if node.get('name')!=('buildings_lod1' if low else 'buildings'):continue
   for p in g['meshes'][node['mesh']]['primitives']:
    xy=(4096-4*array(p['attributes']['POSITION']).reshape(-1,3)[:,[0,2]]).astype(int)
    for tri in xy[array(p['indices'])].reshape(-1,6).tolist():draw.polygon(tri,fill=1)
 return im
dest=P('artifacts/read-podlasie')
out=proof
counties={r['id']:r['counties'].split() for r in csv.DictReader(open('Data/Plans/podlasie-s25/coverage.csv'))}
for i in ids:
 a=dest/'Data/Regions'/i
 m=read(a/'generated/world_manifest.json')
 h,l=mask(m,False),mask(m,True)
 with rasterio.open(dest/'Data/raw/derived'/i/'ortho_0p25m.tif') as src:
  gps=[next(P(f'Data/raw/gugik/bdot10k-{c}/gpkg').glob('*BUBD_A.gpkg'),out/(c+'.gpkg')) for c in counties[i]]
  independent=bool(gps) and all(g.exists() for g in gps)
  if independent:
   geo=shapely.from_wkb(np.concatenate([pyogrio.raw.read(gp,bbox=tuple(src.bounds))[2] for gp in gps]))
  else:
   geo=np.array([shapely.geometry.shape(f['geometry']) for f in read(a/'buildings.geojson')['features']],dtype=object)
  centers=shapely.point_on_surface(geo)
  inside=shapely.within(centers,shapely.box(*src.bounds))
  pix=[(~src.transform)*(p.x,p.y) for p in centers[inside]]
  rows=[(p.x,p.y,h.getpixel(xy),l.getpixel(xy)) for p,xy in zip(centers[inside],pix)]
  with (out/(i+'-bdot.csv')).open('w',newline='') as f:
   w=csv.writer(f);w.writerow(['E','N','High','Low']);w.writerows(rows)
  print(i,"BDOT" if independent else "GeoJSON",len(rows),sum(r[2] for r in rows),sum(r[3] for r in rows),len(read(a/'buildings.geojson')['features']),flush=True)
  full=Image.fromarray(src.read([1,2,3]).transpose(1,2,0))
  cell=Counter((int(x//1024),int(y//1024)) for x,y in pix)
  if not cell:cell[(4,4)]=1
  miss=Counter((int(x//1024),int(y//1024)) for x,y in pix if not h.getpixel((x,y)))
  sheet=Image.new('RGB',(960,640))
  for j,(u,v) in enumerate([cell.most_common()[0][0],(miss or cell).most_common()[-1 if not miss else 0][0]]):
   b=(1024*u,1024*v,1024*u+1024,1024*v+1024)
   crop=full.crop(b)
   overlay=crop.copy();draw=ImageDraw.Draw(overlay)
   for poly in shapely.get_parts(geo):
    if poly.geom_type!='Polygon':continue
    q=[tuple(z) for z in poly.exterior.coords]
    draw.line([(x-b[0],y-b[1]) for x,y in [(~src.transform)*z[:2] for z in q]],fill='yellow',width=4)
   for x,y in pix:
    if not h.getpixel((x,y)):draw.ellipse((x-b[0]-9,y-b[1]-9,x-b[0]+9,y-b[1]+9),fill='red')
   for k,img in enumerate([crop,overlay,Image.blend(crop,h.crop(b).convert('RGB'),.6)]):
    sheet.paste(img.resize((320,320)),(320*k,j*320))
   ImageDraw.Draw(sheet).text((4,j*320+4),f'{i} [{u},{v}]',stroke_width=2,stroke_fill='black')
  sheet.save(out/(i+'.jpg'),quality=92)



