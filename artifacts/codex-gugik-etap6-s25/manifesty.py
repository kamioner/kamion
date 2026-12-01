"""Zapisz manifesty tylko dla kompletnych plików planu (również po przerwaniu)."""
import json
import sys
import zipfile
from collections import defaultdict
from datetime import datetime, timezone
from pathlib import Path
sys.path.insert(0,"tools/worldgen")
from sources import sha256_of

out=Path(__file__).parent
sources=Path("Data/SourceManifests")
groups=defaultdict(list)
plan_path=out/("plan-nmpt.json" if "--nmpt" in sys.argv else "plan.json")
for ident, record, folder in json.loads(plan_path.read_text("utf8")):
    path=Path("Data/raw/gugik")/folder/record["name"]
    if not path.is_file():
        continue
    assert path.stat().st_size==record["size_bytes"]
    if path.suffix==".zip":
        with zipfile.ZipFile(path) as archive:
            assert archive.infolist() and archive.testzip() is None
    data={k:v for k,v in record.items() if k!="name"}
    data.update(local_path=path.as_posix(),sha256=sha256_of(path),
                downloaded_utc=datetime.fromtimestamp(path.stat().st_mtime,timezone.utc).isoformat())
    groups[ident].append(data)
for ident,files in groups.items():
    county=ident[-4:] if ident.endswith(("-2001","-2011")) else None
    template=ident[:-4]+"2002" if county else ("gugik-nmt-2025-s8-05" if any(s in ident for s in ("-nmt-","-nmpt-")) else "gugik-orto-2024-rgb-0p25-s8-05")
    manifest=json.loads((sources/(template+".json")).read_text("utf8"))
    for k in ("extent","accuracy","source_survey"): manifest.pop(k,None)
    if "-nmpt-" in ident:
        import gugik_index as gi
        manifest.update(product="NMPT",index_service=gi.INDEX_SERVICES["NMPT"][0],resolution_m=float(files[0]["char_przestrz"].split()[0]))
    manifest.update(id=ident,name=ident,region="powiat "+county if county else "d67-etap6",
                    used_by=["Data/Plans/d67-etap6"],files=files)
    (sources/(ident+".json")).write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+"\n","utf8")

