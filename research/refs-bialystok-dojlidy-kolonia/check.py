from photos import *
from PIL import ImageDraw
from shapely.ops import transform
um=[(f['properties']['nazwa1'],transform(T,g.shape(f['geometry']))) for f in json.loads((raw/'um.json').read_text())['features']]
for k,l in zip(names,lines):print(k,[tuple(map(round,l.interpolate(t,normalized=True).coords[0])) for t in [.1,.5,.9]],set(n for n,v in um if v.distance(l.interpolate(.5,normalized=True))<15))
for i,n,t,s in roads:
 if i in ['w318838827','w234838470','w884075752'] or ('gate' in t and loads(s).x<782000 and loads(s).y>590000) or 'hgv=no' in t and 'Suchowolca' in n or 'junction=' in t:
  print(i,tuple(map(round,loads(s).bounds)),t[:32])
r=list(csv.DictReader(open(d/'manifest.csv',encoding='utf8')))
assert len(set(x['plik'] for x in r))==len(r)>=30
for j in range(0,len(r),9):
 im=Image.new('RGB',(960,540))
 for h,x in enumerate(r[j:j+9]):
  f=raw/x['plik']
  assert m.hashlib.sha256(f.read_bytes()).hexdigest()==x['sha256']
  a=Image.open(f);a.thumbnail((320,180));im.paste(a,(320*(h%3),180*(h//3)))
 im.save(raw/f's{j}.jpg')
print('SHA256 OK',len(r))
from photos import *
im=Image.open(raw/'tile.jpg')
for j,(x,y) in enumerate([(781720,590890),(781434,590699),(781335,590283),(781677,590424),(782798,589305),(781854,589150),(782460,590300),(782140,590555),(781627,590663)]):
 u,v=(x-B[0])*4,(B[3]-y)*4
 im.crop((u-400,v-320,u+400,v+320)).resize((500,400)).save(raw/f'o{j}.jpg',quality=92)
for x,y in [(781446,590712),(781417,590685),(781339,590221),(781692,590330),(781672,590421),(781593,590659),(781351,590221),(781724,590334)]:
 print(x,y,sorted((round(l.distance(g.Point(x,y)),1),n) for n,l in um)[:2])
for i,n,t,s in roads:
 if i in ['w1363058823','w279864434','w279864412','w279864414','w279864420','w279864419'] or 'bus_stop' in t and 'Kuronia' in n: print(i,n,tuple(map(round,loads(s).bounds)))
import math
for i,n,t,s in roads:
 a=loads(s)
 if i in ['w482308218','w984030316','w1080552983']:
  pts=list(a.coords)
  for p,q,r in zip(pts,pts[1:],pts[2:]):
   A,B1,C=math.dist(p,q),math.dist(q,r),math.dist(p,r)
   if g.Polygon([p,q,r]).area:print(i,round(q[0]),round(q[1]),round(A*B1*C/4/g.Polygon([p,q,r]).area,1))
 if 'highway=' in t and i.startswith('w') and any(a.distance(g.Point(x,y))<2 for x,y in [(781351,590221),(781700,590331),(781593,590659),(781685,590422)]) or n in ['Stoczni Gdańskiej','Grabowa','Jacka Kuronia'] and ('oneway' in t or n=='Grabowa'):
  print(i,n,t[:50],tuple(map(round,a.coords[0])),tuple(map(round,a.coords[-1])))
for k,l in zip(names,lines):
 print(k,[(int(a.x),int(a.y)) for i,n,t,s in roads if 'highway=crossing' in t and (a:=loads(s)).distance(l)<2])
