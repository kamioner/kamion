from download import *
import shutil,hashlib
from shapely.geometry import Point
from collections import defaultdict
A=json.loads((D/'audit.json').read_text())
obs=(D/'obserwacje.txt').read_text('utf8').strip().replace('\n','|').split('|')
E={'dk65-grajewo-13':('w23356619',736016,634124),'dk65-grajewo-22':('w1162758523',729888,646425),'dw676-suprasl-06':('w642937709',787217,601331),'s8-zambrow-17':('w372723840',725744,580886)}
def link(i):return f"[{i}](https://www.openstreetmap.org/{'node' if i[0]=='n' else 'way'}/{i[1:]})"
def pt(p):return f'{p.x:.0f}, {p.y:.0f}'
def midpoint(g):return g.interpolate(.5,normalized=True) if 'Line' in g.geom_type else g.representative_point()
def label(t):return t.get('ref') or t.get('name') or t.get('highway','?')
def attrs(t,fields):return ', '.join(f'{key}={t[key]}' for key in fields.split() if key in t) or '—'
F={k:[(i,t,wkt.loads(w)) for i,t,w in rows] for k,rows in roads.items()}
gates=[(i,t,g,k) for k,rows in F.items() for i,t,g in rows if t.get('barrier') and i.startswith('n')]
jobs={'industrial':'przemysł • palety','warehouse':'magazyn • drobnica','quarry':'wyrobisko • kruszywo','farmyard':'gospodarstwo • pasza','commercial':'usługi • wyposażenie','retail':'handel • zaopatrzenie'}
sites=[(i,t,g,k) for k,rows in F.items() for i,t,g in rows if (t.get('landuse') or t.get('building')) in jobs]
from shapely.strtree import STRtree
tree=STRtree([g for _,_,g,k in gates])
pairs=[]
for i,t,g,k in sites:
 j=tree.nearest(g)
 z,b,p,h=gates[j]
 if g.distance(p)<=40 and k==h:pairs.append((k,i,t,g,z,b,p))
def job(k):
 c=Point(*centers[k])
 rows=sorted(pairs,key=lambda a:(a[0]!=k,c.distance(a[-1])))
 selected=[a for a in rows if a[0]==k][:3] or rows[:1]
 s=[]
 local=[r for r in sites if r[-1]==k]
 if selected[0][0]!=k:
  s.append('Brak lokalnej pary obiekt–brama w przyjętym promieniu.')
  if local:
   i,t,g,_=min(local,key=lambda a:c.distance(a[2]))
   s.append(f"Lokalny cel do wizji terenowej — {jobs[t.get('landuse') or t.get('building')]} {link(i)} ({pt(midpoint(g))}). Wjazd UNVERIFIED.")
  s.append('Najbliższa para z badanej sieci leży poza kaflem.')
 for h,i,t,g,z,b,p in selected:
  s.append(f"- **{jobs[t.get('landuse') or t.get('building')]}** w {h}, {link(i)}. Brama {link(z)} ({pt(p)}), {attrs(b,'barrier access hgv maxwidth maxheight')}. Odległość do obrysu {p.distance(g):.1f} m, od środka badanego kafla {p.distance(c):.0f} m.")
 return '\n'.join(s),int(selected[0][0]==k),len(local)
def roads_text(k):
 rows=F[k]
 a=lines(k)
 grouped=defaultdict(list)
 arms=defaultdict(list)
 for i,t,l in a:
  for j,xy in enumerate(l.coords):arms[xy].extend([(i,t)]*(1 if j in [0,len(l.coords)-1] else 2))
  if t['highway'] in classes[:10]+['construction'] or t.get('ref') or t.get('maxweight') or t.get('maxheight') or t.get('hgv') or t.get('maxlength'):
   key=(t.get('ref','—'),t.get('name','—'),t['highway'],t.get('lanes','—'),t.get('maxspeed','—'),attrs(t,'oneway maxweight maxheight maxwidth maxlength hgv access construction'))
   grouped[key].append((i,l.length))
 if not grouped:
  for i,t,l in sorted(a,key=lambda r:-r[2].length)[:5]:
   grouped[(t.get('ref','—'),t.get('name','—'),t['highway'],t.get('lanes','—'),t.get('maxspeed','—'),attrs(t,'oneway access'))].append((i,l.length))
 s=['|ref|Ulica|Klasa|Pasy|maxspeed|Pozostałe tagi|m osi|Przykład OSM|','|---|---|---|---|---|---|---:|---|']
 for key,vals in sorted(grouped.items(),key=lambda item:-sum(x[1] for x in item[1])):
  s.append('|'+ '|'.join(x.replace('|','/').replace('\n',' ') for x in key)+f'|{sum(x[1] for x in vals):.0f}|{link(vals[0][0])}|')
 junctions=[(p,v) for p,v in arms.items() if len(v)>=3 and len(set(i for i,t in v))>=2 and any(t.get('highway') in classes[:10] for i,t in v)]
 junctions.sort(key=lambda r:(-len(r[1]),math.dist(r[0],centers[k])))
 s+=['',f'Wspólne wierzchołki z co najmniej trzema ramionami przy drogach od tertiary wzwyż (w tym łącznice i zjazdy) — **{len(junctions)}**. Przykłady według liczby ramion.']
 for xy,arms in junctions[:6]:
  s.append(f"- {pt(Point(xy))} · {len(arms)} ramion · "+' / '.join(dict.fromkeys(label(t)+' '+link(i) for i,t in arms)))
 for title,fn in [('Ronda i minironda',lambda t:t.get('junction')=='roundabout' or t.get('highway')=='mini_roundabout'),('Mosty i wiadukty',lambda t:t.get('bridge','no')!='no'),('Przejazdy kolejowe',lambda t:t.get('railway')=='level_crossing'),('Sygnalizacja',lambda t:t.get('highway')=='traffic_signals'),('Ograniczenia punktowe',lambda t:any(v in t for v in ['maxheight','maxweight','maxlength','maxwidth'])),('Punkty orientacyjne',lambda t:t.get('building') in ['church','school','hospital','train_station','fire_station','water_tower'])]:
  items=[(i,t,g) for i,t,g in rows if fn(t)]
  s+=['',f'**{title}** · liczba rekordów OSM — {len(items)}.']
  for i,t,g in items[:10]:
   s.append(f"- {link(i)} ({pt(midpoint(g))}) · "+attrs(t,'ref highway building railway junction bridge maxweight maxheight maxlength maxwidth'))
 return '\n'.join(s)
def audit_text(ix,k):
 if k in A:
  n,m,b,x,y,i,d,score=A[k]
  caption=f'Arkusz [nr {ix//36}](../../artifacts/research-regiony-s25/sheet{ix//36}.jpg), pole {ix}'
  data=f'Przekrojów {n}, z obustronnym kontrastem {m}, asymetrycznych {b}. Wskazany przekrój ma różnicę odległości do maksimów kontrastu {abs(2*d):.0f} m.'
 else:
  i,x,y=E[k]
  caption=f'Arkusz [narożników](../../artifacts/research-regiony-s25/edge.jpg), pole {list(E).index(k)+1} od lewej'
  data='Droga przy granicy, brak pełnego przekroju. Oceniono widoczny fragment.'
 issue='W widocznym fragmencie nie stwierdzono jednoznacznego odejścia osi od nawierzchni.'
 if ix in [6,7,9,38,44,47,48,49,51,63,64,66,67,124,128,130]:issue='Cień lub korony drzew utrudniają weryfikację przebiegu. Oś UNVERIFIED.'
 if ix in [145,146]:issue='Ortofoto przedstawia prace drogowe. Z kształtu robót nie można potwierdzić docelowego układu ani przejezdności.'
 if not any(t.get('ref') for i2,t,l in lines(k)):issue+=' Brak ref na analizowanych drogach mimo numeru w nazwie regionu.'
 src=f'[WMS GUGiK]({url(k)})' if dest(k).exists() else f'GUGiK, `Data/raw/derived/{k}/ortho_0p25m.tif`'
 return f'{caption}. {src}. Punkt {x}, {y} na {link(i)}.\n\n**Obiekt i otoczenie** — {obs[ix]}.\n\n**Rozbieżności i niepewność** — {issue} {data} Asymetria może wynikać ze zjazdu, cienia lub drugiej jezdni. Nie przesuwać osi bez potwierdzenia.'
def render():
 P=pool()
 chosen={k:select(k,P) for k in R}
 originals={str(r[0]):file(k,r) for k,a in chosen.items() for r in a}
 assert all(valid(f) for f in originals.values())
 results=[]
 for ix,(k,a) in enumerate(chosen.items()):
  directory=Path('research/refs-'+k)
  directory.mkdir(exist_ok=True)
  n=sum(inside(k,r) for r in a)
  with (directory/'manifest.csv').open('w',encoding='utf8',newline='') as f:
   writer=csv.writer(f,lineterminator='\n')
   writer.writerow('id plik źródło strona zdjęcie autor licencja warunki data E2180 N2180 od_środka_m zakres sha256_miniatury'.split())
   for r in a:
    id,x,y,page,_,author,lic,terms,date=r[:9]
    target=file(k,r)
    target.parent.mkdir(exist_ok=True)
    if not target.exists():shutil.copyfile(originals[str(id)],target)
    source='Mapillary' if str(id).startswith('mp') else 'KartaView' if str(id).startswith('kv') else 'Panoramax' if str(id).startswith('px') else 'Wikimedia Commons'
    writer.writerow([id,target.name,source,page,urls(r)[0],author,lic,terms,date or 'UNVERIFIED',x,y,round(math.dist((x,y),centers[k])), 'lokalne' if inside(k,r) else 'okolica',hashlib.sha256(target.read_bytes()).hexdigest()])
  title,x,y,u,v=R[k]
  jobs_text,gate,count=job(k)
  results.append((k,n,gate,count))
  text=f"""# {title}

`{k}` · EPSG:2180, E/N w metrach · ({x}, {y}) – ({u}, {v})

## OSM i ortofoto

{audit_text(ix,k)}

## Sieć drogowa

{roads_text(k)}

## Zlecenia przewozowe

{jobs_text}

Powiązanie bramy z obiektem na podstawie odległości do 40 m (WORKING_VALUE). Przeznaczenie bramy, zgoda na wjazd, szerokość i możliwość zawrócenia zestawu są UNVERIFIED.

## Zdjęcia

[Manifest](manifest.csv) obejmuje **{n} lokalnych i {15-n} z okolicy**. Miniatury w `Data/raw/refs/refs-{k}/`. Lokalność wynika z pozycji aparatu. Ujęcia z okolicy służą wyłącznie jako kontekst. Autorzy, licencje, adresy i sumy kontrolne w CSV.

© OpenStreetMap contributors, [ODbL 1.0](https://www.openstreetmap.org/copyright), wyciąg podlaskie-261108. Źródło ortofotomapy — Główny Urząd Geodezji i Kartografii. [Metoda i ograniczenia](../../artifacts/research-regiony-s25/WYNIKI.md).
"""
  (directory/'README.md').write_text(text,'utf8')
 (D/'summary.json').write_text(json.dumps(results))
 print(len(results),sum(n for _,n,g,c in results),sum(g for _,n,g,c in results),len(originals))
if __name__=='__main__':render()


