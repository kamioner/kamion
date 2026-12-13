import json
from pathlib import Path
out=Path(__file__).resolve().parent
def portals(rid,axis,value):
    graph=json.loads(Path(f'Data/Regions/{rid}/roads.graph.json').read_text(encoding="utf8"))
    nodes={n["id"]:n for n in graph["nodes"] if n.get("boundary") and n[axis]==value}
    for e in graph["edges"]:
        for end in ("from","to"):
            if e[end] in nodes:
                n=nodes[e[end]]
                yield (e["osm_way"],n["x"],n["y"]), (n["z_terrain"],end,{k:v["v"] for k,v in e["attrs"].items() if k in ("lanes","width","oneway","highway","width_m")})
for neighbor,axis,value in [('dk65-02','x',770827),('bialystok-knyszynska','y',597247),('bialystok-bacieczki-polnoc','x',772875)]:
    print(neighbor)
    local=dict(portals(out.name,axis,value))
    try: other=dict(portals(neighbor,axis,value))
    except FileNotFoundError: other={}
    for key in sorted(local.keys()|other.keys()):
        print(key,local.get(key),other.get(key),'dz', round(local[key][0]-other[key][0],3) if key in local and key in other and None not in [local[key][0],other[key][0]] else 'UNVERIFIED')
