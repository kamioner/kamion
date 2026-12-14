import sys
from pathlib import Path
s=Path(__file__).resolve().parent/"tmp"
sys.path.insert(0,str(s/"tools/worldgen"))
import build_region as b
rid="bialystok-pieczurki-grabowka"
reg=b.regions.get(rid)
raw=s/"Data/raw/derived"/rid
raw.mkdir(parents=True,exist_ok=True)
import json
folder=s/"Data/Regions"/rid
for key,f in [("nmt","terrain"),("orto","ortho")]:
    expected=json.loads((folder/(f+".json")).read_bytes())
    mid="wave-offline-"+key+"-"+rid
    if key=="nmt":
        z=b.terrain.mosaic_nodes(b.manifest_files(mid),reg.bbox)
        (raw/"heightmap_2049.r16").write_bytes(b.terrain.encode_u16(z)[0].tobytes())
        val=b.sha256_of(raw/"heightmap_2049.r16")
        assert val==expected["sha256_r16"]
    else:
        val=b.build_ortho(reg,raw,mid)["sha256"]
        assert val==expected["sha256"]
    print(key,val)
