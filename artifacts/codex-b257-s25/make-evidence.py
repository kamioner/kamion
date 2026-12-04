"""Reproduce the B-257 mask comparison without building a world tile."""

import hashlib
import json
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory
from types import ModuleType, SimpleNamespace
from unittest.mock import patch

import numpy as np
from PIL import Image, ImageDraw, ImageFont
import shapely
import yaml

OUTPUT = Path(__file__).resolve().parent
ROOT = OUTPUT.parents[1]
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))
from roads import pipeline, profile
from streetscape import forest_chm

BASE = "18edbd96a"
REGION = "bialystok-dojlidy"
SYNTHETIC = "proba"
ORIGIN = (780000, 590000)
SYNTHETIC_BBOX = (780000, 590000, 780240, 590112)


def baseline():
    path = forest_chm.__file__
    old = ModuleType("baseline_forest_chm")
    old.__file__ = path
    revision = BASE + ":tools/worldgen/streetscape/forest_chm.py"
    exec(compile(subprocess.check_output(["git", "show", revision], cwd=ROOT), path, "exec"), old.__dict__)
    return old


def synthetic_products(old):
    stand = {"kind": "tree_stand", "polygons_en": [[[164, 44], [184, 44], [184, 64], [164, 64]]]}
    ring = [[780044, 590044], [780064, 590044], [780064, 590064], [780044, 590064]]
    feature = {"geometry": {"type": "Polygon", "coordinates": [ring]}}
    with TemporaryDirectory(prefix="b257-") as directory:
        scratch = Path(directory)
        regions = scratch / "Data" / "Regions"
        rdir = regions / SYNTHETIC
        source = rdir / "generated" / "streetscape_sources.json"
        source.parent.mkdir(parents=True)
        cache = scratch / "Data" / "raw" / "gugik" / f"gugik-nmpt-wcs-{SYNTHETIC}" / "dsm_1m.npz"
        cache.parent.mkdir(parents=True)
        np.savez_compressed(cache, dsm=np.full((112, 240), 112.0), sha256=[], fetched="synthetic")
        ground = SimpleNamespace(z=np.full((113, 241), 100.0))
        bb = dict(zip(("xmin", "ymin", "xmax", "ymax"), SYNTHETIC_BBOX))
        (rdir / "region.yaml").write_text(yaml.safe_dump({"bbox": bb, "origin": dict(zip(("x", "y"), ORIGIN))}))
        (rdir / "overrides.yaml").write_text(yaml.safe_dump({"overrides": [stand]}))
        (rdir / "terrain.json").write_text("{}")
        results, details = {}, {}
        with patch.object(forest_chm, "REPO", scratch), patch.object(old, "REPO", scratch), \
                patch.object(pipeline, "REGIONS", regions), patch.object(profile, "load_heightfield", return_value=ground):
            for name, features in (("BDOT z obrysem", [feature]), ("BDOT z pustą listą", []), ("Bez pliku BDOT", None)):
                if features is None:
                    source.unlink()
                else:
                    source.write_text(json.dumps({"bdot10k": {"OT_PTLZ_A": features}}), encoding="utf-8")
                results[name], details[name] = [], []
                for module in (old, forest_chm):
                    meta = module.build(SYNTHETIC, log=lambda _: None)
                    with Image.open(rdir / "forest_chm.png") as png:
                        top, cover = np.moveaxis(np.asarray(png), 2, 0)
                    np.testing.assert_array_equal(top == 48, cover == 255)
                    results[name].append(top > 0)
                    details[name].append({"komorki": int((top > 0).sum()), "opis_maski": meta["mask"]})
    return results, details


def dojlidy_mask(old):
    reg = pipeline.load_region(REGION)
    bbox = tuple(reg["bbox"][key] for key in ("xmin", "ymin", "xmax", "ymax"))
    origin = (reg["origin"]["x"], reg["origin"]["y"])
    size = int((bbox[3] - bbox[1]) / forest_chm.CELL_M), int((bbox[2] - bbox[0]) / forest_chm.CELL_M)
    source = ROOT / "Data" / "Regions" / REGION / "generated" / "streetscape_sources.json"
    stands = [o for o in pipeline.load_overrides(REGION) if o.get("kind") == "tree_stand"]
    before = old.forest_mask(REGION, bbox, size)
    after = forest_chm.forest_mask(REGION, bbox, size, origin, stands)
    assert before is not None and np.all(after[before])
    xs = bbox[0] + (np.arange(size[1]) + 0.5) * forest_chm.CELL_M
    ys = bbox[3] - (np.arange(size[0]) + 0.5) * forest_chm.CELL_M
    details = {}
    for stand in stands:
        footprint = shapely.union_all([shapely.Polygon(np.asarray(ring) + origin) for ring in stand["polygons_en"]])
        cells = shapely.contains_xy(footprint, xs[None, :], ys[:, None])
        details[stand["id"]] = [int((cells & m).sum()) for m in (before, after)]
    return (before, after), {
        "sha256_streetscape_sources": hashlib.sha256(source.read_bytes()).hexdigest(),
        "komorki": [int(m.sum()) for m in (before, after)],
        "komorki_w_autorskich_obrysach_bez_bufora": details,
    }


def atlas(synthetic, dojlidy, phase):
    page = Image.new("RGB", (880, 660), "#f8f6f1")
    draw = ImageDraw.Draw(page)
    title = ImageFont.truetype("segoeui.ttf", size=25)
    normal = ImageFont.truetype("segoeui.ttf", size=17)
    ink = "#222723"

    def panel(pair, position, size):
        palette = np.array([[230, 225, 214], [64, 101, 80], [44, 115, 153]], dtype=np.uint8)
        current = pair[phase]
        classes = current.astype(np.uint8)
        if phase:
            classes[current & ~pair[0]] = 2
        page.paste(Image.fromarray(palette[classes]).resize(size, Image.Resampling.NEAREST), position)

    draw.text((24, 19), f"B-257 · maska CHM · {'po' if phase else 'przed'}", font=title, fill=ink)
    draw.text((24, 62), "Próba syntetyczna · komórka 4 m · płaski teren", font=normal, fill=ink)
    for i, (name, pair) in enumerate(synthetic.items()):
        x = 24 + i * 288
        draw.text((x, 95), f"{name} · {int(pair[phase].sum())} kom.", font=normal, fill=ink)
        panel(pair, (x, 121), (240, 112))
    draw.text((24, 263), f"Dojlidy · zasięg maski · {int(dojlidy[phase].sum()):,} kom.".replace(",", " "),
              font=normal, fill=ink)
    panel(dojlidy, (24, 295), (336, 336))
    for y, color, label in ((308, "#e6e1d6", "Poza maską"), (342, "#406550", "W masce"),
                            (376, "#2c7399", "Komórki dodane przez B-257")):
        draw.rectangle((390, y, 415, y + 20), fill=color)
        draw.text((427, y), label, font=normal, fill=ink)
    draw.text((390, 433), "Dojlidy: obrysy z lokalnego źródła BDOT i overrides.yaml.", font=normal, fill=ink)
    draw.text((390, 463), "Góra mapy wskazuje północ.", font=normal, fill=ink)
    page.save(OUTPUT / ("maska-po.png" if phase else "maska-przed.png"))


if __name__ == "__main__":
    old = baseline()
    synthetic, synthetic_details = synthetic_products(old)
    dojlidy, dojlidy_details = dojlidy_mask(old)
    for phase in (0, 1):
        atlas(synthetic, dojlidy, phase)
    details = {"baza": BASE, "syntetyczne": synthetic_details, REGION: dojlidy_details}
    (OUTPUT / "pomiary.json").write_text(json.dumps(details, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
