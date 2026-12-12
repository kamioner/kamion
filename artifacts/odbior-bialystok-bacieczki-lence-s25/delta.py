from PIL import Image
from pathlib import Path
import numpy as np
a=Path(__file__).parent
for f in sorted((a/'przed').glob('*/*.png')):
 p=f.relative_to(a/'przed')
 d=np.abs(np.array(Image.open(f).convert('RGB'),dtype=np.int16)-np.array(Image.open(a/'po'/p).convert('RGB')))
 print(p,d.mean(),d.max())
