"""Offline corridor path validation without generated tiles."""
import sys
from pathlib import Path

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/worldgen/streaming"))
import route_links as RL  # noqa: E402


@pytest.mark.parametrize("fields", [{}, {"tiles": None}, {"tiles": "a"}, {"tiles": []}, {"tiles": [], "paths": []}])
def test_corridor_requires_nonempty_tile_list(tmp_path, fields):
    with pytest.raises(ValueError, match=r"corridor empty: tiles"):
        RL.corridor({"id": "empty", **fields}, {}, [], tmp_path)


@pytest.mark.parametrize("tile_id", [None, "", "   ", []])
@pytest.mark.parametrize("prefix", [[], ["a", "unknown"]])
def test_corridor_rejects_invalid_tile_id_even_after_missing(tmp_path, prefix, tile_id):
    with pytest.raises(ValueError, match=rf"corridor trip: .*visit {len(prefix) + 1}\b"):
        RL.corridor({"id": "trip", "tiles": [*prefix, tile_id]}, {"a": {}}, [], tmp_path)


@pytest.mark.parametrize("visits,missing", [(["a"], []), (["b", "a"], ["b", "a"])])
def test_corridor_without_paths_keeps_missing_suffix(tmp_path, visits, missing):
    result = RL.corridor({"id": "trip", "tiles": visits}, {"a": {}}, [], tmp_path)
    assert result["tiles"] == ([] if missing else ["a"])
    assert result["missing"] == missing
    assert result["joins"] == []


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


@pytest.fixture
def adjacent_links():
    tiles = {rid: dict(xmin=x, xmax=x + 1000, ymin=0, ymax=1000)
             for rid, x in [("a", 0), ("b", 1000)]}
    links = [dict(id=rid, tile=rid, destination="any", replacesRoute=None,
                  startX=tile["xmin"], endX=tile["xmax"], startY=500, endY=500)
             for rid, tile in tiles.items()]
    return {"id": "pair", "tiles": ["a", "b"]}, tiles, links


@pytest.mark.parametrize("value", [float("nan"), float("inf"), -float("inf")])
@pytest.mark.parametrize("visit,field", [(1, "endX"), (1, "endY"), (2, "startX"), (2, "startY")])
def test_nonfinite_join_endpoint(tmp_path, adjacent_links, visit, field, value):
    config, tiles, links = adjacent_links
    link = links[visit - 1]
    link[field] = value
    with pytest.raises(ValueError, match=rf"corridor pair: .*visit {visit}.*link:{link['id']}"):
        RL.corridor(config, tiles, links, tmp_path)


@pytest.mark.parametrize("gap,bad", [(0, None), (3, 3)])
def test_finite_join_diagnostic(tmp_path, adjacent_links, gap, bad):
    config, tiles, links = adjacent_links
    links[1]["startX"] += gap
    join, = RL.corridor(config, tiles, links, tmp_path)["joins"]
    assert join["gapM"] == gap
    assert join.bad_gap_m == bad


@pytest.mark.parametrize("value", [float("nan"), float("inf"), -float("inf")])
def test_nonfinite_output_preserves_existing_file(tmp_path, monkeypatch, value):
    output = tmp_path / "links.json"
    output.write_text("{}")
    monkeypatch.setattr(RL, "build", lambda: {"links": [{"startX": value}], "corridors": []})
    with pytest.raises(ValueError):
        RL.main(["--out", str(output)])
    assert output.read_text() == "{}"
