"""Sprawdza SHAs, wymiary, wysokości i produkty wygenerowanego kafla."""
from hashlib import file_digest
import json
from pathlib import Path

import numpy as np
import rasterio
import yaml

RID = "bialystok-starosielce-zachod"
REG = Path("Data/Regions")
TILE = REG / RID
RAW = Path("Data/raw/derived")
OUT = Path("artifacts") / RID
CACHE = Path("C:/Users/matma/Documents/Claude/kamion")
BBOX = [770827, 591103, 772875, 593151]


def load(path):
    return json.loads(path.read_text(encoding="utf-8"))


def sha(path):
    with path.open("rb") as stream:
        return file_digest(stream, "sha256").hexdigest()


def terrain(path, anchor=Path(".")):
    meta = load(path)
    spec = meta["encoding"]
    raw = anchor / spec["file"]
    if not raw.is_file() or sha(raw) != meta["sha256_r16"]:
        raise ValueError(f"Brak surowego pliku zgodnego z manifestem: {raw}")
    values = np.fromfile(raw, dtype="<u2").reshape(*meta["samples"])
    return values.astype(np.float64) * spec["scale_m_per_unit"] + spec["offset_m"]


def terrain_seam(ours, other, side):
    try:
        border = terrain(REG / other / "terrain.json", CACHE)
    except (OSError, ValueError) as error:
        return {"status": "UNVERIFIED", "reason": str(error)}
    a, b = {"E": (ours[:, -1], border[:, 0]), "N": (ours[0], border[-1])}[side]
    delta = abs(a - b)
    return {
        "status": "measured_nmt",
        "samples": len(delta),
        "median_abs_m": round(float(np.median(delta)), 4),
        "p95_abs_m": round(float(np.percentile(delta, 95)), 4),
        "max_abs_m": round(float(delta.max()), 4),
    }


reg = yaml.safe_load((TILE / "region.yaml").read_text(encoding="utf-8"))
spec = reg["bbox"]
assert [spec[key] for key in ("xmin", "ymin", "xmax", "ymax")] == BBOX
assert [reg["origin"][key] for key in ("x", "y")] == [771851, 592127]

manifest = load(TILE / "build_manifest.json")
for key, expected in manifest["sha256"].items():
    path = RAW / RID / "heightmap_2049.r16" if key.endswith("(not in git)") else TILE / key
    assert sha(path) == expected, path
for manifest_entry in reg["sources"]:
    path = Path(manifest_entry["manifest"])
    assert sha(path) == manifest_entry["manifest_sha256"], path

heightmap = terrain(TILE / "terrain.json")
assert heightmap.shape == (2049, 2049)
assert load(TILE / "terrain.json")["missing_samples"] == 0
assert abs(heightmap[1024, 1024] - reg["origin"]["z"]) < 0.001

ortho = load(TILE / "ortho.json")
assert sha(Path(ortho["file"])) == ortho["sha256"]
assert ortho["source_mask"]["missing_pixels"] == 0
with rasterio.open(ortho["file"]) as raster:
    assert [raster.width, raster.height, raster.count] == [8192, 8192, 3]
    assert list(raster.bounds) == BBOX
    assert raster.crs.to_epsg() == 2180

files = sorted(p for p in (RAW / RID).rglob("*") if p.is_file())
result = {
    "bbox": BBOX,
    "origin": reg["origin"],
    "nmt_height_m": [round(float(heightmap.min()), 3), round(float(heightmap.max()), 3)],
    "nmt_dimensions": list(heightmap.shape),
    "orthophoto_dimensions": ortho["size_px"],
    "raw_nmt_seams": {
        "bialystok-porosly": terrain_seam(heightmap, "bialystok-porosly", "N"),
        "dw669-starosielce": terrain_seam(heightmap, "dw669-starosielce", "E"),
    },
    "raw_products": [
        {"path": path.as_posix(), "bytes": path.stat().st_size, "sha256": sha(path)}
        for path in files
    ],
}
(OUT / "verified-products.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
print(json.dumps({key: value for key, value in result.items() if key != "raw_products"}, indent=2))
