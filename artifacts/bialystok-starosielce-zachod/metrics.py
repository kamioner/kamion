import json, math, hashlib
from pathlib import Path
out=Path(__file__).parent
rid=out.name
d=Path("Data/Regions")/rid
raw=Path("Data/raw/derived")/rid
def read(p): return json.loads(p.read_text(encoding="utf-8-sig"))
route=read(d/"route_start.json")
p=route["points_en"]
def radius(a,b,c):
    area2=abs((b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1]))
    return math.dist(a,b)*math.dist(b,c)*math.dist(a,c)/(2*area2) if area2 else math.inf
print(route["length_m"],p[0],p[-1])
for k in (2,3,4):
    print("stride",k,"min_radius_m, index", min((radius(p[i-k],p[i],p[i+k]),i) for i in range(k,len(p)-k)))
for pattern in ["chunk_?_?.glb","chunk_?_?.low.glb"]:
    files=list((raw/"world").glob(pattern))
    assert len(files)==64
    print(pattern,len(files),sum(f.stat().st_size for f in files))
for row in read(d/"generated/streetscape_qa.json")["mesh_budget"]["frame_estimate"]:
    if row["tris_high"]>2000000 or row["tris_low"]>600000: print(row["camera"],row["tris_high"],row["tris_low"])
with (out/"sha256.txt").open("w") as log:
    for root in [raw,d,Path("Data/SourceManifests"),Path("game/Assets/_Project/UI/Resources/CabDisplay/Nav")]:
        for f in sorted(root.rglob("*") if root in (d,raw) else root.glob("*"+rid+"*")):
            if f.is_file():
                with f.open("rb") as stream: print(hashlib.file_digest(stream,"sha256").hexdigest(),f.stat().st_size,f.as_posix(),file=log)
