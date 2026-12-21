from pathlib import Path
from collections import Counter
import struct
from ktl import schema, points
for id in ['109-078','121-090','095-140','090-108']:
    h,s=schema.decode(Path('F:/kamion-archiwum/ktl-podlasie/podlaskie-'+id+'.ktl').read_bytes())
    raw=s[3][2]
    off=4
    stats=Counter()
    area=Counter()
    for _ in range(s[3][1]):
        src,kind,pri,v,n=struct.unpack_from('<QBBHI',raw,off)
        off+=16
        stats[kind,src,v]+=1
        for i in range(n):
            size=struct.unpack_from('<I',raw,off)[0]
            off+=4
            pts=list(struct.iter_unpack('<HH',raw[off:off+4*size]))
            off+=size*4
            area[kind]-=sum(x*b-y*a for (x,y),(a,b) in zip(pts,pts[1:]+pts[:1]))/2/51200**2
    assert off==len(raw)
    trees=[r for r in points.decode_points(s[5][2]).values() if 'h' in r]
    print(id, 'sources',Counter(k for k,src,v in stats),'area',area,'trees',len(trees),'per ha',len(trees)/419.4304)
