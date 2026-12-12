from download import *
import hashlib
def verify():
 summary=json.loads((D/'summary.json').read_text())
 assert len(summary)==183
 hashes=set()
 counts=Counter()
 bad=[]
 for k,n,g,c in summary:
  directory=Path('research/refs-'+k)
  rows=list(csv.DictReader((directory/'manifest.csv').open(encoding='utf8')))
  assert len(rows)==len(set(r['id'] for r in rows))==15
  if len(set(r['sha256_miniatury'] for r in rows))!=15:bad.append(k)
  assert sum(r['zakres']=='lokalne' for r in rows)==n
  for r in rows:
   f=dest(k).parent/r['plik']
   with Image.open(f) as im:im.load()
   assert hashlib.sha256(f.read_bytes()).hexdigest()==r['sha256_miniatury']
   hashes.add(r['sha256_miniatury'])
   counts[r['źródło']]+=1
   if not r['warunki'] or not r['autor']: print('metadata',k,r['id'])
 print('SHA',len(hashes),'sources',counts,'duplicates',bad)
 print('local',Counter(a[1] for a in summary))
 print('sites',sum(c>0 for k,n,g,c in summary))
if __name__=='__main__':verify()
