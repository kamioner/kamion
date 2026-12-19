import subprocess as s, pathlib,json,shutil,csv,re,os
P=pathlib.Path
d=P(__file__).parent
a=P(r'C:\Users\matma\Documents\Claude\kamion\artifacts')
out=a/d.name
F=P('F:/kamion-archiwum/produkty-podlasie')
def git(*args):return s.check_output(['git',*args],text=True).strip()
def space():return [shutil.disk_usage(x+':/').free for x in 'CDE']
def scan():
 rows=[]
 prev=(a/'codex-podlasie-produkty16-s25'/'list.csv').read_text()
 for w,h,b,k in re.findall(r'worktree (.+)\nHEAD (\w+)\nbranch refs/heads/(tile-(podlaskie-\d{3}-\d{3})-s25)\n',git('worktree','list','--porcelain')+'\n'):
  status=(a/b/'cli.status')
  state=status.read_text().split()[0] if status.exists() else 'missing'
  if state=='exit=0':
   if s.call(['git','merge-base','--is-ancestor',b,'main']):state='unmerged'
   elif k in prev:state='r16'
   elif (F/k).exists() or os.path.lexists(a/'produkty-podlasie'/k):state='exists'
   else:state='ready'
  rows.append([w,k,h,state])
 return sorted(rows)
if __name__=='__main__':
 import collections
 rows=scan()
 print(space(),len(rows),collections.Counter((w[0],x) for w,k,h,x in rows))
 print([k for w,k,h,x in rows if x=='exists'])
 with open(d/'scan.csv','w',newline='') as f:csv.writer(f).writerows(rows)
