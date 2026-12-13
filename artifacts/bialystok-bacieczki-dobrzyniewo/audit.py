"""Read-only preflight. Run from worktree via wgpy.cmd -B."""
import json, hashlib, time
from pathlib import Path
import osmium, pyproj, networkx as nx, rasterio, numpy as np
from rasterio.merge import merge
from shapely.geometry import LineString, box
from PIL import Image, ImageDraw

t = time.monotonic()
out = Path(__file__).resolve().parent
rid = out.name
bounds = (770827,597247,772875,599295)
tile = box(*bounds)
project = pyproj.Transformer.from_crs(4326,2180,always_xy=True).transform
graph = nx.DiGraph()
lines = []
seams = []
def digest(path):
    with open(path,'rb') as f:
        sha = hashlib.file_digest(f,'sha256').hexdigest()
    print(path,Path(path).stat().st_size,sha)
    return sha

class Roads(osmium.SimpleHandler):
    def way(self,w):
        kind = w.tags.get('highway')
        if not kind and w.id != 207645613: return
        coords = [(n.lon,n.lat) for n in w.nodes]
        if len(coords)<2: return
        x,y = project(*zip(*coords))
        line = LineString(zip(x,y))
        if not line.intersects(tile): return
        tags = dict(w.tags)
        if w.id == 207645613:
            print(w.id, line.bounds, sorted(tags))
        for seg in getattr(line.intersection(tile),'geoms',[line.intersection(tile)]):
            if seg.geom_type!='LineString': continue
            lines.append((seg,w.id))
            for p in (seg.coords[0],seg.coords[-1]):
                for side,v,b in zip('WSEN',p+p,bounds):
                    if v==b:
                        seams.append([side,w.id,kind,*p])
            if kind not in 'primary secondary tertiary residential unclassified living_street service'.split(): continue
            if any(tags.get(k) in ('no','private','destination') for k in ('motor_vehicle','access','hgv','vehicle')): continue
            for u,v in zip(seg.coords,list(seg.coords)[1:]):
                for a,b,exclude in [(u,v,('-1',)),(v,u,('yes','1','true'))]:
                    if tags.get('oneway') not in exclude:
                        graph.add_edge(a,b,weight=np.hypot(u[0]-v[0],u[1]-v[1]),way=w.id,
                            tags={k:v for k,v in tags.items() if k in 'highway name maxweight width maxheight surface hgv access oneway'.split()})
pbf = Path('Data/raw/osm/podlaskie-261108.osm.pbf')
digest(pbf)
Roads().apply_file(str(pbf),locations=True)
for record in sorted(seams): print(*record)
for way in (260806577,99899791):
    start,end = [next(tuple(s[3:]) for s in seams if s[1]==i) for i in (1393121148,way)]
    if nx.has_path(graph,start,end):
        route = nx.shortest_path(graph,start,end,weight='weight')
        print('XY',start,end,nx.path_weight(graph,route,'weight'))
        print({graph[u][v]['way']:graph[u][v]['tags'] for u,v in zip(route,route[1:])})
for product in ('orto','nmt'):
    files = json.loads(Path(f'Data/SourceManifests/wave-offline-{product}-{rid}.json').read_text())['files']
    inputs=[]
    for f in files:
        assert digest(f['local_path'])==f['sha256']
        inputs.append(rasterio.open(f['local_path']))
    if product=='nmt':
        a,_=merge(inputs,bounds=(770826.5,597246.5,772875.5,599295.5),res=1,nodata=-9999)
        print(a.shape,a.min(),a.max(),a[0,1024,1024],np.sum(a==-9999))
    else:
        for name,x,y,size in [('tile',771851,598271,2048),('yard',772867,597330,192),('south',771509,597247,192)]:
            l,r=x-size/2,x+size/2
            b,h=y-size/2,y+size/2
            a,_=merge(inputs,bounds=(l,b,r,h),res=.25)
            print(name,a.shape)
            im=Image.fromarray(a[:3].transpose(1,2,0)).resize((640,640))
            overlay=im.copy()
            draw=ImageDraw.Draw(overlay)
            for seg,wid in lines:
                draw.line([((e-l)*640/size,(h-n)*640/size) for e,n in seg.coords],fill='yellow' if wid==207645613 else 'cyan',width=2)
            pair=Image.new('RGB',(1280,640))
            pair.paste(im)
            pair.paste(overlay,(640,0))
            pair.save(out/(name+'.png'))
    for src in inputs: src.close()
print('seconds',time.monotonic()-t)
