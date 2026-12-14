import json, pathlib, math, csv, sys
root=pathlib.Path("Data/Regions")
tile="bialystok-starosielce-klepacze"
def read(t,f="roads.graph"):
    return json.loads((root/t/(f+".json")).read_text(encoding="utf-8-sig"))
g=read(tile)
out=csv.writer(sys.stdout,lineterminator="\n")
out.writerow(["side","neighbor","x","y","way","neighbor_way","xy_m","dz_neighbor_m","route"])
for side,t,axis,end in [("N","bialystok-starosielce-zachod","y","start"),("E","dw669-paderewskiego","x","end")]:
    h=read(t)
    def points(graph):
        return {(n["x"],n["y"]):(n["z_terrain"],next(e["osm_way"] for e in graph["edges"] if n["id"] in (e["from"],e["to"]))) for n in graph["nodes"] if n.get("boundary") and n[axis]==g["bbox"][3 if side=="N" else 2]}
    a,b=points(g),points(h)
    for p in sorted(a.keys()|b.keys()):
        u=a.get(p)
        v=b.get(p)
        out.writerow([side,t,*p,u and u[1],v and v[1],round(min(math.dist(p,q) for q in (b if u else a)),4) if a and b else None,round(v[0]-u[0],3) if u and v else None,list(p)==read(tile,"route_endpoints")[end+"_epsg2180"]])

