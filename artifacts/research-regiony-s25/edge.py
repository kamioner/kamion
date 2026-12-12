from audit import *
sheet=Image.new('RGB',(640,160))
for j,k in enumerate(k for k in R if k not in json.loads((D/'audit.json').read_text())):
 _,x,y,u,v=R[k]
 i,t,l=max((r for r in lines(k) if r[1]['highway'] in classes[:5]),key=lambda r:r[2].length)
 p=l.interpolate(.5,normalized=True)
 im=Image.open(dest(k))
 sx=im.width/(u-x)
 crop=im.crop(tuple(round(b*sx) for b in (p.x-x-80,v-p.y-80,p.x-x+80,v-p.y+80))).resize((160,160))
 draw=ImageDraw.Draw(crop)
 for d in np.arange(0,l.length,6):
  pt=l.interpolate(d)
  draw.ellipse((pt.x-p.x+79,p.y-pt.y+79,pt.x-p.x+81,p.y-pt.y+81),fill='magenta')
 sheet.paste(crop,(j*160,0))
 print(k,i,round(p.x),round(p.y))
sheet.save(D/'edge.jpg')
