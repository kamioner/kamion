"""Pelna replikacja footprints.export() per kafel (tylko odczyt) — ktory budynek i jaki raise."""
import json
import re
import sys
from pathlib import Path

ROOT = Path.cwd()
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))
sys.path.insert(0, str(ROOT / "tools" / "worldgen" / "ktl"))
import pyogrio
from shapely.geometry import mapping, shape

from ktl import grid
from ktl import footprints

RAW = ROOT / "Data" / "raw" / "gugik"

def bdot_path(teryt):
    p = RAW / f"bdot10k-{teryt}" / "gpkg" / f"PL.PZGiK.335.BDOT10k.{teryt}__OT_BUBD_A.gpkg"
    return p if p.is_file() else None

hits = json.loads((ROOT / "artifacts/mistral-ktl-luki-s25/log_hits.json").read_text())
ve_tiles = sorted({t for t, hs in hits.items() if any("invalid quantized footprint" in h[3] for h in hs)})
print("kafle VE:", ve_tiles, flush=True)

out = {}
for tile in ve_tiles:
    bbox = grid.bbox_of(tile)
    counties = []
    for teryt in ("2002", "2005", "2011"):
        if bdot_path(teryt):
            counties.append(teryt)
    frames = [pyogrio.read_dataframe(bdot_path(c), bbox=bbox) for c in counties]
    rows, seen = [], set()
    for frame in frames:
        for rec in frame.itertuples(index=False):
            ident = str(getattr(rec, "LOKALNYID"))
            if ident in seen:
                continue
            seen.add(ident)
            geom = rec.geometry
            if geom is None or geom.is_empty:
                continue
            rows.append((ident, rec, geom))
    features = [{"id": ident, "properties": {"footprint_source": "bdot10k"},
                 "geometry": mapping(geom)} for ident, rec, geom in sorted(rows)]
    try:
        raw, audit = footprints.export(features, bbox, 10000)
        out[tile] = {"result": "OK", "buildings": len(audit), "bytes": len(raw)}
        print(tile, "OK buildings:", len(audit), flush=True)
    except ValueError as exc:
        out[tile] = {"result": "RAISE", "error": str(exc)}
        print(tile, "RAISE:", exc, flush=True)

(ROOT / "artifacts/mistral-ktl-luki-s25/verify_ve2.json").write_text(
    json.dumps(out, indent=1, ensure_ascii=False), encoding="utf-8")
print("OK")
