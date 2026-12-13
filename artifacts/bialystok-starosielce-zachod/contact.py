from PIL import Image,ImageOps
from pathlib import Path
base=Path(__file__).parent
for name,w,h in [('junctions',480,210),('map',350,300)]:
 files=sorted((base/name).glob('*.*g'))
 sheet=Image.new("RGB",(2*w,((len(files)+1)//2)*h))
 for i,f in enumerate(files):
    im=Image.open(f)
    sheet.paste(ImageOps.contain(im,(w,h)),(i%2*w,i//2*h))
 sheet.save(base/(name+'.jpg'),quality=90)
