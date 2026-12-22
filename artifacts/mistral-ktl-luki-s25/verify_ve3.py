"""Czy pozostale 80 luk nadal padaja w footprints.export? (tylko odczyt, kilka kafli probki)."""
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

tiles = sys.argv[1:]
for tile in tiles:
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
        print(tile, "OK buildings:", len(audit), flush=True)
    except ValueError as exc:
        print(tile, "RAISE:", exc, flush=True)
