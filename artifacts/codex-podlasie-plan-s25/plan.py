from pathlib import Path
from collections import Counter,defaultdict
import numpy as np, shapely as s, pyogrio.raw as raw, csv,yaml,re
D=Path(__file__).parent
def table(name,rows):
    with (D/(name+'.csv')).open('w',newline='',encoding='utf-8-sig') as f:
        writer=csv.DictWriter(f,fieldnames=rows[0])
        writer.writeheader()
        writer.writerows(rows)
def admin(file):
    meta,_,geom,cols=raw.read(D/(file+'.xml'))
    assert meta['crs']=='EPSG:2180'
    fields=dict(zip(meta['fields'],cols))
    return {k:s.make_valid(s.from_wkb(g)) for k,g in zip(fields['JPT_KOD_JE'],geom) if k.startswith('20')}
W=admin('woj')['20']
P=admin('pow')
G=admin('gm')
assert (len(P),len(G))==(17,119)
X,Y,L=776971,595199,2048
def key(x,y): return int((x-X)//L),int((y-Y)//L)
def tile(i,j): return s.box(X+i*L,Y+j*L,X+i*L+L,Y+j*L+L)
old={}
for f in sorted(Path('Data/Regions').glob('*/region.yaml')):
    d=yaml.safe_load(f.read_text(encoding='utf-8-sig'))
    b=d['bbox']
    k=key(b['xmin'],b['ymin'])
    assert tile(*k).bounds==tuple(b[c] for c in ('xmin','ymin','xmax','ymax')) and k not in old
    old[k]=d['id']
a,b=key(*W.bounds[:2])
c,d=key(*W.bounds[2:])
keys=sorted(set(old)|{(i,j) for i in range(a,c+1) for j in range(b,d+1)})
def parts(polys,tiles):
    out=[{} for _ in tiles]
    i,j=s.STRtree(tiles).query(list(polys.values()),predicate='intersects')
    geoms=list(polys.values())
    areas=[s.clip_by_rect(geoms[x],*tiles[y].bounds).area for x,y in zip(i,j)]
    for x,y,z in zip(i,j,areas):
        if z>0: out[y][list(polys)[x]]=z
    return out
areas=parts({'20':W},[tile(*k) for k in keys])
area={k:r.get('20',0) for k,r in zip(keys,areas) if r or k in old}
keys=list(area)
tiles=np.array([tile(*k) for k in keys])
tree=s.STRtree(tiles)
powiat=parts(P,tiles)
gmina=parts(G,tiles)
osm=np.load(D/'osm.npz',allow_pickle=True)
lines=s.from_wkb(osm['lines'])
def refs(t):
    for ref in t.replace(' ','').split(';'):
        if re.fullmatch('S[0-9]+',ref): yield ref
        elif re.fullmatch('8|[0-9]{2}|6[0-9]{2}',ref): yield ('DK' if len(ref)<=2 else 'DW')+ref
tags=[list(refs(t)) for t in osm['tags'][:,0]]
km=np.zeros(len(keys))
routes=[Counter() for k in keys]
ways=defaultdict(list)
i,j=tree.query(lines,predicate='intersects')
length=s.length(s.intersection(lines[i],tiles[j]))
for x,y,z in zip(i,j,length):
    km[y]+=z/1000
    if z>0:
        for ref in tags[x]:
            routes[y][ref]+=z
            ways[y].append((z,ref,osm['tags'][x,2]))
def counts(xy):
    return Counter(map(tuple,np.floor((xy-[X,Y])/L).astype(int)))
bd=np.load(D/'bdot.npz')
bdcount=counts(np.concatenate(list(bd.values())))
ob=counts(osm['build'])
city={n:s.Point(float(x),float(y)) for n,x,y in osm['cities'] if n in 'Białystok|Łomża|Suwałki|Augustów|Bielsk Podlaski|Hajnówka|Zambrów|Grajewo|Sokółka|Siemiatycze|Kolno|Mońki|Wysokie Mazowieckie|Sejny'.split('|')}
assert len(city)==14
zones=s.from_wkb(osm['industry'])
industrial=defaultdict(set)
for n,p in city.items():
    for y in tree.query(zones[s.distance(zones,p)<6000],predicate='intersects')[1]: industrial[y].add(n)
rows={}
for y,k in enumerate(keys):
    i,j=k
    center=[n for n,p in city.items() if tiles[y].covers(p)]
    district=[n for n,p in city.items() if tiles[y].distance(p)<2000]
    use=bool(powiat[y]) and set(powiat[y])<=set(bd.files) and area[k]>L*L-1
    rows[k]=dict(id=old.get(k,f'podlaskie-{i+100:03}-{j+100:03}'),i=i,j=j,bbox=' '.join(str(int(v)) for v in tiles[y].bounds),prg_m2=round(area[k],3),powiat=' '.join(sorted(powiat[y],key=powiat[y].get,reverse=True)),gminy=' '.join(sorted(gmina[y])),centrum='|'.join(center),miasto='|'.join(district),przemysl='|'.join(sorted(industrial[y])),km=round(km[y],4),osie_m=' '.join(f'{r}={routes[y][r]:.1f}' for r in sorted(routes[y])),budynki=bdcount[k] if use else ob[k],zrodlo='BDOT10k' if use else 'OSM',way=' '.join(f'{r}/{w}' for z,r,w in sorted(ways[y],reverse=True)[:3]))
table('inwentarz',[rows[k] for k in old])
assert abs(sum(area.values())-W.area)<1
print(len(old),len(keys),W.area,sum(area[k] for k in old),sum(area[k]>0 for k in old),sorted(set(sum(tags,[]))))

table("pola",list(rows.values()))
