"""Measure exact NMPT/NMT elevations at landmarks and road axis points, plus LoD2/image proportions."""
import json
from pathlib import Path
import numpy as np
import rasterio
from PIL import Image

OUT = Path(__file__).resolve().parent
RAW = Path("Data/raw/gugik")

# 1. Sample exact NMT and NMPT at key points
def sample_rasters(dirs, ext, pts):
    res = {}
    files = []
    for d in dirs:
        p = RAW / d
        if p.exists():
            files.extend(sorted(p.glob(f"*{ext}")))
    for label, (x, y) in pts.items():
        vals = []
        for fp in files:
            with rasterio.open(fp) as ds:
                if ds.bounds.left <= x <= ds.bounds.right and ds.bounds.bottom <= y <= ds.bounds.top:
                    v = float(list(ds.sample([(x, y)]))[0][0])
                    if v > -1000:
                        vals.append((fp.name, round(v, 2)))
        res[label] = vals
    return res

def max_in_box(dirs, ext, cx, cy, half=28):
    files = []
    for d in dirs:
        p = RAW / d
        if p.exists():
            files.extend(sorted(p.glob(f"*{ext}")))
    for fp in files:
        with rasterio.open(fp) as ds:
            if ds.bounds.left <= cx <= ds.bounds.right and ds.bounds.bottom <= cy <= ds.bounds.top:
                w = rasterio.windows.from_bounds(cx - half, cy - half, cx + half, cy + half, ds.transform)
                arr = ds.read(1, window=w)
                v = arr[arr > -1000]
                if len(v):
                    return fp.name, round(float(v.min()), 2), round(float(v.max()), 2)
    return None

# Sample NMT along road axes vs landmarks
nmt_pts_4 = {
    "monaster_cerkiew": (789484.7, 602745.5),
    "monaster_dw676_rondo": (789425.0, 602605.0),
    "monaster_dw676_wjazd": (789412.0, 602735.0),
    "most_suprasl_koryto": (789494.0, 603201.0),
    "most_suprasl_dojazd_S": (789440.0, 603125.0),
    "most_suprasl_dojazd_N": (789550.0, 603275.0),
    "trojcy_suprasl": (789549.3, 602140.2),
    "palac_buchholtza": (789882.2, 602335.4),
}
print("NMT Etap 4:", sample_rasters(["gugik-nmt-2025-d67-etap4"], ".asc", nmt_pts_4))

nmt_pts_5 = {
    "korycin_kosciol": (771947.7, 627350.1),
    "korycin_dzwonnica": (771899.9, 627363.3),
    "korycin_dk8_przy_kosciele": (771880.0, 627360.0),
    "korycin_rynek": (771569.7, 627725.4),
    "korycin_dk8_przy_rynku": (771745.0, 627760.0),
}
print("NMT Etap 5:", sample_rasters(["gugik-nmt-2025-d67-etap5"], ".asc", nmt_pts_5))

nmt_pts_6 = {
    "goniadz_kosciol": (747739.1, 631108.9),
    "goniadz_dw670_poludnie": (747890.0, 630605.0),
    "goniadz_dw670_zachod": (747300.0, 630800.0),
    "suchowola_luk": (771757.5, 642614.6),
    "suchowola_kosciol": (771750.5, 642692.5),
    "suchowola_dk8_wschod": (772773.2, 642498.3),
    "suchowola_dw670_polnoc": (772111.2, 644597.1),
}
print("NMT Etap 6:", sample_rasters(["gugik-nmt-2025-d67-etap6", "gugik-nmt-2024-d67-etap6"], ".asc", nmt_pts_6))

print("NMPT Goniadz kosciol:", max_in_box(["gugik-nmpt-2025-d67-etap6"], ".asc", 747739.1, 631108.9, half=25))
print("NMPT Suchowola kosciol:", max_in_box(["gugik-nmpt-2025-d67-etap6"], ".asc", 771750.5, 642692.5, half=28))
print("NMPT Suchowola luk:", max_in_box(["gugik-nmpt-2025-d67-etap6"], ".asc", 771757.5, 642614.6, half=24))

# Check pixel proportions of Korycin ShiftN image (korc02_facade_shiftn.jpg)
im = Image.open(OUT / "pool/korc02_facade_shiftn.jpg")
arr = np.array(im)
print(f"korc02_facade_shiftn size: {im.size}")
# Measure bright yellow/white illuminated church silhouette vs black night sky along vertical bands
gray = arr.mean(axis=2)
# Ground wall top is near bottom; spire column is around x in [290, 390], nave is x in [400, 620]
spire_col = gray[:, 310:370].max(axis=1)
nave_col = gray[:, 430:560].max(axis=1)
# Find top bright pixel (threshold > 35)
y_spire_top = int(np.where(spire_col > 35)[0][0])
# Transept gable & nave ridge around x=600..660
transept_col = gray[:, 600:670].max(axis=1)
y_transept_top = int(np.where(transept_col > 35)[0][0])
# Nave wall top/eave brightness edge around x=430..560
y_nave_eave = int(np.where(nave_col > 40)[0][0])
# Ground base around y=565..575 (top of illuminated churchyard wall)
print(f"Korycin ShiftN pixel Y (from top=0, H={im.height}): spire_top={y_spire_top}, transept_top={y_transept_top}, nave_top={y_nave_eave}")
# Note: we'll also inspect exact coordinates visually if needed; ground level at base of church wall is ~y=568..585
for y_base in (568, 575, 582):
    # LoD2 nave ridge = 18.13 m (or eave ~13.16 m); transept gable top ~18-20 m
    ratio = (y_base - y_spire_top) / max(1, (y_base - y_nave_eave))
    print(f"  if y_base={y_base}: spire/nave_eave_ratio={ratio:.2f} -> at 13.16m eave: {13.16*ratio:.1f}m | at 18.13m ridge: {18.13*(y_base-y_spire_top)/max(1,(y_base-y_transept_top)):.1f}m")
