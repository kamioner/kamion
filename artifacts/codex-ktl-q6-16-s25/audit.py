from pathlib import Path
import struct, io, json, hashlib, collections, sys
sys.path.insert(0,"tools/worldgen")
from ktl import schema
root=Path("F:/kamion-archiwum/ktl-podlasie")
manifest=json.loads(Path("../../../artifacts/codex-ktl-q5-03-s25/candidate-manifest.json").read_bytes())
for tile in ("109-078","082-085","087-063","080-080"):
    key="podlaskie-"+tile
    blob=(root/(key+".ktl")).read_bytes()
    assert hashlib.sha256(blob).hexdigest()==manifest["tiles"][key]["sha256"]
    f=io.BytesIO(schema.decode(blob)[1][2][2])
    def read(fmt):
        return struct.unpack("<"+fmt,f.read(struct.calcsize("<"+fmt)))
    def one(fmt):
        return read(fmt)[0]
    counts=collections.Counter()
    homes=[]
    for i in range(one("I")):
        flags,part=read("BI")
        fmt="i" if flags&1 else "H"
        ident,_,kind,source,roof=[f.read(one("H")).decode() for _ in range(5)]
        heights=read(fmt*one("B").bit_count())
        rings=[[read(fmt*2) for _ in range(one("H"))] for _ in range(one("H"))]
        if flags&2: continue
        counts[kind]+=1
        if kind=="budynki mieszkalne":
            homes.append(tuple(round(sum(a)/len(a)*.04-1024,2) for a in zip(*rings[0]))+(heights,source))
    assert not f.read()
    print(tile,counts,len(homes),homes[:4])
    out=Path(__file__).parent/"input"
    out.mkdir(exist_ok=True)
    (out/(key+".ktl")).write_bytes(blob)
(out/"manifest.json").write_text(json.dumps(manifest),encoding="utf-8")
