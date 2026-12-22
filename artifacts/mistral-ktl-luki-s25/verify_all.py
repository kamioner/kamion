"""Dla kazdego z 102 kafli: replikacja footprints.export (BDOT 2002/2005/2011) — tylko odczyt."""
import json
import sys
from pathlib import Path
ROOT = Path.cwd()
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))
sys.path.insert(0, str(ROOT / "tools" / "worldgen" / "ktl"))
import pyogrio
from shapely.geometry import mapping
from ktl import grid
from ktl import footprints

RAW = ROOT / "Data" / "raw" / "gugik"

def bdot_path(teryt):
    p = RAW / f"bdot10k-{teryt}" / "gpkg" / f"PL.PZGiK.335.BDOT10k.{teryt}__OT_BUBD_A.gpkg"
    return p if p.is_file() else None

AUDIT = Path("C:/Users/matma/Documents/Claude/kamion/artifacts/mistral-audyt-plikow-ktl-s25")
gaps = [l.split(",")[1].strip() for l in (AUDIT / "ktl-gaps.csv").read_text().splitlines()[1:] if l.startswith("plan_missing_on_disk")]
tiles = gaps + ["podlaskie-066-100", "podlaskie-068-116", "podlaskie-115-072", "podlaskie-115-073"]
out = {}
for n, tile in enumerate(tiles):
    bbox = grid.bbox_of(tile)
    frames = [pyogrio.read_dataframe(bdot_path(c), bbox=bbox) for c in ("2002", "2005", "2011") if bdot_path(c)]
    rows, seen = [], set()
    for frame in frames:
        for rec in frame.itertuples(index=False):
            ident = str(getattr(rec, "LOKALNYID"))
            if ident in seen: continue
            seen.add(ident)
            geom = rec.geometry
            if geom is None or geom.is_empty: continue
            rows.append((ident, rec, geom))
    features = [{"id": i, "properties": {"footprint_source": "bdot10k"}, "geometry": mapping(g)}
                for i, r, g in sorted(rows)]
    try:
        raw, audit = footprints.export(features, bbox, 10000)
        out[tile] = {"footprints": "OK", "buildings": len(audit)}
    except ValueError as exc:
        out[tile] = {"footprints": "RAISE", "error": str(exc)}
    if n % 10 == 0:
        print(n, tile, out[tile]["footprints"], flush=True)
(ROOT / "artifacts/mistral-ktl-luki-s25/verify_all.json").write_text(
    json.dumps(out, indent=1, ensure_ascii=False), encoding="utf-8")
raise_count = sum(1 for v in out.values() if v["footprints"] == "RAISE")
print("RAISE:", raise_count, "/", len(tiles))
for t, v in out.items():
    if v["footprints"] == "RAISE":
        print(" ", t, v["error"])
