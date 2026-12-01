"""Sprawdź oficjalne roczniki NMPT EVRF w lukach WCS."""
import csv
import json
import sys
from pathlib import Path
from collections import Counter
sys.path.insert(0,"tools/worldgen")
import gugik_index as gi
from regions import REGIONS
from ingest import sheet_files
out=Path(__file__).parent
rows=list(csv.DictReader(open("Data/Plans/d67-etap6/arkusze.csv",encoding="utf8")))
target={r["godło_1_5000"] for r in rows if r["produkt"]=="NMPT" and r["status"]!="LOKALNIE_WCS"}
boxes=[REGIONS[r["region"]].bbox for r in rows]
bounds=(min(b[0] for b in boxes)-32,min(b[1] for b in boxes)-32,max(b[2] for b in boxes)+32,max(b[3] for b in boxes)+32)
ep,tmpl,years=gi.INDEX_SERVICES["NMPT"]
jobs={}
session=gi._session()
for year in reversed(years):
    if not target-jobs.keys():break
    layer=tmpl.format(year=year)
    path=out/f"NMPT-{year}.xml"
    if not path.exists():path.write_bytes(gi.get_feature(session,ep,layer,bounds))
    sheets=gi.parse_features("NMPT",layer,path.read_bytes())
    print(year,len(sheets),Counter((s.attrs.get("char_przestrz"),s.attrs.get("format")) for s in sheets),flush=True)
    for s in sorted(sheets,key=lambda s:s.date or "",reverse=True):
        a=s.attrs
        g=a.get("godlo")
        if g in target and g not in jobs and a.get("uklad_xy")=="PL-1992" and a.get("uklad_h")=="PL-EVRF2007-NH":
            jobs[g]=sheet_files([a])[0]
print("godła",len(jobs),"z",len(target),flush=True)
(out/"nmpt-skorowidz.json").write_text(json.dumps(list(jobs.values()),ensure_ascii=False,indent=2),"utf8")
