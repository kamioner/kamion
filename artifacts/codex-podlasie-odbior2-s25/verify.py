from archive import *
resume='--resume' in sys.argv and (proof/'sha.csv').exists()
done={row['tile'] for row in csv.DictReader((proof/'sha.csv').open())} if resume else set()
with (proof/'sha.csv').open('a' if resume else 'w',newline='') as f:
 w=csv.writer(f)
 if not resume:w.writerow(['tile','files','bytes','errors'])
 for i in ids:
  if i in done:continue
  dest=store/i
  m=read(dest/'manifest.json')
  errors=[]
  for key,(n,h,*_) in m['files'].items():
   path=dest/key
   if not path.exists() or path.stat().st_size!=n or hashlib.file_digest(path.open('rb'),'sha256').hexdigest()!=h:errors.append(key)
  r=P('Data/Regions')/i
  world=read(next(p/r/'generated/world_manifest.json' for p in (dest,dest/'stage') if (p/r/'generated/world_manifest.json').exists()))
  if (r/'overrides.yaml').exists() and hashlib.sha256((r/'overrides.yaml').read_bytes().replace(b'\r\n',b'\n')).hexdigest()!=world['sources_sha256'].get('overrides.yaml'):errors.append('overrides')
  w.writerow([i,len(m['files']),sum(v[0] for v in m['files'].values()),errors])
  f.flush()
  print(i,len(errors),errors[:1],flush=True)


