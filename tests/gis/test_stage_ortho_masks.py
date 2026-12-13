import numpy as np
import rasterio
from rasterio.transform import from_origin

from tools.worldgen.qa.stage_ortho_masks import audit_region


def sheet(path, x, values, nodata=None):
    with rasterio.open(path, "w", driver="GTiff", width=len(values), height=1,
                       count=1, dtype="uint8", crs="EPSG:2180", nodata=nodata,
                       transform=from_origin(x, 101, .25, .25)) as dst:
        dst.write(np.array([values], dtype=np.uint8), 1)
    return path


BOUNDS = (200, 100.75, 200.75, 101)


def test_seam_nodata_and_valid_black(tmp_path):
    a = sheet(tmp_path / "a.tif", 199.75, [5, 0, 255], nodata=255)
    b = sheet(tmp_path / "b.tif", 200.5, [0, 6])
    report = audit_region("tile", BOUNDS, {"A": a, "B": b})
    assert report["bbox_pixels"] == report["pixels"] == 3
    assert report["valid_pixels"] == 2
    gap, = report["gaps"]
    assert gap["id"] == "tile-1" and gap["kind"] == "nodata"
    assert set(map(tuple, gap["geometry_2180"]["coordinates"][0])) == {
        (x, y) for x in (200.25, 200.5) for y in (100.75, 101)
    }


def test_neighbor_fills_and_overlap_counts_once(tmp_path):
    a = sheet(tmp_path / "a.tif", 200, [0, 0, 0])
    b = sheet(tmp_path / "b.tif", 200.25, [7, 7])
    with rasterio.open(a, "r+") as dst:
        dst.write_mask(np.array([[255, 0, 255]], dtype=np.uint8))
    assert audit_region("tile", BOUNDS, {"A": a})["valid_pixels"] == 2
    for sheets in ({"A": a, "B": b}, {"A": b, "B": a}):
        report = audit_region("tile", BOUNDS, sheets)
        assert report["bbox_pixels"] == report["valid_pixels"] == 3
        assert not report["gaps"] and not report["missing"]


def test_missing_even_if_other_sheet_covers_everything(tmp_path):
    a = sheet(tmp_path / "a.tif", 200, [0, 0, 0])
    report = audit_region("tile", BOUNDS, {"A": a, "B": tmp_path / "absent.tif"})
    assert "B" in report["missing"] and not report["gaps"]
    assert report["valid_pixels"] is report["bbox_pixels"] is None
