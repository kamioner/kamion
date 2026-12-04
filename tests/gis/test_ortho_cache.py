import json
from types import SimpleNamespace

import numpy as np
import pytest
import rasterio
import rasterio.merge
from rasterio.transform import from_origin

import build_region
import sources


@pytest.mark.parametrize("change", ["bbox", "manifest_sha", "mask", "version", "legacy_stamp"])
def test_ortho_cache_follows_request_and_reuses_identical_result(tmp_path, monkeypatch, change):
    rasters = []
    for left, color in [(20, (60, 110, 150)), (22, (150, 100, 50))]:
        path = tmp_path / f"{left}.tif"
        with rasterio.open(path, "w", driver="GTiff", width=8, height=8, count=3,
                           dtype="uint8", transform=from_origin(left, 30, 0.25, 0.25),
                           crs="EPSG:2180") as dst:
            dst.write(np.broadcast_to(np.array(color, dtype="uint8")[:, None, None], (3, 8, 8)))
        rasters.append({"local_path": path.name, "sha256": sources.sha256_of(path)})

    monkeypatch.setattr(build_region, "MANIFEST_DIR", tmp_path)
    monkeypatch.setattr(build_region, "REPO_ROOT", tmp_path)
    monkeypatch.setattr(sources, "MANIFEST_DIR", tmp_path)
    manifest = tmp_path / "ortho.json"
    manifest.write_text(json.dumps({"files": rasters}), encoding="utf-8")
    region = SimpleNamespace(id="fixture", bbox=(20, 28, 22, 30))
    out = tmp_path / "output"
    out.mkdir()
    stamp = out / "ortho_0p25m.src"
    stamp_copy = tmp_path / "stamp-copy"
    audit = False

    merge = rasterio.merge.merge
    merges = []

    def tracked_merge(*args, **kwargs):
        merges.append(kwargs["bounds"])
        return merge(*args, **kwargs)

    monkeypatch.setattr(rasterio.merge, "merge", tracked_merge)
    first = build_region.build_ortho(region, out, "ortho")
    assert first["bounds"] == list(region.bbox)
    stamp_copy.write_bytes(stamp.read_bytes())

    if change == "bbox":
        region.bbox = (21, 28, 23, 30)
    elif change == "manifest_sha":
        manifest.write_text(json.dumps({"files": rasters, "revision": 2}), encoding="utf-8")
    elif change == "mask":
        audit = True
    elif change == "version":
        monkeypatch.setattr(build_region, "ORTHO_CACHE_VERSION", build_region.ORTHO_CACHE_VERSION + 1)
    elif change == "legacy_stamp":
        stamp_copy.write_text(sources.sha256_of(manifest), encoding="utf-8")
    stamp.write_bytes(stamp_copy.read_bytes())

    merges.clear()
    updated = build_region.build_ortho(region, out, "ortho", audit_coverage=audit)
    assert merges == [region.bbox] * (2 if audit else 1)
    assert updated["size_px"] == [8, 8]
    assert updated["bounds"] == list(region.bbox)
    if change == "bbox":
        assert updated["sha256"] != first["sha256"]
    else:
        assert updated["sha256"] == first["sha256"]
    if audit:
        assert updated["source_mask"] == {"missing_pixels": 0, "total_pixels": 64}

    merges.clear()
    assert build_region.build_ortho(region, out, "ortho", audit_coverage=audit) == updated
    assert merges == []
