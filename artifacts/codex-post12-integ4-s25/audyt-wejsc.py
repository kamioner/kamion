"""Reproduce the combined CHM and water checks from read-only source data."""

import hashlib
import io
import json
from pathlib import Path
import subprocess
import sys
import types

import numpy as np
from PIL import Image, ImageDraw, ImageFont
import shapely

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[1]
sys.path.insert(0, str(ROOT / "tools/worldgen"))
from roads import pipeline
from roads.profile import load_heightfield
from streetscape import forest_chm, paved, sources, vegetation, water, water_banks

BASE = "62e2d696d"


def baseline(relative_path):
    return subprocess.check_output(["git", "show", f"{BASE}:{relative_path}"], cwd=ROOT)


def baseline_module(module):
    path = Path(module.__file__).relative_to(ROOT).as_posix()
    old = types.ModuleType(f"{module.__name__}_before")
    old.__file__ = module.__file__
    exec(compile(baseline(path), old.__file__, "exec"), vars(old))
    return old


def forest_polygons(region, origin, overrides):
    clearings = vegetation.forest_clearings(overrides, origin)
    stands = vegetation.forest_stands(overrides)
    parks = vegetation.park_replacements(overrides)
    for feature in sources.load(region)["bdot10k"]["OT_PTLZ_A"]:
        fid = feature["id"]
        base_id = str(fid).split(":")[0]
        if base_id in parks or fid in stands or base_id in stands:
            continue
        poly = shapely.make_valid(paved._poly_local(feature["geometry"]["coordinates"], origin))
        clearing = clearings.get(fid, clearings.get(base_id))
        if clearing:
            poly = shapely.make_valid(poly.difference(clearing[0]))
        if not poly.is_empty:
            yield poly


def polygon_parts(geometry):
    if geometry is None or geometry.is_empty:
        return []
    if geometry.geom_type == "Polygon":
        return [geometry]
    return [part for child in getattr(geometry, "geoms", ()) for part in polygon_parts(child)]


def chm_pilot(region, old_chm, sheet, row):
    relative = f"Data/Regions/{region}"
    folder = ROOT / relative
    meta = json.loads((folder / "forest_chm.json").read_bytes())
    old_meta = json.loads(baseline(f"{relative}/forest_chm.json"))
    terrain = json.loads((folder / "terrain.json").read_bytes())
    reg = pipeline.load_region(region)
    origin = (reg["origin"]["x"], reg["origin"]["y"])
    bbox = tuple(meta["bbox"])
    overrides = pipeline.load_overrides(region)
    authored = [item for item in overrides if item.get("kind") == "tree_stand"]
    source = folder / "generated/streetscape_sources.json"
    ground = load_heightfield(terrain, ROOT, origin)
    cache = ROOT / f"Data/raw/gugik/gugik-nmpt-wcs-{region}/dsm_1m.npz"
    with np.load(cache) as data:
        assert data["bbox"].tolist() == meta["bbox"]
        assert data["sha256"].tolist() == meta["source"]["reply_sha256"]
        top, cover, count = forest_chm.reduce_chm(data["dsm"], ground.z)
    mask = forest_chm.forest_mask(region, bbox, top.shape, origin, authored)
    assert mask is not None
    rgb = np.dstack((
        np.clip(np.rint(np.where(mask, top, 0) / forest_chm.STEP_M), 0, 255).astype(np.uint8),
        np.rint(np.where(mask, cover, 0) * 255).astype(np.uint8),
        np.where(mask, count, forest_chm.MASKED_CELL),
    ))
    x0, y1 = bbox[0] - origin[0], bbox[3] - origin[1]
    with Image.open(io.BytesIO(baseline(f"{relative}/forest_chm.png"))) as image:
        prior = np.array(image)
    with Image.open(folder / "forest_chm.png") as image:
        actual = np.array(image)
    assert meta["source"] == old_meta["source"]
    assert hashlib.sha256((ROOT / terrain["encoding"]["file"]).read_bytes()).hexdigest() == meta["source"]["ground_sha256_r16"]
    before = old_chm.Chm(prior[..., 0] * old_meta["step_m"], prior[..., 1] / 255, x0, y1)
    after = forest_chm.Chm(rgb[..., 0] * meta["step_m"], rgb[..., 1] / 255, x0, y1, valid_count=rgb[..., 2])

    old_gaps, new_gaps = [], []
    for region_poly in forest_polygons(region, origin, overrides):
        args = (region_poly, vegetation.CHM_GAP_H, vegetation.CHM_GAP_AREA)
        old_gaps.extend(polygon_parts(before.gaps(*args)))
        new_gaps.extend(polygon_parts(after.gaps(*args)))
    assert all(part.area >= vegetation.CHM_GAP_AREA for part in new_gaps)
    for column, (chm, gaps) in enumerate(((before, old_gaps), (after, new_gaps))):
        scale = np.minimum(chm.dom / 30, 1)
        colors = np.stack((235 - 150 * scale, 232 - 111 * scale, 217 - 129 * scale), axis=-1)
        panel = Image.fromarray(colors.astype(np.uint8)).resize((340, 285))
        draw = ImageDraw.Draw(panel)
        for gap in gaps:
            draw.polygon([((x - x0) * panel.width / (bbox[2] - bbox[0]),
                           (y1 - y) * panel.height / (bbox[3] - bbox[1]))
                          for x, y in gap.exterior.coords], fill="#e47736")
        sheet.paste(panel, (145 + column * 374, 65 + row * 311))
    return {
        "snapshot_mask": meta["mask"], "bdot_source_sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
        "authored_tree_stands": len(authored), "same_rgb_as_merged_product": bool(np.array_equal(actual, rgb)),
        "coverage": after.coverage_stats, "cells_changed_height_or_cover": int(np.count_nonzero(
            np.any(prior != rgb[..., :2], axis=-1))),
        "gaps_before": len(old_gaps), "gaps_after": len(new_gaps),
        "area_before_m2": sum(p.area for p in old_gaps), "area_after_m2": sum(p.area for p in new_gaps),
    }


def water_snapshot(region, old_water):
    src = water.load(region)
    reg = pipeline.load_region(region)
    bbox = reg["bbox"]
    tile = shapely.box(*(bbox[key] for key in ("xmin", "ymin", "xmax", "ymax")))
    result = {}
    for name, module in (("before", old_water), ("after", water)):
        class OutlinePlan(module.Plan):
            def _fields(self):
                pass

        plan = OutlinePlan(src, (0, 0), None, tile, shapely.Polygon())
        result[name] = plan
    before, after = result["before"], result["after"]
    bank_polygon = water_banks._water_local(region, (0, 0))
    sheet = shapely.union_all([after.flow, after.still])
    result = {
        "flow_before_m2": before.flow.intersection(tile).area,
        "flow_after_m2": after.flow.intersection(tile).area,
        "sheet_without_bank_coverage_m2": sheet.difference(bank_polygon).intersection(tile).area,
        "bank_without_sheet_coverage_m2": bank_polygon.difference(sheet).intersection(tile).area,
        "axis_fallback_count": sum(b.get("representation") == "centerline_buffer" for b in after.report["bodies"]),
    }
    bank_product = ROOT / f"Data/Regions/{region}/water_banks.json"
    if bank_product.exists():
        doc = json.loads(bank_product.read_bytes())
        origin = np.array([reg["origin"]["x"], reg["origin"]["y"]])
        centres = np.asarray([sample[:2] for run in doc["runs"] for sample in run]).reshape(-1, 2) + origin
        inside = shapely.contains_xy(tile, centres)
        used = centres[inside]
        overlap_before = shapely.contains_xy(shapely.union_all([before.flow, before.still]), used)
        overlap_after = shapely.contains_xy(sheet, used)
        result["archived_reed_centres_in_tile"] = int(inside.sum())
        result["archived_reed_centres_inside_sheet_before"] = int(overlap_before.sum())
        result["archived_reed_centres_inside_sheet_after"] = int(overlap_after.sum())
    return result


def main():
    sheet = Image.new("RGB", (906, 703), "#f6f7f3")
    draw = ImageDraw.Draw(sheet)
    title = ImageFont.truetype("arialbd.ttf", 22)
    label = ImageFont.truetype("arial.ttf", 17)
    draw.text((20, 12), "DK65 · luki okapu z lokalnych danych GUGiK i BDOT10k", font=title, fill="#192530")
    draw.text((145, 44), "Przed · CHM v1", font=label, fill="#192530")
    draw.text((519, 44), "Po · CHM v2 i próg pola", font=label, fill="#192530")
    draw.text((20, 681), "Pomarańcz oznacza luki wyznaczone przez generator", font=label, fill="#192530")
    old_chm = baseline_module(forest_chm)
    chm = {}
    for row, region in enumerate(("dk65-04", "dk65-05")):
        draw.text((20, 73 + row * 311), region, font=label, fill="#192530")
        chm[region] = chm_pilot(region, old_chm, sheet, row)
    sheet.save(OUT / "chm-razem-przed-po.png")

    old_water = baseline_module(water)
    water_data = {}
    for region in ("dk65-02", "dk65-03", "dw671-tykocin-01", "dw671-tykocin-08", "dw671-tykocin-09",
                   "knyszyn-s", "tykocin"):
        if water.sources_path(region).is_file():
            water_data[region] = water_snapshot(region, old_water)
    print(json.dumps({"chm": chm, "water": water_data}, indent=2, ensure_ascii=False))


if __name__ == "__main__":
    main()
