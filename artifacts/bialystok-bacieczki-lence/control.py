import json, pathlib, rasterio, numpy as np
from PIL import Image,ImageDraw
a=pathlib.Path(__file__).parent
r=a.name
p=a/'offline/Data/Regions'/r
g=json.loads((p/'roads.graph.json').read_text())
es=[e for e in g['edges'] if e['osm_way']==208195563][::-1]
pts=[x for e in es for x in e['geometry'][:-1]]+[es[-1]['geometry'][-1]]
print(pts)
print(es[0]['attrs'])
(p/'route_endpoints.json').write_text(json.dumps(dict(start_epsg2180=pts[0],end_epsg2180=pts[-1],description="QA S -> Leńce, OSM 208195563. HGV UNVERIFIED. Bez zlecenia."),ensure_ascii=False,indent=2)+'\n',encoding='utf8')
(a/'seam.json').write_text(json.dumps([n for n in g['nodes'] if n.get('boundary')],indent=2))
with rasterio.open(a/'offline/Data/raw/derived'/r/'ortho_0p25m.tif') as ds:
 x,y=np.min(pts,axis=0); X,Y=np.max(pts,axis=0)
 w=rasterio.windows.from_bounds(x-40,y,X+40,Y+40,ds.transform)
 im=Image.fromarray(ds.read([1,2,3],window=w).transpose(1,2,0))
 out=Image.new('RGB',(im.width*2,im.height));out.paste(im)
 d=ImageDraw.Draw(im)
 d.line([((u-x+40)*4,(Y+40-v)*4) for u,v in pts],'yellow',5)
 out.paste(im,(im.width,0));out.thumbnail((950,950));out.save(a/'axis.png')

