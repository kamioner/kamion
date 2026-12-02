from types import SimpleNamespace

import numpy as np
import pytest

import build_region


@pytest.mark.parametrize("margin", [0, 1])
def test_nmt_fallback_counts_core_and_margin_separately(tmp_path, monkeypatch, margin):
    header = "ncols 5\nnrows 5\nxllcenter -1\nyllcenter -1\ncellsize 1\nNODATA_value -9999\n"
    primary = np.full((5, 5), 100)
    primary[3, :2] = -9999  # y=0, x=-1 (margin) and x=0 (inclusive core boundary)
    sheets = {"primary": tmp_path / "primary.asc", "fallback": tmp_path / "fallback.asc"}
    for name, grid in (("primary", primary), ("fallback", np.full((5, 5), 120))):
        np.savetxt(sheets[name], grid, fmt="%d", header=header.rstrip(), comments="")
    monkeypatch.setattr(build_region, "manifest_files", lambda name: [sheets[name]])
    monkeypatch.setattr(build_region, "load_manifest", lambda name: {
        "files": [{"godlo": name, "sha256": build_region.sha256_of(sheets[name])}],
    })

    region = SimpleNamespace(id="fallback-test", bbox=(0, 0, 2, 2))
    meta, heights = build_region.build_terrain(region, tmp_path, tmp_path, "primary", margin,
                                              fallback_nmt_id="fallback")

    assert meta["missing_samples"] == 0
    assert meta["nmt_fallback"] == {"source_manifest": "fallback", "samples": 1,
                                    "margin_samples": margin, "margin_m": margin}
    build_region.write_json(tmp_path / "terrain.json", meta)
    expected = np.full((3, 3), 100)
    expected[-1, 0] = 120
    np.testing.assert_array_equal(heights, expected)
