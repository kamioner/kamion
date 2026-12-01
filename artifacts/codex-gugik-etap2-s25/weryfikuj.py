import csv,json,sys,zipfile
from pathlib import Path
from collections import Counter
sys.path.insert(0,"tools/worldgen")
from sources import sha256_of
D=Path(__file__).parent
rows=[]
plan=Path("Data/Plans/d67-etap2")
def table(name):
    with (plan/name).open(encoding="utf8") as src:
        return list(csv.DictReader(src))
packages={f"gugik-{r['paczka']}-{r['teryt']}" for r in table("paczki-powiatowe.csv")}
wanted={(r["produkt"],r["godło_1_5000"]) for r in table("arkusze.csv")}
for path in sorted(Path("Data/SourceManifests").glob("gugik-*.json")):
    ident=path.stem
    if ident not in packages and not (ident.startswith("gugik-nmt-") or "-rgb-0p25-" in ident): continue

    m=json.loads((Path("Data/SourceManifests")/(ident+".json")).read_text(encoding="utf8"))
    for f in m["files"]:
        if ident not in packages and (m["product"],f.get("godlo")) not in wanted: continue
        p=Path(f["local_path"])
        assert p.stat().st_size==f["size_bytes"] and sha256_of(p)==f["sha256"]
        if p.suffix==".zip":
            with zipfile.ZipFile(p) as z:
                assert z.namelist() and z.testzip() is None
        rows.append(dict(manifest=ident,produkt=m["product"],license=m["license"],attribution=m["attribution"],crc_zip="OK" if p.suffix.lower()==".zip" else "",**f))
with (D/"weryfikacja.csv").open("w",newline="",encoding="utf8") as out:
    keys=sorted(set().union(*(r.keys() for r in rows)))
    w=csv.DictWriter(out,keys)
    w.writeheader()
    w.writerows(rows)
print(len(rows),sum(r["size_bytes"] for r in rows),Counter(r["manifest"] for r in rows))
