import json,csv
from pathlib import Path
p=Path(__file__).parent
tile='bialystok-pieczurki'
def nodes(t):
    g=json.loads(Path('Data/Regions',t,'roads.graph.json').read_bytes())
    return {(n['x'],n['y']): n['z_terrain'] for n in g['nodes'] if n.get('boundary')}
base=nodes(tile)
rows=[]
for r in csv.reader(Path('Data/Streaming/route_links.bialystok-candidates.csv').read_text().splitlines()):
    if tile not in r: continue
    a,d,b,status,*extra=r
    t=b if a==tile else a
    i=int(d in 'NS')
    border=(781067 if a!=tile else 783115) if i==0 else (595199 if a!=tile else 593151)
    A={k:v for k,v in base.items() if k[i]==border}
    B={k:v for k,v in nodes(t).items() if k[i]==border}
    common=A.keys()&B.keys()
    print(t,len(A),len(B),len(common),max((abs(A[k]-B[k]) for k in common if None not in (A[k],B[k])),default=None))
    for k in sorted(A.keys()|B.keys()):rows.append([t,*k,A.get(k),B.get(k)])
with (p/'seams.csv').open('w',newline='') as f:
    w=csv.writer(f)
    w.writerow(['neighbor','E','N','terrain_tile','terrain_neighbor'])
    w.writerows(rows)

