import csv,json,sys
from pathlib import Path
from collections import defaultdict
import rasterio
from shapely.geometry import box
from shapely.ops import unary_union
sys.path.insert(0,"tools/worldgen")
from regions import REGIONS
from sources import MANIFEST_DIR
P=Path("Data/Plans/d67-etap2")
def read(name):
    with (P/name).open(encoding="utf8") as f: return list(csv.DictReader(f))
def write(name,rows):
    with (P/name).open("w",encoding="utf8",newline="") as f:
        w=csv.DictWriter(f,rows[0],lineterminator="\n")
        w.writeheader()
        w.writerows(rows)
sheets=read("arkusze.csv")
wanted={(r["produkt"],r["godło_1_5000"]) for r in sheets}
bounds=defaultdict(list)
years=defaultdict(set)
seen=set()
for pattern in ("gugik-nmt-*.json","gugik-orto-*-rgb-0p25-*.json"):
    for path in MANIFEST_DIR.glob(pattern):
        m=json.loads(path.read_text(encoding="utf8"))
        for f in m["files"]:
            key=m["product"],f["godlo"]
            if not Path(f["local_path"]).is_file() or key not in wanted or f["sha256"] in seen: continue
            with rasterio.open(f["local_path"]) as ds:
                bounds[key].append(box(*ds.bounds))
            years[key].add(f["akt_rok"])
            seen.add(f["sha256"])
for r in sheets:
    key=r["produkt"],r["godło_1_5000"]
    assert bounds[key]
    r.update(status="LOKALNIE")
coverage=read("pokrycie.csv")
for r in coverage:
    tile=box(*REGIONS[r["region"]].bbox)
    for p in ("NMT","ORTO"):
        geom=unary_union([g for (product,_),gs in bounds.items() if product==p for g in gs])
        r[p+"_proc_bbox"]=round(100*tile.intersection(geom).area/tile.area,2)
packages=read("paczki-powiatowe.csv")
for r in packages:
    if r["status"]!="LOKALNIE":
        assert (MANIFEST_DIR/f"gugik-{r['paczka']}-{r['teryt']}.json").is_file()
        r["status"]="LOKALNIE"
for name,data in [("arkusze.csv",sheets),("pokrycie.csv",coverage),("paczki-powiatowe.csv",packages)]: write(name,data)

