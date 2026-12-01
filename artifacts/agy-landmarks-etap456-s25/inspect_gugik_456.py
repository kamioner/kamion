"""Inspect BDOT10k, LoD1/LoD2, NMT, and Ortofoto for candidate landmarks of stages 4-6."""
import json
import sys
import time
import zipfile
from contextlib import ExitStack
from pathlib import Path
from xml.etree.ElementTree import iterparse

import numpy as np
import pyogrio
import rasterio
from PIL import Image, ImageDraw
from rasterio.enums import Resampling
from rasterio.merge import merge
from rasterio.vrt import WarpedVRT
from shapely.geometry import Polygon, box

sys.path.insert(0, "tools/worldgen")
import buildings as B

t0 = time.time()
OUT = Path(__file__).resolve().parent
REF_DIR = OUT / "ref"
REF_DIR.mkdir(parents=True, exist_ok=True)
RAW = Path("Data/raw/gugik")

ALL_TARGETS = {
    "suprasl_monaster": {
        "center": (789485.0, 602745.0), "radius": 200.0, "powiat": ["2002"],
        "ortho_dirs": ["gugik-orto-2024-rgb-0p25-d67-etap4"],
        "nmt_dirs": ["gugik-nmt-2025-d67-etap4"],
        "ortho_half_m": 160.0, "zoom_half_m": 80.0,
        "axis_pt": (789460.0, 602725.0),
    },
    "suprasl_most": {
        "center": (789494.0, 603201.0), "radius": 180.0, "powiat": ["2002"],
        "ortho_dirs": ["gugik-orto-2024-rgb-0p25-d67-etap4"],
        "nmt_dirs": ["gugik-nmt-2025-d67-etap4"],
        "ortho_half_m": 140.0, "zoom_half_m": 60.0,
        "axis_pt": (789494.0, 603201.0),
    },
    "suprasl_wiadukt": {
        "center": (786936.0, 600743.0), "radius": 380.0, "powiat": ["2002"],
        "ortho_dirs": ["gugik-orto-2024-rgb-0p25-d67-etap4"],
        "nmt_dirs": ["gugik-nmt-2025-d67-etap4"],
        "ortho_half_m": 240.0, "zoom_half_m": 80.0,
        "axis_pt": (786936.0, 600743.0),
    },
    "korycin_kosciol": {
        "center": (771948.0, 627350.0), "radius": 180.0, "powiat": ["2011"],
        "ortho_dirs": ["gugik-orto-2025-rgb-0p25-d67-etap5", "gugik-orto-2024-rgb-0p25-d67-etap5"],
        "nmt_dirs": ["gugik-nmt-2025-d67-etap5"],
        "ortho_half_m": 130.0, "zoom_half_m": 65.0,
        "axis_pt": (771975.0, 627345.0),
    },
    "korycin_rynek": {
        "center": (771565.0, 627745.0), "radius": 240.0, "powiat": ["2011"],
        "ortho_dirs": ["gugik-orto-2025-rgb-0p25-d67-etap5", "gugik-orto-2024-rgb-0p25-d67-etap5"],
        "nmt_dirs": ["gugik-nmt-2025-d67-etap5"],
        "ortho_half_m": 180.0, "zoom_half_m": 75.0,
        "axis_pt": (771745.0, 627760.0),
    },
    "goniadz_kosciol": {
        "center": (747739.0, 631109.0), "radius": 240.0, "powiat": ["2008"],
        "ortho_dirs": ["gugik-orto-2025-rgb-0p25-d67-etap6", "gugik-orto-2024-rgb-0p25-d67-etap6"],
        "nmt_dirs": ["gugik-nmt-2025-d67-etap6", "gugik-nmt-2024-d67-etap6"],
        "ortho_half_m": 260.0, "zoom_half_m": 70.0,
        "axis_pt": (747950.0, 630630.0),
    },
    "suchowola_centrum": {
        "center": (771755.0, 642640.0), "radius": 240.0, "powiat": ["2011"],
        "ortho_dirs": ["gugik-orto-2025-rgb-0p25-d67-etap6", "gugik-orto-2024-rgb-0p25-d67-etap6"],
        "nmt_dirs": ["gugik-nmt-2025-d67-etap6", "gugik-nmt-2024-d67-etap6"],
        "ortho_half_m": 180.0, "zoom_half_m": 75.0,
        "axis_pt": (772773.0, 642498.0),
    },
}

WANT_LAYERS = ("BUBD_A", "BUIN_L", "SKJZ_L", "SKDR_L", "PTWP_A", "PTPL_A", "OIMK_A", "OIKM_P")

sel = sys.argv[1:] if len(sys.argv) > 1 else list(ALL_TARGETS.keys())
TARGETS = {k: ALL_TARGETS[k] for k in sel}
print(f"Selected targets: {list(TARGETS.keys())}", flush=True)

print("=== BDOT10k ===", flush=True)
for k, cfg in TARGETS.items():
    cx, cy = cfg["center"]
    r = cfg["radius"]
    bbox = (cx - r, cy - r, cx + r, cy + r)
    bdot_out = {}
    for pw in cfg["powiat"]:
        gpkg_dir = RAW / f"bdot10k-{pw}"
        sources = []
        zp = gpkg_dir / f"{pw}_GPKG.zip"
        gpkg_files = list((gpkg_dir / "gpkg").glob("*.gpkg")) if (gpkg_dir / "gpkg").exists() else []
        seen_stems = set()
        for gf in gpkg_files:
            if any(w in gf.name for w in WANT_LAYERS):
                sources.append((gf.stem, str(gf)))
                seen_stems.add(gf.stem)
        if zp.exists():
            with zipfile.ZipFile(zp) as zf:
                for name in zf.namelist():
                    if name.endswith(".gpkg") and any(w in name for w in WANT_LAYERS):
                        st = Path(name).stem
                        if st not in seen_stems:
                            sources.append((st, f"/vsizip/{zp.as_posix()}/{name}"))
                            seen_stems.add(st)
        for stem, uri in sources:
            try:
                lyrs = [row[0] for row in pyogrio.list_layers(uri)]
                for lyr in lyrs:
                    df = pyogrio.read_dataframe(uri, layer=lyr, bbox=bbox)
                    if len(df) == 0:
                        continue
                    items = []
                    for _, row in df.iterrows():
                        geom = row.geometry
                        props = {col: (str(row[col]) if row[col] is not None else None) for col in df.columns if col != "geometry"}
                        rec = {"props": props, "geom_type": geom.geom_type}
                        if geom.geom_type in ("Polygon", "MultiPolygon"):
                            rec["area_m2"] = round(geom.area, 2)
                            mrr = geom.minimum_rotated_rectangle
                            mc = list(mrr.exterior.coords)
                            if len(mc) >= 4:
                                s1 = ((mc[1][0]-mc[0][0])**2 + (mc[1][1]-mc[0][1])**2)**0.5
                                s2 = ((mc[2][0]-mc[1][0])**2 + (mc[2][1]-mc[1][1])**2)**0.5
                                rec["mrr_dims_m"] = [round(max(s1, s2), 2), round(min(s1, s2), 2)]
                            rec["centroid_en"] = [round(geom.centroid.x, 2), round(geom.centroid.y, 2)]
                        elif geom.geom_type in ("LineString", "MultiLineString"):
                            rec["length_m"] = round(geom.length, 2)
                            rec["bounds_en"] = [round(v, 2) for v in geom.bounds]
                            if geom.geom_type == "LineString":
                                rec["start_en"] = [round(geom.coords[0][0], 2), round(geom.coords[0][1], 2)]
                                rec["end_en"] = [round(geom.coords[-1][0], 2), round(geom.coords[-1][1], 2)]
                        else:
                            rec["coords_en"] = [round(geom.x, 2), round(geom.y, 2)]
                        items.append(rec)
                    bdot_out[f"{pw}:{lyr}"] = items
            except Exception as e:
                print(f"  WARN {uri}: {e}", flush=True)
    (OUT / f"bdot_{k}.json").write_text(json.dumps(bdot_out, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"[{k}] BDOT hits: { {lyr: len(v) for lyr, v in bdot_out.items()} }", flush=True)

print("\n=== GUGiK LoD1 & LoD2 ===", flush=True)
for k, cfg in TARGETS.items():
    cx, cy = cfg["center"]
    r = cfg["radius"]
    bbox = (cx - r, cy - r, cx + r, cy + r)
    tile = box(*bbox)
    lod_out = {"lod1": [], "lod2": []}
    for pw in cfg["powiat"]:
        z1 = RAW / f"lod1-2024-{pw}/{pw}_lod1_2024.zip"
        if not z1.exists():
            cands = list((RAW / f"lod1-2024-{pw}").glob("*.zip"))
            z1 = cands[0] if cands else None
        if z1 and z1.exists():
            with zipfile.ZipFile(z1) as zf:
                for name in zf.namelist():
                    if not name.lower().endswith(".gml"):
                        continue
                    with zf.open(name) as f:
                        head = f.read(6000)
                    if not B._envelope_hits(head, bbox):
                        continue
                    with zf.open(name) as f:
                        for _, el in iterparse(f, events=("end",)):
                            if el.tag != f"{B.BLDG}Building":
                                continue
                            rec = B._building_record(el, 1)
                            if rec and rec["footprint"] is not None and rec["footprint"].intersects(tile):
                                lod_out["lod1"].append({
                                    "id": rec["id"], "file": name,
                                    "zmin": round(rec["zmin"], 2), "zmax": round(rec["zmax"], 2),
                                    "height_m": round(rec["zmax"] - rec["zmin"], 2),
                                    "area_m2": round(rec["footprint"].area, 2),
                                    "centroid_en": [round(rec["footprint"].centroid.x, 2), round(rec["footprint"].centroid.y, 2)],
                                })
                            el.clear()
        z2 = RAW / f"lod2-2017-{pw}/{pw}_lod2_gml.zip"
        if not z2.exists():
            cands = list((RAW / f"lod2-2017-{pw}").glob("*.zip"))
            z2 = cands[0] if cands else None
        if z2 and z2.exists():
            with zipfile.ZipFile(z2) as zf:
                for name in zf.namelist():
                    if not name.lower().endswith(".gml"):
                        continue
                    with zf.open(name) as f:
                        head = f.read(6000)
                    if not B._envelope_hits(head, bbox):
                        continue
                    with zf.open(name) as f:
                        for _, el in iterparse(f, events=("end",)):
                            if el.tag != f"{B.BLDG}Building":
                                continue
                            rec = B._building_record(el, 2)
                            if rec and rec["footprint"] is not None and rec["footprint"].intersects(tile):
                                zmin = rec["zmin"]
                                roofs = []
                                for rs in el.iter(f"{B.BLDG}RoofSurface"):
                                    for ring in B._rings(rs):
                                        zs = [p[2] - zmin for p in ring]
                                        poly = Polygon([p[:2] for p in ring])
                                        roofs.append({
                                            "z_rel_min": round(min(zs), 2),
                                            "z_rel_max": round(max(zs), 2),
                                            "z_abs_max": round(max(p[2] for p in ring), 2),
                                            "area_m2": round(poly.area, 2),
                                            "centroid_en": [round(poly.centroid.x, 2), round(poly.centroid.y, 2)],
                                        })
                                lod_out["lod2"].append({
                                    "id": rec["id"], "file": name,
                                    "zmin": round(zmin, 2), "zmax": round(rec["zmax"], 2),
                                    "height_m": round(rec["zmax"] - zmin, 2),
                                    "roof_type": rec["roof_type"],
                                    "area_m2": round(rec["footprint"].area, 2),
                                    "centroid_en": [round(rec["footprint"].centroid.x, 2), round(rec["footprint"].centroid.y, 2)],
                                    "n_roofs": len(roofs),
                                    "roof_z_rel_max_list": sorted([r["z_rel_max"] for r in roofs], reverse=True)[:10],
                                })
                            el.clear()
    (OUT / f"lod_{k}.json").write_text(json.dumps(lod_out, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"[{k}] LoD1={len(lod_out['lod1'])}, LoD2={len(lod_out['lod2'])}", flush=True)

print("\n=== Ortofoto & NMT ===", flush=True)
for k, cfg in TARGETS.items():
    cx, cy = cfg["center"]
    rasters = []
    for od in cfg["ortho_dirs"]:
        d = RAW / od
        if d.exists():
            rasters.extend(sorted(d.glob("*.tif")) + sorted(d.glob("*.jp2")))
    for tag, half in (("wide", cfg["ortho_half_m"]), ("zoom", cfg["zoom_half_m"])):
        bounds = (cx - half, cy - half, cx + half, cy + half)
        with ExitStack() as stack:
            overlaps = []
            for rp in rasters:
                src = stack.enter_context(rasterio.open(rp))
                grid = src if (src.crs and src.crs.to_epsg() == 2180) else stack.enter_context(WarpedVRT(src, crs="EPSG:2180", nodata=0))
                if grid.bounds.left < bounds[2] and grid.bounds.right > bounds[0] and grid.bounds.bottom < bounds[3] and grid.bounds.top > bounds[1]:
                    overlaps.append((rp, grid))
            if overlaps:
                res = (2 * half) / 960.0
                rgb, _ = merge([g for _, g in overlaps], bounds=bounds, res=res, indexes=[1, 2, 3], resampling=Resampling.bilinear, masked=True)
                arr = rgb.filled(0).transpose(1, 2, 0).astype(np.uint8)
                img = Image.fromarray(arr)
                draw = ImageDraw.Draw(img)
                px_per_m = 960.0 / (2 * half)
                bar_m = 20 if half <= 80 else 50
                bar_px = int(round(bar_m * px_per_m))
                draw.rectangle((20, img.height - 34, 20 + bar_px, img.height - 26), fill=(255, 255, 255), outline=(0, 0, 0))
                draw.text((20, img.height - 50), f"{bar_m} m | {k} ({tag}) | GUGiK Orto", fill=(255, 255, 0))
                out_name = f"ortho_{k}.jpg" if tag == "wide" else f"ortho_{k}_zoom.jpg"
                out_jpg = REF_DIR / out_name
                img.save(out_jpg, quality=92)
                print(f"[{k}] {out_name} from {[p.name for p, _ in overlaps]}", flush=True)
            else:
                print(f"[{k}] No ortho for {tag}!", flush=True)

    # NMT center & axis_pt
    nmt_files = []
    for nd in cfg["nmt_dirs"]:
        d = RAW / nd
        if d.exists():
            nmt_files.extend(sorted(d.glob("*.asc")))
    half = cfg["ortho_half_m"]
    bounds = (cx - half, cy - half, cx + half, cy + half)
    with ExitStack() as stack:
        nmt_overlaps = []
        for np_path in nmt_files:
            src = stack.enter_context(rasterio.open(np_path))
            if src.bounds.left < bounds[2] and src.bounds.right > bounds[0] and src.bounds.bottom < bounds[3] and src.bounds.top > bounds[1]:
                nmt_overlaps.append((np_path, src))
        if nmt_overlaps:
            z_arr, _ = merge([g for _, g in nmt_overlaps], bounds=bounds, res=1.0, resampling=Resampling.bilinear, masked=True)
            valid = z_arr[0].compressed()
            # Sample center & axis_pt
            z_center = None
            z_axis = None
            for _, src in nmt_overlaps:
                if src.bounds.left <= cx <= src.bounds.right and src.bounds.bottom <= cy <= src.bounds.top:
                    z_center = float(list(src.sample([(cx, cy)]))[0][0])
                ax, ay = cfg["axis_pt"]
                if src.bounds.left <= ax <= src.bounds.right and src.bounds.bottom <= ay <= src.bounds.top:
                    z_axis = float(list(src.sample([(ax, ay)]))[0][0])
            print(f"[{k}] NMT {[p.name for p, _ in nmt_overlaps]}: min={valid.min():.2f} med={np.median(valid):.2f} max={valid.max():.2f} | z_center={z_center} z_axis={z_axis}", flush=True)
        else:
            print(f"[{k}] No overlapping NMT!", flush=True)

print(f"Total elapsed: {time.time() - t0:.2f}s", flush=True)
