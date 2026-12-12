from download import *
import shutil
items=[]
for f in Path('Data/raw/mapillary').glob('*/manifest.jsonl'):
 for line in f.read_text('utf8').splitlines():
  r=json.loads(line)
  path=f.parent/r['file']
  if not path.exists() or not r.get('author') or r.get('license')!='CC BY-SA 4.0':continue
  x,y=T.transform(r['lon'],r['lat'])
  items.append(['mp'+str(r['id']),round(x,1),round(y,1),r['page_url'],str(path),r['author'],r['license'],r['license_url'],r['captured_at']])
(D/'mapillary.archive').write_text(json.dumps(items))
P=pool()
chosen={k:select(k,P) for k in R}
for k,a in chosen.items():
 for r in a:
  if str(r[0]).startswith('mp'):shutil.copyfile(r[4],file(k,r))
print(Counter(sum(inside(k,r) for r in a) for k,a in chosen.items()))
print(Counter(str(r[0])[:2] if not str(r[0]).isdigit() else 'cm' for k,a in chosen.items() for r in a if not valid(file(k,r))))
