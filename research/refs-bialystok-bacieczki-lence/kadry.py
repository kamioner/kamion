from pathlib import Path
from PIL import Image
import csv
p=Path(__file__).parent
d=Path('Data/raw/refs/refs-bialystok-bacieczki-lence')
im=Image.open(d/'ortho')
xy=[(230,61),(340,105),(512,81),(672,91),(839,84),(967,91),(214,148),(288,202),(329,259),(387,191),(452,190),(486,251),(96,485),(74,612),(78,778),(137,766),(148,898),(142,966),(285,943),(371,894),(426,789),(470,901),(554,873),(395,975),(516,968),(614,933),(729,964),(778,838),(881,698),(967,638),(307,548),(260,684),(184,833),(376,791),(665,434)]
sheet=Image.new('RGB',(960,1344))
for i,(x,y) in enumerate(xy):
 a=im.crop((4*x-192,4*y-192,4*x+192,4*y+192))
 a.save(d/f'L{i+1:02}.png')
 sheet.paste(a.resize((192,192)),(i%5*192,i//5*192))
sheet.crop((0,1152,960,1344)).save('artifacts/research-bialystok-bacieczki-lence-s25/extra.png')
sheet.save('artifacts/research-bialystok-bacieczki-lence-s25/kadry.png')

