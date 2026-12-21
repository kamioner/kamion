from pathlib import Path
import numpy as np
from PIL import Image
d=Path(__file__).parent
assert (d/'pre/cameras.txt').read_bytes()==(d/'photos/cameras.txt').read_bytes()
for key,sign in [('detail-1',1),('090-108-close',-1)]:
 for sky in ('clear','overcast'):
    name=f'{key}-High-{sky}.png'
    a,b=[np.array(Image.open(d/f/name),float)[:,:,:3] for f in ('pre','photos')]
    y=np.arange(360,680)
    guess=640+sign*(y-360)
    w=guess[:,None]+np.arange(-65,66)
    z=a[y[:,None],w]
    score=np.abs(z[:,6:]-z[:,:-6]).mean(2)
    x=guess+score.argmax(1)-62
    print(name,'median RGB jump, peak local contrast')
    for img in a,b:
        def band(u,v):
            return img[y[:,None],x[:,None]+np.arange(u,v)]
        left,right=band(-44,-24).mean(1),band(24,44).mean(1)
        jump=np.abs(left-right).mean(1)
        edge=band(-22,23).mean(2)
        print(round(np.median(jump),2),round(np.median(np.ptp(edge,axis=1)),2))
