"""B-196: exercise the real GeoTIFF cache without touching shared regional data."""
from types import SimpleNamespace
from unittest.mock import patch

import numpy as np
import pytest
import rasterio
import rasterio.merge
from rasterio.transform import from_origin

import build_region as br


@pytest.fixture
def tile(tmp_path, monkeypatch):
    paths = []
    for i in range(2):
        path = tmp_path / f"{i}.tif"
        paths.append(path)
        with rasterio.open(path, "w", driver="GTiff", width=16, height=16, count=3,
                           dtype="uint8", crs="EPSG:2180",
                           transform=from_origin(500000 + 4*i, 500004, .25, .25)) as dst:
            dst.write(np.full((3, 16, 16), 50 + 100*i, dtype="uint8"))
    (tmp_path / "test.json").write_text('{"files":["0.tif","1.tif"]}')
    monkeypatch.setattr(br, "MANIFEST_DIR", tmp_path)
    monkeypatch.setattr(br, "manifest_files", lambda _: paths)
    return SimpleNamespace(id="test", bbox=(500001, 500000, 500005, 500004))


def test_extent_and_cache_hit(tile, tmp_path):
    with patch("rasterio.merge.merge", wraps=rasterio.merge.merge) as merge:
        first = br.build_ortho(tile, tmp_path, "test")
        assert br.build_ortho(tile, tmp_path, "test") == first
        assert merge.call_count == 1
        tile.bbox = (500002, 500000, 500006, 500004)
        shifted = br.build_ortho(tile, tmp_path, "test")
        with rasterio.open(tmp_path / "ortho_0p25m.tif") as src:
            print(first, shifted, src.transform)
            assert src.transform == from_origin(500002, 500004, .25, .25)
            assert tuple(src.bounds) == tile.bbox
            assert src.crs.to_epsg() == 2180
        assert shifted["bounds"] == list(tile.bbox)
        assert shifted["size_px"] == first["size_px"] == [16, 16]
        assert shifted["sha256"] != first["sha256"]
        assert merge.call_count == 2


@pytest.mark.parametrize("change", ["legacy", "legacy_mask", "manifest", "version", "mask", "crs"])
def test_cache_invalidation(tile, tmp_path, monkeypatch, change):
    audit = change == "legacy_mask"
    br.build_ortho(tile, tmp_path, "test", audit)
    stamp = tmp_path / "ortho_0p25m.src"
    manifest = tmp_path / "test.json"
    if change.startswith("legacy"):
        stamp.write_text(br.sha256_of(manifest) + (":full-mask-v1" if audit else ""))
    elif change == "manifest":
        manifest.write_text(manifest.read_text() + "\n")
    elif change == "version":
        monkeypatch.setattr(br, "ORTHO_MOSAIC_VERSION", br.ORTHO_MOSAIC_VERSION + 1)
    elif change == "mask":
        audit = True
    elif change == "crs":
        stamp.write_text(stamp.read_text().replace("EPSG:2180", "EPSG:4326"))

    with patch("rasterio.merge.merge", wraps=rasterio.merge.merge) as merge:
        result = br.build_ortho(tile, tmp_path, "test", audit)
        assert merge.call_count == (2 if audit else 1)
        if audit:
            assert result["source_mask"] == {"missing_pixels": 0, "total_pixels": 256}
        merge.reset_mock()
        assert br.build_ortho(tile, tmp_path, "test", audit) == result
        merge.assert_not_called()
