from pathlib import Path
import csv,re,collections
D=Path(__file__).parent
def read(n):
    with (D/(n+'.csv')).open(encoding='utf-8-sig') as f:
        return {(int(r['i']),int(r['j'])):r for r in csv.DictReader(f)}
def save(n,rows):
    with (D/(n+'.csv')).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=rows[0])
        w.writeheader()
        w.writerows(rows)
R=read('pola')
old=read('inwentarz')
def near(k):
    x,y=k
    return [p for p in [(x-1,y),(x+1,y),(x,y-1),(x,y+1)] if p in R]
def stage(k):
    r=R[k]
    if k in old: return 0
    if re.search('DK|S[0-9]',r['osie_m']): return 1
    if r['miasto'] or r['przemysl']: return 2
    if r['osie_m']: return 3
    return 4
seen=set(old)
order=list(old)
last=(3,-4)
for _ in range(20):
    k=max((k for k in near(last) if k not in seen and re.search('DK19=|S19=',R[k]['osie_m'])),key=lambda k:-k[1])
    order.append(k)
    seen.add(k)
    last=k
print(order[-20:])
for phase in range(1,5):
    pending={k for k in R if stage(k)==phase and k not in seen}
    edge={k for k in pending if seen.intersection(near(k))}
    while pending:
        k=min(edge or pending,key=lambda p:(p[0]**2+p[1]**2,p))
        order.append(k)
        seen.add(k)
        pending.remove(k)
        edge.discard(k)
        edge.update(pending.intersection(near(k)))
rank={k:n for n,k in enumerate(order,1-len(old))}
assert len(rank)==len(order)==len(R)==len(set(r['id'] for r in R.values()))
for k in order:
    R[k].update(etap=stage(k),priorytet=max(0,rank[k]),szwy=' '.join(R[p]['id'] for p in near(k)),wczesniej=' '.join(R[p]['id'] for p in near(k) if rank[p]<rank[k] or p in old),High_VRAM_GB=5,Low_VRAM_GB=1.8,High_tekstury_MB=256,tekstury_pola_MB_WORKING_VALUE=round((256-64)/9,2))
save('plan',[R[k] for k in order])
for n in range(5):
    group=[R[k] for k in order if stage(k)==n]
    print(n,len(group),round(sum(float(r['km']) for r in group),1),sum(int(r['budynki']) for r in group),sum(not r['wczesniej'] for r in group))
def summary(name,keys):
    return dict(nazwa=name,istnieje=len(set(keys)&old.keys()),nowe=len(set(keys)-old.keys()),stan=' '.join(R[k]['id'] for k in keys if k in old),plan=' '.join(R[k]['id'] for k in keys if k not in old))
save('miasta',[dict(summary(n,[k for k in order if n in R[k]['miasto'] or n in R[k]['przemysl']]),centrum=r['id'],etap=r['etap'],strefy=' '.join(R[k]['id'] for k in order if n in R[k]['przemysl'])) for r in R.values() if (n:=r['centrum'])])
save('drogi',[summary(n,[k for k in order if n+'=' in R[k]['osie_m']]) for n in sorted({'DK61'}|{x.split('=')[0] for r in R.values() for x in r['osie_m'].split()})])


