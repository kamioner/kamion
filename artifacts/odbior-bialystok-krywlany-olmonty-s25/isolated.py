"""Prywatny przebieg ADR 0376. Uruchom przez wgpy.cmd -B pod heavy."""
from pathlib import Path
import sys, shutil, json, os
root = Path.cwd()
ev = Path(__file__).resolve().parent
rid = "bialystok-krywlany-olmonty"
work = ev / "scratch"
src = root / "Data/Regions" / rid
tile = work / "tiles" / rid
raw = work / "mesh"
sys.path.insert(0,str(root / "tools/worldgen"))
os.environ["KAMION_OFFLINE"]="1"
def guard(event,args):
    if event=="open" and isinstance(args[0],str) and args[2] & (os.O_WRONLY|os.O_RDWR|os.O_CREAT):
        p=Path(args[0]).resolve()
        if p.is_relative_to(root) and not p.is_relative_to(ev):
            raise PermissionError(p)
sys.addaudithook(guard)
shutil.copytree(src,tile,dirs_exist_ok=True)
import build_region as br
from types import SimpleNamespace
tm=json.loads((tile/"terrain.json").read_text())
meta,_=br.build_terrain(SimpleNamespace(id=rid,bbox=tuple(tm["bbox"])),tile,raw,tm["source_manifest"])
assert meta["sha256_r16"]==tm["sha256_r16"]
print("R16",meta["sha256_r16"])
# Redirect only the input/output paths of this region, including paths in manifests.
join=Path.__truediv__
def mapped(self,part):
    p=join(self,part)
    if p.name==rid+"-far-field.manifest.json":return join(ev,p.name)
    if p==src:return tile
    if p.is_relative_to(src):return join(tile,p.relative_to(src))
    if p.is_relative_to(derived):return join(raw,p.relative_to(derived))
    return p
derived=root/"Data/raw/derived"/rid
Path.__truediv__=mapped
from roads import build_world as bw
bw.build(rid,out_root=raw/"world",route_graph=False)
import subprocess
subprocess.run(["pwsh","-File",str(ev/"view.ps1")],check=True)


