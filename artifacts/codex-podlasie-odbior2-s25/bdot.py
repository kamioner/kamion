from archive import *
import zipfile,urllib.request
for c in ['2001','2011','2003','2010','2006','2805']:
 dst=proof/(c+'.gpkg')
 if dst.exists():continue
 try:
  if c in ['2003','2010']:
   for m in store.glob('*/manifest.json'):
    hit=next((k for k in read(m)['files'] if k.endswith(c+'__OT_BUBD_A.gpkg')),None)
    if hit:
     src=m.parent/hit
     assert hashlib.file_digest(src.open('rb'),'sha256').hexdigest()==read(m)['files'][hit][1]
     shutil.copyfile(src,dst)
     print(c,src)
     break
   if dst.exists():continue
  z=P(f'Data/raw/gugik/bdot10k-{c}/{c}_GPKG.zip')
  if not z.exists():
   z=proof/z.name
   url=f'https://opendata.geoportal.gov.pl/bdot10k/schemat2021/GPKG/{c[:2]}/{z.name}'
   with urllib.request.urlopen(url,timeout=90) as r,z.open('wb') as f:shutil.copyfileobj(r,f)
  with zipfile.ZipFile(z) as f:
   name=next(k for k in f.namelist() if k.endswith('BUBD_A.gpkg'))
   with f.open(name) as r,dst.open('wb') as w:shutil.copyfileobj(r,w)
   print(c,z,name)
 except Exception as e:print(c,repr(e))
