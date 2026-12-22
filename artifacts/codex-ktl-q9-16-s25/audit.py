from pathlib import Path
import sys, subprocess, hashlib
sys.path.insert(0,"tools/worldgen")
from ktl import schema
out=Path(__file__).parent.resolve()
src=Path("game/Assets/_Project/World/Runtime/Procedural")
tmp=out/"scratch"
tmp.mkdir(exist_ok=True)
for tile in ["087-063","109-078","080-080","082-085"]:
    name="podlaskie-"+tile+".ktl"
    path=Path("../../../artifacts/codex-ktl-q7-18-s25/final")/name
    if not path.exists(): path=Path("F:/kamion-archiwum/ktl-podlasie")/name
    data=path.read_bytes()
    h,s=schema.decode(data)
    print(tile,hashlib.sha256(data).hexdigest(),s[2][1],flush=True)
    (tmp/tile).write_bytes(s[2][2])
    (tmp/(tile+".terrain")).write_bytes(s[4][2])
    (tmp/(tile+".base")).write_text(str(h.base_evrf_cm))
for file in ["BuildingJobs.cs","Village.cs","VillageModules.cs"]:
    (tmp/file).write_bytes((src/file).read_bytes())
root=(src/"KtlRoot.cs").read_text(encoding="utf8")
surface=(src/"KtlSurfaces.cs").read_text(encoding="utf8")
def cut(s,a,b):return s[s.index(a):s.index(b,s.index(a))]
terrain=cut(root,"void Terrain(","\n          }" if "\n          }\n" in root else "\n        }")
plan=cut(surface,"int flags=r.ReadByte();","houses.Add(house);")
emit=cut(surface,"const Allocator alloc","// Building triangles own")
code=(out/"probe.txt").read_text(encoding="utf8").replace("/*terrain*/",terrain).replace("/*plan*/",plan.replace("if ((flags&2)!=0) continue;",'if ((flags&2)!=0) {Log("context",0,0,0); continue;}')).replace("/*emit*/",emit)
(tmp/"Program.cs").write_text(code,encoding="utf8")
(tmp/"probe.csproj").write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType><ImplicitUsings>enable</ImplicitUsings></PropertyGroup></Project>')
subprocess.run(["dotnet","run","-c","Release"],cwd=tmp,check=True)
