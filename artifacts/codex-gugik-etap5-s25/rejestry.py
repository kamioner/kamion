import csv
import json
import sys
import zipfile
from pathlib import Path
from collections import defaultdict

import rasterio
from shapely.geometry import box
from shapely.ops import unary_union
sys.path.insert(0, "tools/worldgen")
from sources import sha256_of
from regions import REGIONS

plan = Path("Data/Plans/d67-etap5")
out = Path(__file__).parent
def read(name):
    with (plan/name).open(encoding="utf8", newline="") as stream:
        return list(csv.DictReader(stream))

def write(path, rows):
    with path.open("w", encoding="utf8", newline="") as stream:
        writer = csv.DictWriter(stream, rows[0], lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)

sheets, coverage, packages, old_cache = map(read, ["arkusze.csv","pokrycie.csv","paczki-powiatowe.csv","cache.csv"])
ids = {r["manifest"] for r in old_cache}
ids.update(j[0] for j in json.loads((out/"plan.json").read_text()))
ids.update(f"gugik-{r['paczka']}-{r['teryt']}" for r in packages)
wanted = {(r["produkt"],r["godło_1_5000"]) for r in sheets}
selected = {}
years = defaultdict(set)
bounds = defaultdict(list)
verified = []
for ident in sorted(ids):
    manifest = json.loads((Path("Data/SourceManifests")/(ident+".json")).read_text(encoding="utf8"))
    product = manifest["product"]
    for file in manifest["files"]:
        key = product, file.get("godlo")
        if product in {"NMT","ORTO"} and key not in wanted:
            continue
        path = Path(file["local_path"])
        assert path.stat().st_size == file["size_bytes"] and sha256_of(path) == file["sha256"], path
        entries = ""
        if path.suffix.lower() == ".zip":
            with zipfile.ZipFile(path) as archive:
                entries = len(archive.infolist())
                assert entries and archive.testzip() is None, path
        verified.append(dict(manifest=ident,local_path=path.as_posix(),sha256=file["sha256"],bytes=file["size_bytes"],crc_entries=entries))
        if key in wanted:
            row = dict(manifest=ident,godlo=key[1],local_path=path.as_posix(),sha256=file["sha256"])
            if key in selected:
                assert selected[key]["sha256"] == row["sha256"], key
                continue
            selected[key] = row
            years[key].add(file["akt_rok"])
            with rasterio.open(path) as ds:
                bounds[product].append(box(*ds.bounds))
assert selected.keys() == wanted
for row in sheets:
    key = row["produkt"],row["godło_1_5000"]
    row.update(status="LOKALNIE",geometria="lokalny_skorowidz",lata_lokalne=" ".join(sorted(years[key])))
for product, rectangles in bounds.items():
    geom = unary_union(rectangles)
    for row in coverage:
        tile = box(*REGIONS[row["region"]].bbox)
        row[product+"_proc_bbox"] = round(100*tile.intersection(geom).area/tile.area,2)
for row in packages:
    row["status"] = "LOKALNIE"
for name,rows in [("arkusze.csv",sheets),("pokrycie.csv",coverage),("paczki-powiatowe.csv",packages),("cache.csv",[selected[k] for k in sorted(selected)])]:
    write(plan/name, rows)
write(out/"weryfikacja.csv",verified)
