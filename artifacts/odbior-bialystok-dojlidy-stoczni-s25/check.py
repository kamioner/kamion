import json, yaml, math, statistics
from pathlib import Path
base=Path("Data/Regions")
r="bialystok-dojlidy-stoczni"
routes=[]
for t in ["kolonia","stoczni","zabludowska"]:
    p=(Path(__file__).parent/"run" if t=="stoczni" else Path("."))/base/("bialystok-dojlidy-"+t)
    o=yaml.safe_load((p/"region.yaml").read_text(encoding="utf8"))["origin"]
    pts=json.loads((p/"route_start.json").read_text(encoding="utf8"))["points_en"]
    pts=[(x+o["x"],y+o["y"]) for x,y in pts]
    print(t,len(pts),pts[0],pts[-1])
    if routes: print("join_m",math.dist(routes[-1][-1],pts[0]))
    routes.append(pts)
rows={}
for p in sorted(base.glob("*/buildings.geojson")):
    if p.parent.name==r: continue
    for f in json.loads(p.read_text(encoding="utf8"))["features"]:
        pr=f["properties"]
        if pr.get("height_lod1_2024_m") and pr.get("storeys") and pr["footprint_source"]=="bdot10k":
            rows[f["id"]]=pr["height_lod1_2024_m"]-3.0*pr["storeys"]
print("without Stoczni",len(rows),statistics.median(rows.values()))
