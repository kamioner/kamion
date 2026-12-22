"""Weryfikacja przyczyny ValueError:invalid quantized footprint dla 20 kafli (tylko odczyt).

Dla kazdego (kafel, GUID budynku) odtwarza sciezke footprints.export() na geometrii
z BDOT10k (gpkg powiatow 2002/2005/2011) i pokazuje, ktory raise wyskoczyl.
Uruchomienie: wgpy.cmd artifacts/mistral-ktl-luki-s25/verify_ve.py
"""
import json
import re
import sys
from pathlib import Path

ROOT = Path.cwd()
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))
sys.path.insert(0, str(ROOT / "tools" / "worldgen" / "ktl"))
import pyogrio
from shapely.geometry import Polygon, box, shape
from shapely.geometry.polygon import orient

from ktl import grid
from ktl.footprints import _ring, _repair_snapped

hits = json.loads((ROOT / "artifacts/mistral-ktl-luki-s25/log_hits.json").read_text())
RAW = ROOT / "Data" / "raw" / "gugik"

# indeks gpkg po LOKALNYID -> (teryt, sciezka)
print("indeksowanie BDOT gpkg...", flush=True)
bdot = {}
for teryt in ("2002", "2005", "2011"):
    p = RAW / f"bdot10k-{teryt}" / "gpkg" / f"PL.PZGiK.335.BDOT10k.{teryt}__OT_BUBD_A.gpkg"
    if not p.is_file():
        print("brak", p, flush=True)
        continue
    import sqlite3
    con = sqlite3.connect(f"file:{p}?mode=ro", uri=True)
    try:
        rows = con.execute("SELECT LOKALNYID FROM PL_PZGiK_335_BDOT10k_OT_BUBD_A").fetchall()
    except Exception:
        tables = [r[0] for r in con.execute("SELECT name FROM sqlite_master WHERE type='table'").fetchall()]
        print(teryt, "tabele:", tables[:5], flush=True)
        rows = []
    con.close()
    print(teryt, len(rows), "budynkow", flush=True)

results = []
ve_pairs = []
for tile, hs in sorted(hits.items()):
    for kind, card, log, msg in hs:
        m = re.search(r"invalid quantized footprint \('([0-9A-Fa-f-]+)'", msg)
        if m:
            ve_pairs.append((tile, m.group(1), card, log))
print("par (kafel, GUID) z ValueError:", len(ve_pairs), flush=True)

for tile, guid, card, log in ve_pairs:
    bbox = grid.bbox_of(tile)
    sw = (int(round(bbox[0] * 25)), int(round(bbox[1] * 25)))
    found = None
    for teryt in ("2002", "2005", "2011"):
        p = RAW / f"bdot10k-{teryt}" / "gpkg" / f"PL.PZGiK.335.BDOT10k.{teryt}__OT_BUBD_A.gpkg"
        if not p.is_file():
            continue
        frame = pyogrio.read_dataframe(p, bbox=bbox, columns=["LOKALNYID"])
        hit = frame[frame["LOKALNYID"].astype(str) == guid]
        if len(hit):
            geom = hit.geometry.iloc[0]
            found = (teryt, geom)
            break
    if found is None:
        results.append((tile, guid, "NOT_FOUND", "", ""))
        continue
    teryt, geom = found
    try:
        poly = geom if geom.geom_type == "Polygon" else list(geom.geoms)[0]
        poly = orient(poly, sign=1)
        rings = [_ring(r, sw) for r in (poly.exterior, *poly.interiors)]
        collapsed = any(len(r) < 3 for r in rings)
        snapped = Polygon(rings[0], rings[1:])
        bad = (not snapped.is_valid or not snapped.exterior.is_ccw or any(r.is_ccw for r in snapped.interiors))
        repaired = None
        if bad:
            repaired = _repair_snapped(snapped, poly.area * 625, len(poly.interiors))
        outcome = ("collapsed ring" if collapsed else
                   ("invalid quantized footprint (repair None)" if repaired is None else "repaired OK"))
        results.append((tile, guid, teryt, f"area={poly.area:.3f} m2 perim={poly.exterior.length:.2f} m rings={[len(r) for r in rings]}", outcome))
    except Exception as exc:
        results.append((tile, guid, teryt, repr(exc), "EXC"))

for r in results:
    print(r)
out = ROOT / "artifacts/mistral-ktl-luki-s25/verify_ve.json"
out.write_text(json.dumps(results, indent=1, ensure_ascii=False, default=str), encoding="utf-8")
print("OK ->", out.name)
