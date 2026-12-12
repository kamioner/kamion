from pano import *
import base64,subprocess
from collections import Counter
import csv
def urls(a):
 id,x,y,page,url,*_=a
 if str(id).startswith('mp'):return page,page
 if str(id).startswith('kv'):
  def cdn(s):return 'https://cdn.kartaview.org/pr:sharp/'+base64.urlsafe_b64encode(s.encode()).decode().rstrip('=')
  return cdn(url),cdn(url.replace('/proc/','/th/'))
 if str(id).startswith('px'):return url,a[9]
 url=url.split('?')[0]
 return url,url.replace('/commons/','/commons/thumb/')+'/250px-'+url.split('/')[-1]
def select(k,P):
 c=centers[k]
 def key(a):
  d=math.dist(c,a[1:3])
  return (not inside(k,a),d if not inside(k,a) else int(str(a[0]).isdigit())*2000+d)
 rows=sorted((a for a in P.values() if not str(a[0]).startswith('mp') or inside(k,a)),key=key)
 picked=[]
 for r in rows:
  if all(math.dist(a[1:3],r[1:3])>=25 for a in picked):picked.append(r)
  if len(picked)==15:break
 for r in rows:
  if r not in picked and inside(k,r) and not inside(k,picked[-1]):picked[-1]=r;picked.sort(key=key)
 return sorted(picked,key=key)
def file(k,r):return dest(k).parent/(str(r[0])+'.jpg')
def download(batch):
 cfg=''
 for f,r in batch:
  url=urls(r)[1]
  assert url.startswith('https://') and '"' not in url and '\n' not in url
  f.parent.mkdir(exist_ok=True)
  cfg+=f'url = "{url}"\noutput = "{f.as_posix()}"\n'
 if cfg:subprocess.run(['curl.exe','-g','--parallel','--parallel-max','5','--max-time','14','--fail','--silent','--remove-on-error','-A','PodlasieRefs/1.0 (local geography research)','-K','-'],input=cfg.encode())
def valid(f):
 try:
  with Image.open(f) as im:im.verify()
  return True
 except Exception:return False
if __name__=='__main__':
 P=pool()
 chosen={k:select(k,P) for k in R}
 todo={str(r[0]):(file(k,r),r) for k,a in chosen.items() for r in a}
 print(len(todo),Counter(str(i)[:2] if not i.isdigit() else 'cm' for i in todo))
 batch=[(f,r) for f,r in todo.values() if not valid(f) and not str(r[0]).isdigit()][:int(sys.argv[1])]
 download(batch)
 print(Counter((str(r[0])[:2] if not str(r[0]).isdigit() else 'cm',valid(f)) for f,r in batch))



