import sys,json,csv
from pathlib import Path
rid="bialystok-dojlidy-stoczni"
f=Path("Data/Regions")/rid/"control_cameras_place.authored.json"
doc=json.loads(f.read_text(encoding="utf8"))
for m in csv.DictReader(open("research/refs-"+rid+"/manifest.csv",encoding="utf-8-sig")):
    if m["id"] not in ("M03","M13","M25"): continue
    key="stoczni_ref_"+m["id"].lower()
    doc["cameras"]=[e for e in doc["cameras"] if e["id"]!=key]
    doc["cameras"].append(dict(id=key,pos_en=[round(float(m["E2180"])-784139,2),round(float(m["N2180"])-590079,2)],heading_deg=float(m["azymut"]),eye_m=2.5,fov_deg=45,pitch_deg=-3,note="research/refs-"+rid+"/manifest.csv "+m["id"]+" (pozycja i azymut przybliżone)."))
f.write_text(json.dumps(doc,ensure_ascii=False,indent=2)+"\n",encoding="utf8",newline="\n")
