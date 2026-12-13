from pathlib import Path
import json, hashlib, rasterio, osmium, pyproj
from rasterio.merge import merge
from PIL import Image, ImageDraw
from shapely.geometry import LineString, box
root=Path(__file__).parent
bounds=(776971,587007,779019,589055)
for kind in ['nmt','orto']:
    files=json.loads(Path(f'Data/SourceManifests/wave-offline-{kind}-{root.name}.json').read_text(encoding='utf8'))['files']
    paths=[Path(f['local_path']) for f in files]
    for p,f in zip(paths,files):
        sha=hashlib.sha256(p.read_bytes()).hexdigest()
        print(p,sha)
        assert sha==f['sha256']
    b=bounds if kind=='orto' else (776970.5,587006.5,779019.5,589055.5)
    if kind=='orto':
        from rasterio.vrt import WarpedVRT
        assert all(f['uklad_xy']=='PL-1992' for f in files)
        paths=[WarpedVRT(rasterio.open(p),src_crs='EPSG:2180',crs='EPSG:2180') for p in paths]
        arr,tr=merge(paths,bounds=b,res=.25,masked=False)
    else:
        arr,tr=merge(paths,bounds=b,masked=True)
    print(kind,arr.shape,arr.mask.sum() if kind=='nmt' else (arr==0).all(axis=0).sum(),arr.min(),arr.max(),arr[:,arr.shape[1]//2,arr.shape[2]//2],tr)
    if kind=='orto':
        im=Image.fromarray(arr[:3].transpose(1,2,0)).resize((1024,1024))
draw=ImageDraw.Draw(im)
project=pyproj.Transformer.from_crs(4326,2180,always_xy=True).transform
area=box(*bounds)
import networkx as nx
g=nx.DiGraph()
class Roads(osmium.SimpleHandler):
    def way(self,w):
        if not w.tags.get('highway') or len(w.nodes)<2:return
        n=w.nodes[0]
        if not (22.9<n.lon<23.4 and 52.9<n.lat<53.3):return
        line=LineString([project(n.lon,n.lat) for n in w.nodes])
        if not area.intersects(line):return
        main=w.id in [425374106,1390698138,210218198,538821236,538821232] or w.tags.get('name') in ['Wiosenna','Olmonty','Ordynacka','Nadrzeczna']
        if w.tags['highway']=='tertiary':
            points=[pt for pt in line.coords if area.covers(__import__('shapely').Point(pt))]
            for u,v in zip(points,points[1:]):
                if w.tags.get('oneway')!='-1':g.add_edge(u,v,way=w.id)
                if w.tags.get('oneway')!='yes' and w.tags.get('junction')!='roundabout':g.add_edge(v,u,way=w.id)
        if main:print(w.id,dict(w.tags),line.intersection(area.boundary))
        draw.line([((x-bounds[0])/2,(bounds[3]-y)/2) for x,y in line.coords],fill='yellow' if main else 'cyan',width=2 if main else 1)
pbf=next(Path('Data/raw/osm').rglob('podlaskie-261108.osm.pbf'))
print(pbf,hashlib.sha256(pbf.read_bytes()).hexdigest())
Roads().apply_file(str(pbf),locations=True)
im.save(root/'ortho-osm.png')


import math
s,t=[min(g,key=lambda p:math.dist(p,q)) for q in [(777935.36,589055),(779019,587946.30)]]
path=nx.shortest_path(g,s,t)
print(s,t,list(dict.fromkeys(g[u][v]['way'] for u,v in zip(path,path[1:]))),LineString(path).length)
