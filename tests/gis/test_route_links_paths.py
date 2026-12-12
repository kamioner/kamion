"""Offline corridor path validation without generated tiles."""
import sys
from pathlib import Path

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/worldgen/streaming"))
import route_links as RL  # noqa: E402


@pytest.mark.parametrize("path", [None, "link:absent", "route"])
def test_single_visit_rejects_unavailable_path(tmp_path, path):
    config = {"id": "solo", "tiles": ["a"], "paths": [path]}
    with pytest.raises(ValueError, match=r"corridor solo: .*visit 1\b"):
        RL.corridor(config, {"a": {}}, [], tmp_path)


@pytest.mark.parametrize("missing", [[], ["b"]])
def test_single_present_route_keeps_missing_separate(tmp_path, missing):
    tile = tmp_path / "a"
    tile.mkdir()
    (tile / "region.yaml").write_text("origin: {x: 0, y: 0}", encoding="utf-8")
    (tile / "route_start.json").write_text('{"points_en": [[0, 0], [1, 0]]}', encoding="utf-8")
    config = {"id": "solo", "tiles": ["a", *missing], "paths": ["route"] + ["link:later"] * len(missing)}
    result = RL.corridor(config, {"a": {}}, [], tmp_path)
    assert result["tiles"] == ["a"]
    assert result["missing"] == missing
    assert result["joins"] == []
