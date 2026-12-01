"""Odbiór planu z fizycznych plików. Nie zapisuje do Data/raw."""
import csv
import json
import sys
import zipfile
from collections import defaultdict
from pathlib import Path
import numpy as np
import rasterio
from shapely.geometry import box
from shapely.ops import unary_union

sys.path.insert(0,"tools/worldgen")
from regions import REGIONS
from sources import sha256_of

out=Path(__file__).parent
plan=Path("Data/Plans/d67-etap6")
sources=Path("Data/SourceManifests")
def read(name):
    with (plan/name).open(encoding="utf8",newline="") as stream:
        return list(csv.DictReader(stream))
def save(path,rows):
    with path.open("w",encoding="utf8",newline="") as stream:
        writer=csv.DictWriter(stream,rows[0],lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)

evidence=[]
def verify(manifest,record):
    path=Path(record["local_path"])
    assert record["url"].startswith(("https://opendata.geoportal.gov.pl/","https://mapy.geoportal.gov.pl/"))
    assert record["downloaded_utc"] and manifest["license"] and manifest["attribution"]
    assert path.stat().st_size==record["size_bytes"] and sha256_of(path)==record["sha256"],path
    entries=""
    if path.suffix==".zip":
        with zipfile.ZipFile(path) as archive:
            entries=len(archive.infolist())
            assert entries and archive.testzip() is None,path
    evidence.append(dict(manifest=manifest["id"],local_path=path.as_posix(),sha256=record["sha256"],
                         bytes=record["size_bytes"],zip_entries_crc_ok=entries))
    return path

sheets=read("arkusze.csv")
packages=read("paczki-powiatowe.csv")
coverage=read("pokrycie.csv")
wanted={(r["produkt"],r["godło_1_5000"]) for r in sheets if r["produkt"] in ("NMT","ORTO")}
options=defaultdict(list)
for pattern in ("gugik-nmt-*.json","gugik-orto-*-rgb-0p25-*.json"):
    for path in sources.glob(pattern):
        manifest=json.loads(path.read_text("utf8"))
        for rec in manifest["files"]:
            key=manifest["product"],rec["godlo"]
            if key in wanted and Path(rec["local_path"]).is_file():
                rank=(key[0]=="NMT" and rec.get("akt_rok")=="2025",rec.get("akt_data",""),
                      manifest["id"].endswith("d67-etap6"),manifest["id"])
                options[key].append((rank,manifest,rec))
pins=[]
bounds=defaultdict(list)
for key in sorted(wanted):
    if not options[key]: continue
    _,m,r=max(options[key],key=lambda item:item[0])
    path=verify(m,r)
    with rasterio.open(path) as ds:
        bounds[key[0]].append(box(*ds.bounds))
    pins.append(dict(manifest=m["id"],godlo=r["godlo"],local_path=path.as_posix(),sha256=r["sha256"]))
for kind,county in sorted({(r["paczka"],r["teryt"]) for r in packages}):
    manifest_path=sources/f"gugik-{kind}-{county}.json"
    if not manifest_path.exists(): continue
    m=json.loads(manifest_path.read_text("utf8"))
    for r in m["files"]: verify(m,r)
accepted={r["manifest"] for r in evidence}
for r in packages:
    if "gugik-"+r["paczka"]+"-"+r["teryt"] in accepted: r["status"]="LOKALNIE"
for r in sheets:
    if options.get((r["produkt"],r["godło_1_5000"])): r["status"]="LOKALNIE"
geometries={p:unary_union(parts) for p,parts in bounds.items()}
nmpt_file=sources/"gugik-nmpt-wcs-d67-etap6.json"
nmpt=json.loads(nmpt_file.read_text("utf8")) if nmpt_file.exists() else None
for r in coverage:
    tile=r["region"]
    a,b,c,d=map(int,REGIONS[tile].bbox)
    core=box(a,b,c,d)
    for p,g in geometries.items():
        r[p+"_proc_bbox"]=round(100*core.intersection(g).area/core.area,2)
    if nmpt:
        valid=np.zeros((d-b+64,c-a+64),bool)
        for rec in (rec for rec in nmpt["files"] if rec["tile"]==tile):
            path=verify(nmpt,rec)
            x,y,X,Y=rec["bbox"]
            with np.load(path) as data:
                valid[d+32-Y:d+32-y,x-a+32:X-a+32]=np.isfinite(data["dsm"])
        r["NMPT_proc_bbox"]=round(100*valid[32:-32,32:-32].mean(),2)
        for row in sheets:
            if row["produkt"]=="NMPT" and row["region"]==tile:
                row["status"]="LOKALNIE_WCS" if valid.all() else "WCS_CZESCIOWE"
for name,data in [("arkusze.csv",sheets),("pokrycie.csv",coverage),("cache.csv",pins),("paczki-powiatowe.csv",packages)]:
    save(plan/name,data)
save(out/"weryfikacja.csv",evidence)

