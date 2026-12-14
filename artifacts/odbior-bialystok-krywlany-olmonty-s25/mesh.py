from pathlib import Path
import numpy as np, json, struct
from PIL import Image,ImageDraw
ev=Path(__file__).parent
files=list((ev/'scratch/mesh/world').glob('*.glb'))
assert len(files)==130
for key,x,y in [('A01',-45,979),('A18',991,-87)]:
    plot=Image.new('RGB',(512,512),'#19232b')
    draw=ImageDraw.Draw(plot)
    draw.rectangle((256+(-1024-x)*4,256+(y-1024)*4,256+(1024-x)*4,256+(y+1024)*4),fill='#bfc9aa')
    for f in files:
        b=f.read_bytes()
        magic,v,size,n=struct.unpack_from('<4sIII',b)
        assert magic==b'glTF' and v==2 and size==len(b)
        if '.low.' in f.name or 'chunk' not in f.name:continue
        j=json.loads(b[20:20+n])
        def read(i):
            a=j['accessors'][i]
            view=j['bufferViews'][a['bufferView']]
            return np.frombuffer(b,{5126:'<f4',5125:'<u4',5123:'<u2'}[a['componentType']],a['count']*(3 if a['type']=='VEC3' else 1),28+n+view.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,3)
        for node in j['nodes']:
            if node['name'] not in ['road','buildings','markings']:continue
            for p in j['meshes'][node['mesh']]['primitives']:
                pts=read(p['attributes']['POSITION'])[:,[0,2]]*[-4,-4]+[256-x*4,256+y*4]
                if (pts.min(0)>512).any() or (pts.max(0)<0).any():continue
                tris=pts[read(p['indices'])]
                mat=j['materials'][p['material']]['name']
                color={'buildings':'#ac5133','markings':'white','road':'#474c51' if mat=='road_asphalt' else '#948c80'}[node['name']]
                for tri in tris[((tris.min(1)<512)&(tris.max(1)>=0)).all(1)]:
                    draw.polygon(tri.flatten().tolist(),fill=color)
    plot.save(ev/(key+'-mesh.png'))

