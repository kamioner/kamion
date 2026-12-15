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


def test_build_requires_unique_corridor_ids_but_allows_return_visits(tmp_path, monkeypatch):
    monkeypatch.setattr(RL.TG, "load_tiles", lambda regions: [
        dict(id=rid, xmin=x, xmax=x + 1000, ymin=0, ymax=1000)
        for rid, x in [("west", 0), ("east", 1000)]
    ])
    for rid in ("west", "east"):
        tile = tmp_path / rid
        tile.mkdir()
        (tile / "region.yaml").write_text("origin: {x: 0, y: 0}", encoding="utf-8")
        (tile / "route_start.json").write_text('{"points_en": [[1000, 0], [1000, 0]]}', encoding="utf-8")

    def build_ids(*ids):
        src = tmp_path / "route_links.yaml"
        rows = [f"- {{id: {cid}, tiles: [west, east, west]}}" for cid in ids]
        src.write_text("links: []\ncorridors:\n" + "\n".join(rows), encoding="utf-8")
        return RL.build(src, tmp_path)["corridors"]

    corridors = build_ids("a", "b")
    assert [c["id"] for c in corridors] == ["a", "b"]
    assert corridors[0]["tiles"] == ["west", "east", "west"]
    with pytest.raises(ValueError, match=r"duplicate corridor ID 'a'.*corridors\[0\].*corridors\[1\]"):
        build_ids("a", "a")
    with pytest.raises(ValueError, match=r"duplicate corridor ID 'b'.*corridors\[1\].*corridors\[3\]"):
        build_ids("a", "b", "c", "b")


@pytest.mark.parametrize("second_tile", ["west", "east", "missing"])
@pytest.mark.parametrize("reverse", [False, True])
def test_build_requires_unique_link_ids_before_tile_filtering(tmp_path, monkeypatch, second_tile, reverse):
    monkeypatch.setattr(RL.TG, "load_tiles", lambda regions: [
        dict(id=rid, anchorX=0, anchorY=0) for rid in ("west", "east")
    ])

    def lane_path(rid, node, start, end, *args):
        return dict(origin=(0, 0), points=[[0, 0], end], maxspeed=[30], length=end[0], nodes=[])

    monkeypatch.setattr(RL, "lane_path", lane_path)
    src = tmp_path / "route_links.yaml"
    rows = [dict(id="a", tile="west", end_epsg2180=[10, 0]),
            dict(id="b", tile=second_tile, end_epsg2180=[20, 0])]
    if reverse:
        rows.reverse()

    def build():
        src.write_text(RL.yaml.safe_dump({"links": rows}), encoding="utf-8")
        return RL.build(src, tmp_path)["links"]

    assert [(link["id"], link["endX"]) for link in build()] == [
        (row["id"], row["end_epsg2180"][0]) for row in rows if row["tile"] != "missing"
    ]
    rows[0]["id"] = rows[1]["id"] = "a"
    with pytest.raises(ValueError, match=r"duplicate link ID 'a'.*links\[0\].*links\[1\]"):
        build()


@pytest.mark.parametrize("fields", [{}, {"id": None}, {"id": ""}, {"id": "  "}, {"id": 7}])
def test_build_rejects_invalid_link_id_before_tile_filtering(tmp_path, monkeypatch, fields):
    monkeypatch.setattr(RL.TG, "load_tiles", lambda regions: [])
    src = tmp_path / "route_links.yaml"
    rows = [{"id": "a", "tile": "west"}, {"tile": "east", **fields}]
    src.write_text(RL.yaml.safe_dump({"links": rows}), encoding="utf-8")
    with pytest.raises(ValueError, match=r"links\[1\]\.id"):
        RL.build(src, tmp_path)
