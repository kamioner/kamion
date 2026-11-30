"""Sprawdzenie zasięgu BDOT10k i faktycznych modeli LoD2 w kaflach audytu."""
import csv
import json
from pathlib import Path
import sys
from zipfile import ZipFile

import pyogrio
from shapely.geometry import LineString, box
from shapely.ops import unary_union

sys.path.insert(0, str(Path("tools/worldgen").resolve()))
from buildings import parse_citygml_zip

OUT = Path(__file__).resolve().parent
RAW = Path("Data/raw/gugik").resolve()
audit = json.loads((OUT / "pomiary.json").read_text(encoding="utf-8"))
routes = {}
with (OUT / "odcinki.csv").open(encoding="utf-8-sig") as f:
    for row in csv.DictReader(f):
        path = routes.setdefault(row["trasa"], [(float(row["E_od"]), float(row["N_od"]))])
        path.append((float(row["E_do"]), float(row["N_do"])))
tiles = {}
for name, r in audit["routes"].items():
    for i, j, *_ in r["new_tiles"]:
        x, y = 776971 + i*2048, 595199 + j*2048
        tiles[(i,j)] = box(x,y,x+2048,y+2048)
window = unary_union(list(tiles.values()) + [LineString(coords) for coords in routes.values()]).bounds
counties = {}
footprints = {}
lod = {}
for county in ("2002", "2008"):
    root = RAW / f"bdot10k-{county}"
    archive = root / f"{county}_GPKG.zip"
    with ZipFile(archive) as zf:
        layer = next(n for n in zf.namelist() if n.endswith("OT_ADJA_A.gpkg"))
    # Read the archive directly with GDAL. No extraction to Data/raw.
    admin = pyogrio.read_dataframe(f"/vsizip/{archive.as_posix()}/{layer}")
    print(county, admin.columns.to_list(), admin.shape, flush=True)
    fields = [c for c in admin.columns if any(s in c.lower() for s in ("rodz", "teryt", "nazw"))]
    print(admin[fields].drop_duplicates().head(18).to_string(index=False),flush=True)
    if admin.crs.to_epsg() != 2180:
        admin = admin.to_crs(2180)
    counties[county] = unary_union(admin.geometry)
    bld_path = next(root.rglob("*OT_BUBD_A.gpkg"))
    footprints[county] = pyogrio.read_dataframe(bld_path, bbox=window, columns=[])
    lod[county] = parse_citygml_zip(RAW / f"lod2-2017-{county}" / f"{county}_lod2_gml.zip", window, 2)
    print(county, "LoD2", len(lod[county]), flush=True)
covered = unary_union(list(counties.values()))
stats = {}
for ij, tile in tiles.items():
    stats[str(ij)] = {
        "bdot_pct": {c: round(p.intersection(tile).area / tile.area *100,2) for c,p in counties.items()},
        "budynki_bdot": {c: int(g.geometry.intersects(tile).sum()) for c,g in footprints.items()},
        "modele_LoD2": {c: sum(rec["footprint"].intersects(tile) for rec in records.values()) for c,records in lod.items()},
    }
route_stats = {}
for name, coords in routes.items():
    route = LineString(coords)
    route_stats[name] = {
        "km_poza_lokalnym_BDOT": round(route.difference(covered).length/1000,3),
        "km_w_obszarze_BDOT": {c:round(route.intersection(p).length/1000,3) for c,p in counties.items()},
        "modele_LoD2_do_150m": {c: sum(rec["footprint"].distance(route) <= 150 for rec in records.values()) for c,records in lod.items()},
    }
(OUT/"bdot-lod2.json").write_text(json.dumps({"tiles":stats,"routes":route_stats},ensure_ascii=False,indent=2),encoding="utf-8")
