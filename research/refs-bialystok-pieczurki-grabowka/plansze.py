from teren import *
from PIL import ImageOps
raw=Path('Data/raw/refs/refs-bialystok-pieczurki-grabowka')
def sheet(ims,name,w,h,k):
 out=Image.new('RGB',(w*k,h*((len(ims)+k-1)//k)))
 for i,im in enumerate(ims):
  out.paste(ImageOps.contain(im,(w,h)),(i%k*w,i//k*h))
 out.save(a/name)
photos=json.loads((a/'foto.json').read_bytes())
sheet([Image.open(raw/(str(v[0])+'.jpg')) for v in photos],'photo.jpg',300,190,4)
centers=[(89,574),(164,497),(350,370),(448,296),(552,265),(604,419),(610,466),(624,518),(624,639),(632,785),(216,158),(224,80),(232,25),(418,42),(418,78),(421,159),(540,250),(580,318),(385,786),(538,399)]
im=Image.open(a/'orto.jpg')
for j in range(0,len(centers),10):
 ims=[]
 for x,y in centers[j:j+10]:
  u,v=round(x*10.24),round(y*10.24)
  ims.append(im.crop((u-260,v-260,u+260,v+260)))
 sheet(ims,'o%d.jpg'%j,276,276,5)
