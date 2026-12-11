from photos import *
from PIL import ImageDraw
from shapely.ops import transform
um=[(f['properties']['nazwa1'],transform(T,g.shape(f['geometry']))) for f in json.loads((raw/'um.json').read_text())['features']]
for k,l in zip(names,lines):print(k,[tuple(map(round,l.interpolate(t,normalized=True).coords[0])) for t in [.1,.5,.9]],set(n for n,v in um if v.distance(l.interpolate(.5,normalized=True))<15))
for i,n,t,s in roads:
 if i in ['w318838827','w234838470','w884075752'] or ('gate' in t and loads(s).x<782000 and loads(s).y>590000) or 'hgv=no' in t and 'Suchowolca' in n or 'junction=' in t:
  print(i,tuple(map(round,loads(s).bounds)),t[:32])
r=[json.loads(l) for l in open(raw/'list')]
print(len(r))
for j in range(0,len(r),9):
 im=Image.new('RGB',(960,540))
 for h,(k,e,n,x) in enumerate(r[j:j+9]):
  a=Image.open(raw/x['file']);a.thumbnail((320,180));im.paste(a,(320*(h%3),180*(h//3)))
 im.save(raw/f's{j}.jpg')
