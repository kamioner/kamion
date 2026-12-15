from archive import *
with (proof/'sha.csv').open('w',newline='') as f:
 w=csv.writer(f)
 w.writerow(['tile','files','bytes','errors'])
 for i in ids:
  dest=store/i
  m=read(dest/'manifest.json')
  errors=[]
  for key,(n,h,*_) in m['files'].items():
   path=dest/key
   if not path.exists() or path.stat().st_size!=n or hashlib.file_digest(path.open('rb'),'sha256').hexdigest()!=h:errors.append(key)
  r=P('Data/Regions')/i
  world=read(dest/r/'generated/world_manifest.json')
  if hashlib.sha256((r/'overrides.yaml').read_bytes().replace(b'\r\n',b'\n')).hexdigest()!=world['sources_sha256']['overrides.yaml']:errors.append('overrides')
  w.writerow([i,len(m['files']),sum(v[0] for v in m['files'].values()),errors])
  f.flush()
  print(i,len(errors),errors[:1],flush=True)
