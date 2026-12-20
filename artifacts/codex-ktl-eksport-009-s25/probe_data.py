import sys, json
from pathlib import Path
sys.path.insert(0, "tools/worldgen")
sys.path.insert(0, "tools/worldgen/ktl")
sys.path.insert(0, "artifacts/codex-ktl-q4-05-s25/deps")
from ktl import grid
from ktl import export_batch as eb

tiles = [l.strip() for l in Path("artifacts/codex-ktl-eksport-009-s25/tiles.txt").read_text().splitlines() if l.strip()]
need = set()
for t in tiles:
    need |= eb.needed_sheets(grid.bbox_of(t))
have = eb.nmt_index()
missing = sorted(need - have.keys())
print("NEED", len(need), "HAVE", len(have), "MISSING", len(missing))
print("MISSING_LIST", json.dumps(missing))

# scan candidate roots for asc files, index by godlo
def scan(root):
    found = {}
    root = Path(root)
    if not root.is_dir():
        return found
    for p in root.rglob("*.asc"):
        parts = p.stem.split("_", 2)
        godlo = parts[2] if len(parts) == 3 else p.stem
        found.setdefault(godlo, str(p))
    return found

roots = ["F:/kamion-archiwum/Data-raw", "F:/kamion-archiwum/cache-prep"]
extra = {}
for r in roots:
    for g, p in scan(r).items():
        extra.setdefault(g, []).append(p)
print("EXTRA_TOTAL", len(extra))
still = [g for g in missing if g not in extra]
print("STILL_MISSING", json.dumps(still))
for g in missing:
    if g in extra:
        print("FOUND", g, extra[g][0])
