import sys, hashlib, json, shutil
from pathlib import Path
from tools.worldgen.ktl.export_batch import validate_export

out = Path(__file__).resolve().parent / "input"
out.mkdir(exist_ok=True)
archive = Path("F:/kamion-archiwum/ktl-podlasie")
def source(i):
    return Path("../../../artifacts") / f"codex-ktl-q5-{i:02}-s25"

data = json.loads((source(3)/"candidate-manifest.json").read_text())
paths = {p.stem:p for p in archive.glob("*.ktl")}
assert paths.keys() == data["tiles"].keys()
for folder in [source(3)/"ktl",source(7)/"candidate",source(17)/"combined/tiles",*([out.parent/"final"] if "--final" in sys.argv else [])]:
    patch = json.loads((folder/"manifest.json").read_text())
    for key in ("schema","generator","library","library_sha256"):
        assert patch[key] == data[key], (folder,key)
    for tile, row in patch["tiles"].items():
        assert tile in paths
        paths[tile] = folder / (tile+".ktl")
        data["tiles"][tile] = row
    print(folder,len(patch["tiles"]),flush=True)
for path in paths.values():
    target = out/path.name
    if not target.exists() or hashlib.sha256(target.read_bytes()).hexdigest()!=data["tiles"][path.stem]["sha256"]:
        shutil.copyfile(path,target)
manifest = out/"manifest.json"
manifest.write_text(json.dumps(data,sort_keys=True,indent=2)+"\n",encoding="utf-8")
errors = validate_export(out,manifest,paths)
print(len(paths),hashlib.sha256(manifest.read_bytes()).hexdigest(),len(errors),errors[:10])
raise SystemExit(bool(errors))


