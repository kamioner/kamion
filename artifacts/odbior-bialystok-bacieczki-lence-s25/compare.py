from PIL import Image,ImageDraw
from pathlib import Path
import json,sys,math
a=Path(__file__).parent
r='bialystok-bacieczki-lence'
p=sys.argv[1]
sheet=Image.new('RGB',(960,540))
for i,(s,l) in enumerate(zip(['0090','0271','0452'],['L24','L25','L26'])):
 for j,f in enumerate([Path('Data/raw/refs/refs-'+r)/(l+'.png')]+[a/p/k/('route-s'+s+'.png') for k in ('clear','overcast')]):
  im=Image.open(f)
  im.thumbnail((320,180))
  sheet.paste(im,(320*j+(320-im.width)//2,i*180))
  ImageDraw.Draw(sheet).text((320*j+3,i*180+3),[l,s+' clear',s+' overcast'][j],stroke_width=1,stroke_fill='black')
sheet.save(a/(p+'.png'))
def nodes(tile):
 g=json.loads((Path('Data/Regions')/tile/'roads.graph.json').read_bytes())
 return [n for n in g['nodes'] if n['y']==599295 and n.get('boundary')]
for n in nodes(r):
 m=min(nodes('bialystok-bacieczki-polnoc'),key=lambda m:abs(n['x']-m['x']))
 print(n['id'],m['id'],n['x'],round(m['x']-n['x'],3),round(m['z_terrain']-n['z_terrain'],3))

