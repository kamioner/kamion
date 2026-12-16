from archive import *
from PIL import Image,ImageDraw
for j,i in enumerate(ids):
    s=i[-7:]
    if j%10==0:sheet=Image.new("RGB",(1120,900))
    for k,p in enumerate(sorted((proof/s/'High-clear').glob('route-*.png'))):
        x,y=k*160,j%10*90
        with Image.open(p) as im:sheet.paste(im.resize((160,90)),(x,y))
        ImageDraw.Draw(sheet).text((x,y),s+' '+p.stem[6:],stroke_width=1,stroke_fill='black')
    if j%10==9:sheet.save(proof/f'trasy{j//10}.jpg',quality=90)
