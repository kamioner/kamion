"""Summarize OSM, BDOT10k, LoD1/2, and Etap 6 NMPT heights for candidate landmarks."""
import json
from pathlib import Path
import numpy as np
import rasterio
from shapely.geometry import Point

OUT = Path(__file__).resolve().parent

TARGETS = [
    ("suprasl_monaster", (789485.0, 602745.0)),
    ("suprasl_most", (789494.0, 603201.0)),
    ("suprasl_wiadukt", (786936.0, 600743.0)),
    ("korycin_kosciol", (771948.0, 627350.0)),
    ("korycin_rynek", (771565.0, 627745.0)),
    ("goniadz_kosciol", (747739.0, 631109.0)),
    ("suchowola_centrum", (771755.0, 642640.0)),
]

for k, (cx, cy) in TARGETS:
    print(f"\n==================== {k} ====================")
    osm = json.loads((OUT / f"osm_{k}.json").read_text("utf8"))
    for n in osm["nodes"]:
        t = n["tags"]
        if any(x in t for x in ("historic", "tourism", "amenity", "man_made", "place", "heritage")):
            print(f"  OSM NODE {n['id']} ({n['E']}, {n['N']}) d={n['dist_axis_m']}m km={n['km_axis']} {t}")
    for w in osm["ways"]:
        t = w["tags"]
        if any(x in t for x in ("bridge", "man_made", "amenity", "historic", "heritage", "tourism", "place", "waterway", "leisure")):
            dims = f"mrr={w.get('mrr_dims_m')} area={w.get('area_m2')}" if w["type"] == "polygon" else f"len={w['length_m']}m"
            print(f"  OSM WAY  {w['id']} ({w['type']} {dims}) d={w['dist_axis_m']}m km={w['km_axis']} {t}")

    bdot = json.loads((OUT / f"bdot_{k}.json").read_text("utf8"))
    for lyr, items in bdot.items():
        if "BUBD_A" in lyr:
            # Sort by distance to center or area
            c = Point(cx, cy)
            scored = []
            for it in items:
                px, py = it["centroid_en"]
                d = ((px - cx) ** 2 + (py - cy) ** 2) ** 0.5
                p = it["props"]
                fn = p.get("FUNKCJAOGOLNABUDYNKU") or p.get("FUNKCJASZCZEGOLOWABUDYNKU") or p.get("RODZAJ") or ""
                if d < 140 or it["area_m2"] > 200 or "sakral" in str(fn).lower() or "kosc" in str(fn).lower() or "klaszt" in str(fn).lower() or "admin" in str(fn).lower():
                    scored.append((d, it))
            scored.sort(key=lambda x: x[0])
            for d, it in scored[:12]:
                p = it["props"]
                print(f"  BDOT {lyr} d={d:.1f}m id={p.get('LOKALNYID')} fn={p.get('FUNKCJAOGOLNABUDYNKU')}/{p.get('FUNKCJASZCZEGOLOWABUDYNKU')} lvl={p.get('LICZBAKONDYGNACJI')} area={it['area_m2']} mrr={it.get('mrr_dims_m')} cen={it['centroid_en']}")
        elif "BUIN_L" in lyr or "PTPL_A" in lyr or "PTWP_A" in lyr or "OIKM_P" in lyr:
            for it in items[:8]:
                p = it["props"]
                print(f"  BDOT {lyr} id={p.get('LOKALNYID')} len={it.get('length_m')} area={it.get('area_m2')} mrr={it.get('mrr_dims_m')} props={ {kk: vv for kk, vv in p.items() if vv and kk in ('RODZAJ','KONSTRUKCJA','SZEROKOSC','NOSNOSC','NAZWATYP','FUNKCJA','NAWIERZCHNIA')} }")
        elif "SKJZ_L" in lyr:
            seen_w = []
            for it in items:
                p = it["props"]
                if p.get("NUMERDROGI") or (it.get("length_m", 0) > 40):
                    seen_w.append((p.get("NUMERDROGI"), p.get("KLASADROGI"), p.get("MATERIALNAWIERZCHNI"), p.get("SZEROKOSCNAWIERZCHNI"), it.get("length_m")))
            if seen_w:
                print(f"  BDOT {lyr} sample: {seen_w[:6]}")

    lod = json.loads((OUT / f"lod_{k}.json").read_text("utf8"))
    for lvl in ("lod1", "lod2"):
        scored = []
        for it in lod[lvl]:
            px, py = it["centroid_en"]
            d = ((px - cx) ** 2 + (py - cy) ** 2) ** 0.5
            if d < 120 or it["area_m2"] > 350:
                scored.append((d, it))
        scored.sort(key=lambda x: x[0])
        for d, it in scored[:10]:
            extra = f"roof={it.get('roof_type')} top_roofs={it.get('roof_z_rel_max_list')}" if lvl == "lod2" else ""
            print(f"  {lvl.upper()} d={d:.1f}m id={it['id']} z={it['zmin']}..{it['zmax']} h={it['height_m']}m area={it['area_m2']} cen={it['centroid_en']} {extra}")

# Check NMPT for Etap 6 if available
print("\n=== Etap 6 NMPT check ===")
for nmpt_dir in sorted(Path("Data/raw/gugik").glob("gugik-nmpt-*etap6*")):
    files = list(nmpt_dir.glob("*"))
    print(f"Dir {nmpt_dir.name}: {[f.name for f in files[:6]]} (total {len(files)})")
    for fp in files:
        if fp.suffix.lower() in (".asc", ".tif"):
            with rasterio.open(fp) as ds:
                for k, (cx, cy) in TARGETS[-2:]:
                    if ds.bounds.left <= cx <= ds.bounds.right and ds.bounds.bottom <= cy <= ds.bounds.top:
                        arr = ds.read(1, window=rasterio.windows.from_bounds(cx - 45, cy - 45, cx + 45, cy + 45, ds.transform))
                        v = arr[arr > -1000]
                        if len(v):
                            print(f"  NMPT {fp.name} around {k}: min={v.min():.2f} max={v.max():.2f}")
