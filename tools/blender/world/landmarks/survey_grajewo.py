"""Extract the two BDOT shells and an ortho control crop without building a tile."""
import json
import sys
from pathlib import Path
from zipfile import ZipFile

import geopandas as gpd
import numpy as np
import rasterio
from PIL import Image, ImageDraw
from rasterio.windows import from_bounds

ROOT = Path(__file__).resolve().parents[4]
sys.path.insert(0, str(ROOT / "tools/worldgen"))
import buildings
from build_region import buildings_geojson

RAW = ROOT / "Data/raw/gugik"
SOURCE = ROOT / "art-source/world/landmarks/grajewo_church"
ARTIFACT = ROOT / "artifacts/codex-hero-grajewo-s25"
BOUNDS = (728217, 648046, 728436, 648149)
IDS = ["77bbad02-5b0f-11ef-bd37-b8ca3aa2e5c2", "77ccc400-5b0f-11ef-b0e4-b8ca3aa2e5c2"]


def shells():
    archive = RAW / "bdot10k-2004/2004_GPKG.zip"
    with ZipFile(archive) as z:
        dataset = next(n for n in z.namelist() if n.endswith("BUBD_A.gpkg"))
    bdot = gpd.read_file(f"/vsizip/{archive.as_posix()}/{dataset}", bbox=BOUNDS)
    bdot = bdot[bdot.LOKALNYID.isin(IDS)]
    assert set(bdot.LOKALNYID) == set(IDS)
    l1 = buildings.parse_citygml_zip(RAW / "lod1-2024-2004/2004_lod1_2024.zip", BOUNDS, 1)
    l2 = buildings.parse_citygml_zip(RAW / "lod2-2017-2004/2004_lod2_gml.zip", BOUNDS, 2)
    # OSM w245258079 covers the church shell and supplies its semantic tag.
    church = bdot.loc[bdot.LOKALNYID == IDS[0], "geometry"].iloc[0]
    osm = gpd.GeoDataFrame({"osm_type": ["way"], "osm_id": [245258079], "building": ["church"]},
                           geometry=[church], crs=2180)
    return buildings_geojson(buildings.merge(bdot, l1, l2, osm, BOUNDS))


def ortho():
    directory = RAW / "gugik-orto-2025-rgb-0p25-d67-etap3"
    for path in sorted(directory.glob("*.tif")) + sorted(directory.glob("*.jp2")):
        with rasterio.open(path) as src:
            w, s, e, n = BOUNDS
            if not (src.bounds.left <= w < e <= src.bounds.right and src.bounds.bottom <= s < n <= src.bounds.top):
                continue
            assert src.crs.to_epsg() == 2180
            rgb = src.read([1, 2, 3], window=from_bounds(*BOUNDS, src.transform),
                           out_shape=(3, (n - s) * 4, (e - w) * 4))
        im = Image.fromarray(rgb.transpose(1, 2, 0).astype(np.uint8))
        im.save(ARTIFACT / "ortho-grajewo.jpg", quality=94)
        grid = ImageDraw.Draw(im)
        for x in range(728220, e, 10):
            i = (x - w) * 4
            grid.line([(i, 0), (i, im.height)], fill="#aaaaaa", width=1)
            grid.text((i + 1, 2), str(x % 1000), fill="white", stroke_width=1, stroke_fill="black")
        for y in range(648050, n, 10):
            j = (n - y) * 4
            grid.line([(0, j), (im.width, j)], fill="#aaa", width=1)
            grid.text((3, j + 1), str(y % 1000), fill="white", stroke_width=1, stroke_fill="black")
        im.save(ARTIFACT / "ortho-grajewo-grid.jpg", quality=94)
        print(path.name)
        return
    raise FileNotFoundError("No complete orthophoto for the Grajewo control crop")


if __name__ == "__main__":
    ARTIFACT.mkdir(parents=True, exist_ok=True)
    data = shells()
    (SOURCE / "bdot-shells.geojson").write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n",
                                             encoding="utf-8")
    ortho()
