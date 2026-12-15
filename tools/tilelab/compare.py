"""Tabele wynikowe i kontrola identyczności tekstur trzech próbek."""
from collections import Counter
import csv
import hashlib
import json
from statistics import mean
import numpy as np
from audit import OUT, WORLD

tiles = ["bialystok-bojary", "bialystok-wygoda", "knyszyn-w"]
audit = json.loads((OUT/"audit.json").read_bytes())
player = json.loads((OUT/"player.json").read_bytes())
lines = []


def table(title, cols, rows):
    lines.extend(["", "### "+title, "", "|Miara|"+"|".join(cols)+"|", "|---|"+"---:|"*len(cols)])
    for name, row in rows:
        lines.append("|"+name+"|"+"|".join(f"{n:.3f}" for n in row)+"|")


def mb(items, labels):
    return [(label, [sum(v for k,v in entry.items() if k.startswith(prefix))/1e6 for entry in items])
            for label, prefix in labels]


blocks = [player["compressed"][t] for t in tiles]
table("Player po kompresji, MB", tiles, mb(blocks, [
    ("Sceny łącznie","scene"),("sharedassets łącznie","shared"),("Suma","")]))
raw = [player["raw"][t] for t in tiles]
table("BuildReport przed kompresją, MB", tiles, mb(raw, [
    ("Tekstury","Textures"),("GI","WorldGI"),("Instancje i prototypy","Instances"),
    ("High","Meshes/High"),("Low","Meshes/Low"),
])+[("Inne siatki",[x.get("Meshes",0)/1e6 for x in raw])]+mb(raw,[
    ("Kolizje","Collision"),("Materiały","Materials"),("Razem bez scen","")]))
products = [a["products"] for a in audit.values()]
table("Produkty GIS, MB",list(audit),mb(products,[
    (t+" "+g,t+"/"+g) for t in ["High","Low"]
    for g in ["terrain","roads","buildings","vegetation","collision","other","overhead"]
]+[(k,k) for k in ["instances","props","signs","textures","ortho","heightmap","total"]]))
unity = [audit[t]["unity"] for t in tiles]
table("Import Unity bez meta, MB", tiles, mb(unity, [(k,k) for k in unity[0]]))
table("WORLD_MEMORY, wartości z tile_graph", tiles, [
    (k,[audit[t]["memory"][k] for t in tiles]) for k in audit[tiles[0]]["memory"]])

rows = []
for run in ["before","after"]:
    with (OUT/(run+".csv")).open() as stream:
        values = list(csv.DictReader(stream))
    for weather in ["clear","overcast","razem"]:
        x = [float(v["ms"]) for v in values if weather in (v["weather"],"razem")]
        assert len(x) in (540,1080)
        rows.append((run+" "+weather,[1000/mean(x),*np.percentile(x,[50,95,99]),max(x),
                                    100*sum(n>33.3 for n in x)/len(x)]))
table("Player High 1920 × 1080",["FPS","p50 ms","p95 ms","p99 ms","max ms",">33,3 ms (%)"],rows)
(OUT/"tables.md").write_text("\n".join(lines)+"\n",encoding="utf-8")
paths = Counter()
with (OUT/"packed.tsv").open(encoding="utf-8-sig") as src:
    for name, path, kind, n in csv.reader(src,delimiter="\t"):
        if "/knyszyn-w/Textures/" in path:
            paths[path.split("/knyszyn-w/")[1]] += int(n)
same = {}
for rel, n in paths.items():
    files = [WORLD/t/rel for t in tiles]
    if all(f.is_file() for f in files):
        hashes = [hashlib.sha256(f.read_bytes()).hexdigest() for f in files]
        if len(set(hashes)) == 1:
            same[rel] = dict(sha256=hashes[0], packed=n)
(OUT/"same.json").write_text(json.dumps(same,indent=2))
print(len(paths),len(same),sum(x["packed"] for x in same.values()))
