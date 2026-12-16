from archive import *
from PIL import Image,ImageDraw
import numpy as np
from collections import defaultdict

modes=['High-clear','High-overcast','Low-clear','Low-overcast']
groups=defaultdict(list)
for s,m,c,d,t in list(csv.reader(open(proof/'stats.csv')))[1:]:
    groups[s,m].append((c,int(d),int(t)))
bdot={r[0]:r[2:] for r in (line.split() for line in (out/'audit2.txt').read_text().splitlines())}
summary=[]
for j,i in enumerate(ids):
    s=i[-7:]
    if j%5==0:
        sheet=Image.new('RGB',(960,5*135))
    counts=[]
    issues=[]
    for k,m in enumerate(modes):
        path=proof/s/m
        rows=groups[s,m]
        assert rows and len(rows)==len(list(path.glob('*.png'))),(s,m)
        assert (path/'materials-before.tsv').read_bytes()==(path/'materials-after.tsv').read_bytes(),(s,m)
        cams=[c for c,d,t in rows if c.startswith('route-')]
        if j<5:
            places=[c for c,d,t in rows if not c.startswith(('cab','truck','chase','plate','lamp','trailer','edge','route','roundabout'))]
            if places:cams=places
        cam=(cams or [rows[0][0]])[len(cams)//2]
        with Image.open(path/(cam+'.png')) as im:
            cell=im.resize((240,135))
            ImageDraw.Draw(cell).text((3,3),s+' '+m+' '+cam,stroke_width=1,stroke_fill='black')
            sheet.paste(cell,(240*k,135*(j%5)))
        counts.append(len(rows))
    if j%5==4:sheet.save(proof/f'kontrola{j//5}.png')
    metrics=[]
    for tier,dl,tl in [('High',2500,4000000),('Low',1600,1500000)]:
        data=[groups[s,m] for m in modes if m.startswith(tier)]
        d,t=np.ceil(np.max([np.percentile([r[1:] for r in rows],95,axis=0) for rows in data],axis=0)).astype(int)
        metrics.append(f'{d} / {t}')
        if d>dl or t>tl:issues.append('budżet '+tier)
    if s=='071-088':issues.append('połączyć w97644336 z 070-088')
    if s=='070-090':issues.append('połączyć w244948053 z 070-089')
    if s=='098-115':issues.append('uzgodnić SHA overrides.yaml')
    if s=='068-086':issues.append('s0023 i s0038 urwana jezdnia, sprawdzić trasę i krawędź')
    if s=='102-083':issues.append('s0044 zapora, s0074 kamera w obiekcie, poprawić pozycję i sprawdzić przejazd')
    if s=='069-089':issues.append('s0040 zapora i pojazd na trasie, sprawdzić przejazd z sąsiadem')
    summary.append([s,sum(counts),*bdot[i],*metrics,'DO POPRAWY' if issues else 'PASS',', '.join(issues) or '—'])
with open(out/'tabela.md','w',encoding='utf8') as f:
    print('| Kafel | PNG | BDOT | High | Low | GeoJSON | High p95 | Low p95 | Wynik | Korekta |',file=f)
    print('|'+'---|'*10,file=f)
    for row in summary:print('| '+' | '.join(map(str,row))+' |',file=f)
print(sum(r[1] for r in summary),sum(r[-2]=='PASS' for r in summary))

