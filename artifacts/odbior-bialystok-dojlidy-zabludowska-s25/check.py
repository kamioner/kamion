import json,csv,hashlib,math
from pathlib import Path
rid="bialystok-dojlidy-zabludowska"
def read(name,region=rid):
    return json.loads((Path("Data/Regions")/region/(name+".json")).read_text(encoding="utf8"))
g=read("roads.graph")
print(len(g["nodes"]),len(g["edges"]),len(json.loads(Path("Data/Regions",rid,"buildings.geojson").read_bytes())["features"]))
for key,limit,suffix in [("y",589055,"stoczni"),("x",783115,"gorne")]:
    def edge(graph):
        return {(p["x"],p["y"]):p["z_terrain"] for p in graph["nodes"] if p.get("boundary") and p[key]==limit}
    if not Path("Data/Regions/bialystok-dojlidy-"+suffix,"roads.graph.json").exists(): print(suffix,"missing",len(edge(g))); continue
    l,r=edge(g),edge(read("roads.graph","bialystok-dojlidy-"+suffix))
    print(suffix,len(l),len(r),len(l.keys()&r.keys()),"unpaired",l.keys()^r.keys(),"max dz",max((abs(l[p]-r[p]) for p in l.keys()&r.keys()),default=None))
    print("trunk",l.get((783980.969,589055)),r.get((783980.969,589055)))
chunks=read("generated/world_manifest")["chunks"]
print("GLB",sum(Path(c["file"]).exists() for c in chunks),len(chunks))
refs=list(csv.DictReader(open("research/refs-"+rid+"/manifest.csv",encoding="utf-8-sig")))
def photo(r):
    return Path("Data/raw/refs/refs-"+rid,r["plik"])
print("refs",len(refs),sum(photo(r).exists() and hashlib.sha256(photo(r).read_bytes()).hexdigest()==r["sha256"] for r in refs))
for c in read("control_cameras_place.authored")["cameras"]:
    x,y=c["pos_en"]
    def dist(r):return math.hypot(float(r["E2180"])-784139-x,float(r["N2180"])-588031-y)
    r=min(refs,key=dist)
    print(c["id"],c["heading_deg"],r["id"],round(dist(r),1),r["azymut_compass_angle"],photo(r).name)


