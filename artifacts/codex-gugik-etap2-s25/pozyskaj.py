import csv,json,sys,subprocess,shutil,os
from pathlib import Path
from datetime import datetime, timezone
from concurrent.futures import ThreadPoolExecutor
sys.path.insert(0,str(Path("tools/worldgen").absolute()))
import gugik_index as gi
from ingest import sheet_files,LIC_GUGIK
from sources import MANIFEST_DIR,now_utc,sha256_of
from regions import REGIONS
D=Path(__file__).parent
P=Path("Data/Plans/d67-etap2")
rows=list(csv.DictReader((P/"arkusze.csv").open(encoding="utf8")))
if (D/'plan.json').exists():
    jobs=json.loads((D/'plan.json').read_text(encoding='utf8'))
else:
    jobs=[]
    for p in ("NMT","ORTO"):
        needed={r["godło_1_5000"] for r in rows if r["produkt"]==p and r["status"]=="DO_POZYSKANIA"}
        for manifest in MANIFEST_DIR.glob("gugik-*.json"):
            m=json.loads(manifest.read_text(encoding="utf8"))
            if m.get("product")!=p or (p=="ORTO" and "-rgb-0p25-" not in manifest.name): continue
            for f in m.get("files",[]):
                if f.get("godlo") in needed and Path(f["local_path"]).is_file():
                    needed.discard(f["godlo"])
        bb=[REGIONS[r["region"]].bbox for r in rows]
        bounds=(min(b[0] for b in bb)-32,min(b[1] for b in bb)-32,max(b[2] for b in bb)+32,max(b[3] for b in bb)+32)
        ep,tmpl,years=gi.INDEX_SERVICES[p]
        for year in reversed(years):
            if not needed: break
            layer=tmpl.format(year=year)
            cache=D/f"{p}-{year}.xml"
            if not cache.exists():
                xml=gi.get_feature(gi._session(),ep,layer,bounds)
                cache.write_bytes(xml)
            sheets=gi.parse_features(p,layer,cache.read_bytes())
            for s in sorted(sheets,key=lambda x:x.date or "",reverse=True):
                a=s.attrs
                g=a.get("godlo")
                if g not in needed or a.get("uklad_xy")!="PL-1992": continue
                if p=="NMT" and (a.get("char_przestrz")!="1.00 m" or a.get("uklad_h")!="PL-EVRF2007-NH" or not a.get("format","").startswith("ARC/INFO")): continue
                if p=="ORTO" and (a.get("piksel")!="0.25" or a.get("kolor")!="RGB"): continue
                f=sheet_files([a])[0]
                rid="d67-etap2"
                ident=f"gugik-nmt-{year}-{rid}" if p=="NMT" else f"gugik-orto-{year}-rgb-0p25-{rid}"
                jobs.append((ident,f,ident))
                needed.remove(g)
            print(p,year,"braki",len(needed),flush=True)
def head(j):
    ident,f,folder=j
    assert f["url"].startswith("https://opendata.geoportal.gov.pl/")
    h=subprocess.check_output(["curl.exe","-fsSI","--retry","3",f["url"]]).decode("latin1")
    f["size_bytes"]=int(next(l.split(":")[1] for l in h.splitlines() if l.lower().startswith("content-length:")))
with ThreadPoolExecutor(3) as ex: list(ex.map(head,[j for j in jobs if not j[1].get("size_bytes")]))
size=sum(j[1]["size_bytes"] for j in jobs)
print("preflight",len(jobs),size,shutil.disk_usage(".").free,flush=True)
assert shutil.disk_usage(".").free-size>=150*10**9
(D/"plan.json").write_text(json.dumps(jobs,indent=2),encoding="utf8")
def download(j):
    ident,f,folder=j
    dst=Path("Data/raw/gugik")/folder/f["name"]
    dst.parent.mkdir(exist_ok=True)
    if not dst.exists():
        part=D/(f["name"]+".part")
        assert shutil.disk_usage(".").free-f["size_bytes"]*3>=150*10**9
        subprocess.run(["curl.exe","-fsS","--connect-timeout","20","--speed-limit","1024","--speed-time","45","--retry","4","-C","-","-o",str(part),f["url"]],check=True)
        assert part.stat().st_size==f["size_bytes"]
        os.link(part,dst)
        part.unlink()
    assert dst.stat().st_size==f["size_bytes"]
    f.update(local_path=dst.as_posix(),sha256=sha256_of(dst),downloaded_utc=datetime.fromtimestamp(dst.stat().st_mtime, timezone.utc).isoformat(timespec="seconds"))
with ThreadPoolExecutor(3) as ex: list(ex.map(download,jobs))
for ident in sorted({j[0] for j in jobs}):
    files=[{k:v for k,v in f.items() if k!="name"} for i,f,_ in jobs if i==ident]
    if "-orto-" in ident: template="gugik-orto-2024-rgb-0p25-s8-05"
    else: template="gugik-nmt-2025-s8-05"
    m=json.loads((MANIFEST_DIR/(template+".json")).read_text(encoding="utf8"))
    for k in ("extent","accuracy","source_survey"): m.pop(k,None)
    m.update(id=ident,name=ident,region="d67-etap2",used_by=["Data/Plans/d67-etap2"],files=files)
    (MANIFEST_DIR/(ident+".json")).write_text(json.dumps(m,ensure_ascii=False,indent=2)+"\n",encoding="utf8")
