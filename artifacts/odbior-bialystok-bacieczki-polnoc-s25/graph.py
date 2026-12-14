import json,csv,pathlib,math
root=pathlib.Path("Data/Regions")
r="bialystok-bacieczki-polnoc"
def graph(tile):
    f=root/tile/"roads.graph.json"
    return json.loads(f.read_bytes()) if f.exists() else None
g=graph(r)
route=json.loads((root/r/"route_start.json").read_bytes())
print(route["length_m"],len(route["points_en"]),route["points_en"][0],route["points_en"][-1])
def exits(graph,i,v):
    return {(n["x"],n["y"],e["osm_way"]):n["z_terrain"] for n in graph["nodes"] if n.get("boundary") and n[i]==v for e in graph["edges"] if n["id"] in (e["from"],e["to"])}
with pathlib.Path(__file__).with_name("szwy.csv").open("w",newline="") as stream:
    out=csv.writer(stream)
    out.writerow(["side","neighbor","E","N","way","terrain_m","neighbor_m","abs_dz_m","status"])
    for side,i,v,tile in zip("WSEN","xyxy",g["bbox"],["bacieczki-dobrzyniewo","kleeberga","zawady-zachod","bacieczki-lence"]):
        h=graph("bialystok-"+tile)
        a=exits(g,i,v)
        b=exits(h,i,v) if h else {}
        print(side,len(a),len(b),len(a.keys()&b.keys()))
        for k in sorted(a.keys()|b.keys()):
            both=k in a and k in b
            out.writerow([side,tile,*k,a.get(k),b.get(k),round(abs(a[k]-b[k]),4) if both else None,"XY+way" if both else "missing graph" if not h else "unmatched"])
