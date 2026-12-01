"""Quick pixel proportions for Korycin ShiftN, Suchowola Arch, and LoD1/2 for Suprasl Trojcy/NMP/Palac."""
import zipfile
from pathlib import Path
from xml.etree.ElementTree import iterparse
import sys
import numpy as np
from PIL import Image
from shapely.geometry import Point

sys.path.insert(0, "tools/worldgen")
import buildings as B

OUT = Path(__file__).resolve().parent

# 1. Suchowola Arch height/span ratio from suc08_kosciol_suchowola.jpg
im_s = Image.open(OUT / "pool/suc08_kosciol_suchowola.jpg")
arr_s = np.array(im_s)
# White steel arch stands over the plaza; let's find white pixels in upper half (y < 420)
white = (arr_s[:, :, 0] > 210) & (arr_s[:, :, 1] > 210) & (arr_s[:, :, 2] > 210)
# Restrict to arch region x in [170, 740], y in [50, 500]
arch_mask = np.zeros_like(white)
arch_mask[50:500, 170:740] = white[50:500, 170:740]
ys, xs = np.where(arch_mask)
print(f"Suchowola arch pixels: x={xs.min()}..{xs.max()} (span={xs.max()-xs.min()}px), y_top={ys.min()} (with cross y_min), y_base~480")
# Also find yellow cross top in upper middle x in [520, 620], y in [30, 160]
yel = (arr_s[30:160, 520:620, 0] > 180) & (arr_s[30:160, 520:620, 1] > 150) & (arr_s[30:160, 520:620, 2] < 100)
yy, yx = np.where(yel)
if len(yy):
    print(f"Suchowola yellow cross: y={30+yy.min()}..{30+yy.max()}")

# 2. Korycin ShiftN exact features: in korc02 (960x644), find transept gable & tower cornice
im_k = Image.open(OUT / "pool/korc02_facade_shiftn.jpg")
ak = np.array(im_k).mean(axis=2)
# Ground wall top line around x=400..650 is around y=555..580; let's print vertical profile at x=340 (tower), x=480 (nave), x=635 (transept), x=720 (nave east)
for name, x1, x2 in [("tower", 320, 360), ("nave_w", 460, 520), ("transept", 620, 660)]:
    prof = ak[:, x1:x2].mean(axis=1)
    bright = np.where(prof > 25)[0]
    print(f"Korycin {name} bright y range: {bright.min()}..{bright.max()}")

# 3. LoD1 & LoD2 for Suprasl Trojcy (789549, 602140), NMP (789488, 602295), Palac Buchholtza (789882, 602335)
pts = {
    "trojcy": Point(789549.3, 602140.2),
    "nmp": Point(789488.4, 602295.0),
    "palac": Point(789882.2, 602335.4),
}
bbox = (789400, 602050, 790000, 602450)
RAW = Path("Data/raw/gugik")
for tag, zp, lvl in [("lod1", RAW / "lod1-2024-2002/2002_lod1_2024.zip", 1), ("lod2", RAW / "lod2-2017-2002/2002_lod2_gml.zip", 2)]:
    if not zp.exists():
        zp = list(zp.parent.glob("*.zip"))[0]
    with zipfile.ZipFile(zp) as zf:
        for name in zf.namelist():
            if not name.lower().endswith(".gml"):
                continue
            with zf.open(name) as f:
                if not B._envelope_hits(f.read(6000), bbox):
                    continue
            with zf.open(name) as f:
                for _, el in iterparse(f, events=("end",)):
                    if el.tag != f"{B.BLDG}Building":
                        continue
                    rec = B._building_record(el, lvl)
                    if rec and rec["footprint"] is not None:
                        for pname, pt in pts.items():
                            if rec["footprint"].buffer(5).contains(pt):
                                print(f"Suprasl {pname} {tag.upper()}: id={rec['id']} z={rec['zmin']:.2f}..{rec['zmax']:.2f} h={rec['zmax']-rec['zmin']:.2f}m area={rec['footprint'].area:.1f}")
                    el.clear()
