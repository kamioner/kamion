from pathlib import Path
import struct
import hashlib
import sys
import json
sys.path.insert(0,"tools/worldgen/ktl")
from lab_profile import upgrade
p=Path(sys.argv[1])
r=Path("Data/Regions/knyszyn-w")
base=(p/"base.ktl").read_bytes()
data=(p/"detail.ktl").read_bytes()
graph=json.loads((r/"roads.graph.json").read_bytes())
src=json.loads((r/"generated/streetscape_sources.json").read_bytes())
assert data==upgrade(base,graph,src,True)[0]
assert len(data)<=2_000_000 and data[:4]==b"KTLR"
a=b=8
for edge in graph["edges"]:
    b+=1
    n=8+6*struct.unpack_from("<H",base,a+6)[0]
    flags=data[b-1]
    if flags&3==1:
        assert struct.unpack_from("<H",data,b)[0]<1200
        b+=2
    trim=18 if flags&32 else 6
    lo=trim if flags&4 else 0
    hi=trim if flags&8 else 0
    size=8+6*struct.unpack_from("<H",data,b+6)[0]
    expected=base[a+8+lo:a+n-hi]
    if flags&64:
        for i in range(0,len(expected),6):
            assert data[b+8+i:b+12+i]==expected[i:i+4]
    else:
        assert data[b+8:b+size]==expected
    a+=n;b+=size
def read16():
    global b
    v=struct.unpack_from("<H",data,b)[0]
    b+=2
    return v
from shapely import Polygon
for _ in range(read16()):
    rings=[]
    for _ in range(read16()):
        ring=[]
        for _ in range(read16()):
            ring.append(struct.unpack_from("<ii",data,b))
            b+=10
        rings.append(ring)
    assert Polygon(rings[0],rings[1:]).is_valid
for _ in range(read16()):
    assert read16()==2
    rings=[]
    for _ in range(2):
        ring=[]
        for _ in range(read16()):
            ring.append(struct.unpack_from("<ii",data,b))
            b+=10
        rings.append(ring)
    assert Polygon(rings[0],rings[1:]).is_valid
for _ in range(read16()):
    assert read16()==1 and read16()==4
    b+=40
n=struct.unpack_from("<I",data,b)[0]
b+=4
assert n==897**2
from lab_profile import ground_mask
import numpy as np
cover=np.frombuffer(ground_mask(graph,src),np.uint8).reshape(1025,1025)
raw=np.frombuffer(data[b:b+n],np.uint8).reshape(897,897)
expected=np.choose(cover[::-8,::8]>>6,[100,0,255,100])
assert np.mean(abs(raw[::7,::7]-expected)) < np.mean(abs(raw[::-7,::7]-expected))
b+=n
nodes=[]
for i in range(1024):
    assert base[a]==data[b]
    step=data[b]
    for y in range(0,65,step):
        for x in range(0,65,step):
            k=(i%32*64+x,i//32*64+y)
            h=struct.unpack_from("<H",data,b+1)[0]
            orig=struct.unpack_from("<H",base,a+1)[0]
            assert 0<=orig-h<=48 and (orig==h or not set(k)&{0,2048})
            nodes.append((k,h))
            a+=2;b+=2
    a+=1;b+=1
seen={}
for i,(k,h) in enumerate(nodes):
    pair=(h,data[b+i])
    assert seen.setdefault(k,pair)==pair
assert data[b+len(nodes):]==base[a:]
print("SHA256",hashlib.sha256(data).hexdigest(),"bytes",len(data),"samples",len(nodes),"shared_checked",len(nodes)-len(seen))
print("cover counts", [sum(v[1]>>4==i for v in seen.values()) for i in range(16)])
print("PASS deterministic, shared edges, boundary, depth, road geometry, houses, points, cameras")

from collections import Counter
pts=Counter()
zero=Counter()
o=a+4+15*struct.unpack_from("<I",base,a)[0]
groups=struct.unpack_from("<I",base,o)[0]
o+=4
for _ in range(groups):
    x,y,l,n=struct.unpack_from("<BBBH",base,o)
    o+=5
    model=base[o:o+l].decode()
    o+=l
    pts[model]+=n
    for _ in range(n):
        if not struct.unpack_from("<H",base,o+8)[0]:zero[model]+=1
        o+=10
assert o+72==len(base)
print('tree',sum(v for k,v in pts.items() if k.startswith('tree_')),'zero',sum(v for k,v in zero.items() if k.startswith('tree_')))
print(pts.most_common(24))
print("missing atlases", [(k,v) for k,v in pts.items() if k.startswith("tree_") and
                          not Path(f"art-source/world/vegetation/impostor_{k}.png").exists()])
print("props", sorted(k for k in pts if not k.startswith("tree_") or k.startswith("tree_floor")))
(p/"props.txt").write_text("\n".join(sorted(k for k in pts if not k.startswith("tree_") or k.startswith("tree_floor"))), encoding="utf-8")
