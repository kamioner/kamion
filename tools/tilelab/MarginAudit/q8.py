"""Resolve Q8 overlay paths without staging or modifying the archive."""
import hashlib
import json
from pathlib import Path
import sys

root, archive, out = map(Path, sys.argv[1:])
base = root / "codex-ktl-q5-03-s25"
data = json.loads((base / "candidate-manifest.json").read_bytes())
paths = {p.stem: p for p in archive.glob("*.ktl")}
assert paths.keys() == data["tiles"].keys()
for folder in (base / "ktl", root / "codex-ktl-q5-07-s25/candidate",
               root / "codex-ktl-q5-17-s25/combined/tiles",
               root / "codex-ktl-q7-18-s25/final"):
    for tile, row in json.loads((folder / "manifest.json").read_bytes())["tiles"].items():
        paths[tile] = folder / (tile + ".ktl")
        data["tiles"][tile] = row
digest = hashlib.sha256((json.dumps(data, sort_keys=True, indent=2)+"\n").replace("\n", "\r\n").encode()).hexdigest()
if digest != "790c7e831cd1b21828c6b543fddd8fcfba8306e9444a9e34b6dce2ef060ccb03":
    raise ValueError(digest)
out.write_text("".join(f"{data['tiles'][k]['sha256']} {paths[k].resolve()}\n"
                       for k in sorted(paths)), encoding="utf-8")
print(len(paths), digest)
