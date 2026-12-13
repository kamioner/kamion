import rasterio,json,csv
from rasterio.merge import merge
from PIL import Image,ImageDraw
from pathlib import Path
p=Path(__file__).parent
files=json.loads(Path('Data/SourceManifests/wave-offline-orto-bialystok-dojlidy-solniczki.json').read_bytes())['files']
points=[(711,1940),(752,1790),(785,1662),(820,1520),(850,1380),(904,1140),(927,1052),(947,947),(981,795),(1012,655),(1026,534),(1046,430),(1062,313),(1060,192),(1067,32),(813,680),(820,785),(654,750),(458,699),(220,690),(140,778),(232,1110),(258,1300),(500,1150),(711,1100),(865,271),(640,90),(455,50),(1250,420),(1520,400),(1840,172),(2010,110)]
ds=[rasterio.open(f['local_path']) for f in files]
out=csv.writer((p/'centers.csv').open('w',newline=''))
for j,(x,y) in enumerate(points):
 if j%16==0:sheet=Image.new('RGB',(960,960))
 x+=781000;y+=585000
 bounds=x-72,y-72,x+72,y+72
 a,_=merge(ds,bounds=bounds,res=.25,indexes=[1,2,3])
 im=Image.fromarray(a.transpose(1,2,0))
 key=f'O{j+1:02}'
 im.save(p/(key+'.jpg'),quality=92)
 out.writerow([key,x,y,' '.join(f['godlo'] for d,f in zip(ds,files) if not rasterio.coords.disjoint_bounds(bounds,d.bounds))])
 im=im.resize((240,240));ImageDraw.Draw(im).text((4,4),key,fill='white',stroke_width=2,stroke_fill='black')
 sheet.paste(im,(240*(j%4),240*((j//4)%4)))
 if j%16==15:sheet.save(p/f'sheet{j}.jpg',quality=92)

