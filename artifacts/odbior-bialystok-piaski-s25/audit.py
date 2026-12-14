import json, csv, hashlib, math
from pathlib import Path
out=Path(__file__).parent
tile="bialystok-piaski"
def read(name, file="roads.graph.json"):
    return json.loads((Path("Data/Regions")/name/file).read_bytes())
g=read(tile)
route=read(tile,"route_start.json")
links=json.loads(Path("game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming/route_links.json").read_bytes())["links"]
print("route_links",len([l for l in links if tile in json.dumps(l)]))
print("route",route["length_m"],len(route["points_en"]), "nodes",len(route["graph_nodes"]))
for side,name,axis,line in [('S','krywlany','y',591103),('W','bema','x',776971),('N','sienkiewicza','y',593151),('E','mickiewicza','x',779019)]:
    def boundary(graph):
        return {(v["x"],v["y"]):v["z_terrain"] for v in graph["nodes"] if v.get("boundary") and v[axis]==line}
    a,b=boundary(g),boundary(read("bialystok-"+name))
    common=a.keys() & b.keys()
    print(side,name,len(a),len(b),len(common),"max dz",max((abs(a[k]-b[k]) for k in common),default=None),"unmatched",sorted(a.keys()^b.keys()))
    if side in 'SW':
        k=tuple(read(tile,'route_endpoints.json')['start_epsg2180' if side=='S' else 'end_epsg2180'])
        print(k,a.get(k),b.get(k))
refs=list(csv.DictReader(open("research/refs-"+tile+"/manifest.csv",encoding="utf-8-sig")))
for f in refs:
    assert hashlib.sha256(Path(f["plik"]).read_bytes()).hexdigest()==f["sha256"]
print("sha256",len(refs))
for cam in read(tile,"control_cameras_place.authored.json")["cameras"]:
    def dist(f):
        return math.dist(cam["pos_en"],[float(f["E2180"])-777995,float(f["N2180"])-592127])
    print(cam["id"],[(f["id"],round(dist(f),1),f["azymut"]) for f in sorted(refs,key=dist)[:3]])
