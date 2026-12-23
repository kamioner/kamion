"""ADR 0235: tile adjacency graph for additive streaming (tools/worldgen/streaming/tile_graph.py).

Runs on the region data in git only (region.yaml, route_endpoints.json), no Data/raw."""
import json
import sys
from pathlib import Path

import pytest
import yaml

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT))
from tools.worldgen.streaming import tile_graph as TG  # noqa: E402

D67 = ["bialystok-industrial-c", "bialystok-maczka", "bialystok-kleeberga", "bialystok-knyszynska"] + \
      [f"dk65-{i:02d}" for i in range(1, 12)] + ["knyszyn-s", "knyszyn"]
OPP = {"N": "S", "S": "N", "E": "W", "W": "E", "NE": "SW", "SW": "NE", "NW": "SE", "SE": "NW"}


def _graph():
    return TG.build()


def test_committed_graph_is_fresh():
    assert TG.OUT.exists(), "run tools/worldgen/streaming/tile_graph.py"
    assert TG.OUT.read_text(encoding="utf-8") == TG.dumps(_graph()), "tile_graph.json is stale: rerun the generator"


def test_authored_neighbour_context_preserves_d95_scope():
    tiles = _graph()["tiles"]
    # Exact set of tiles whose streaming.authored.json opts in (D95: knyszyn; since the Podlasie waves also the
    # road-crossing tiles listed in their authored files). The graph must preserve the authored flag 1:1 —
    # no tile dropped, no tile added.
    expected = sorted(t["id"] for t in TG.load_tiles() if t["needsNeighbourContext"])
    assert "knyszyn" in expected
    assert [t["id"] for t in tiles if t["needsNeighbourContext"]] == expected
    assert all(type(t["needsNeighbourContext"]) is bool for t in tiles)


def _write_context_tile(root, rid, x, y, **metadata):
    folder = root / rid
    folder.mkdir(exist_ok=True)
    (folder / "region.yaml").write_text(yaml.safe_dump({
        "id": rid, "bbox": {"xmin": x, "ymin": y, "xmax": x + 2048, "ymax": y + 2048},
        "origin": {"x": x + 1024, "y": y + 1024, "z": 0},
    }), encoding="utf-8")
    if metadata:
        (folder / "streaming.authored.json").write_text(json.dumps(metadata), encoding="utf-8")


def test_neighbour_context_is_authored_and_survives_regeneration(tmp_path):
    _write_context_tile(tmp_path, "synthetic", 0, 0,
                        needs_neighbour_context=True, neighbour_context_reason="Junction near the east seam")
    _write_context_tile(tmp_path, "next", 2048, 0)
    graph = TG.build(tmp_path)
    tiles = {t["id"]: t for t in json.loads(TG.dumps(graph))["tiles"]}
    assert tiles["synthetic"]["needsNeighbourContext"] is True
    assert tiles["next"]["needsNeighbourContext"] is False
    assert graph == TG.build(tmp_path)
    # build_region.py rewrites region.yaml, but does not touch the separate authored input.
    _write_context_tile(tmp_path, "synthetic", 0, 0)
    assert graph == TG.build(tmp_path)
    _write_context_tile(tmp_path, "synthetic", 0, 0, needs_neighbour_context=False)
    assert not any(t["needsNeighbourContext"] for t in TG.build(tmp_path)["tiles"])


@pytest.mark.parametrize("value", ["true", "false", 1, 0, None])
def test_neighbour_context_rejects_non_boolean_values(tmp_path, value):
    _write_context_tile(tmp_path, "synthetic", 0, 0, needs_neighbour_context=value)
    with pytest.raises(ValueError, match="must be a boolean"):
        TG.build(tmp_path)


@pytest.mark.parametrize("reason", [None, "", "  ", 42])
def test_neighbour_context_requires_authored_reason(tmp_path, reason):
    _write_context_tile(tmp_path, "synthetic", 0, 0,
                        needs_neighbour_context=True, neighbour_context_reason=reason)
    with pytest.raises(ValueError, match="requires neighbour_context_reason"):
        TG.build(tmp_path)


@pytest.mark.parametrize("neighbor", [None, (2048, 2048)])
def test_neighbour_context_requires_shared_edge_not_just_corner(tmp_path, neighbor):
    _write_context_tile(tmp_path, "synthetic", 0, 0,
                        needs_neighbour_context=True, neighbour_context_reason="Junction near seam")
    if neighbor:
        _write_context_tile(tmp_path, "corner", *neighbor)
    with pytest.raises(ValueError, match="requires a neighbour sharing an edge"):
        TG.build(tmp_path)


def test_every_region_is_a_2048_m_tile_with_a_centred_anchor():
    for t in _graph()["tiles"]:
        assert abs(t["xmax"] - t["xmin"] - 2048.0) < 0.01, t["id"]
        assert abs(t["ymax"] - t["ymin"] - 2048.0) < 0.01, t["id"]
        assert abs(t["anchorX"] - (t["xmin"] + t["xmax"]) / 2) < 0.01, t["id"]
        assert abs(t["anchorY"] - (t["ymin"] + t["ymax"]) / 2) < 0.01, t["id"]
        assert t["worldMemoryMB"] > 0
        assert t["worldMemoryHighMB"] > t["worldMemoryMB"], t["id"]   # ADR 0273: High content is heavier


def test_adjacency_is_symmetric_with_opposite_sides():
    g = _graph()
    by = {t["id"]: t for t in g["tiles"]}
    for t in g["tiles"]:
        for n in t["neighbors"]:
            back = [m for m in by[n["id"]]["neighbors"] if m["id"] == t["id"]]
            assert len(back) == 1, (t["id"], n["id"])
            assert back[0]["side"] == OPP[n["side"]]
            assert (len(n["side"]) == 1) == (n["seamM"] > 1.0)


def test_d67_corridor_is_one_chain_of_portals_on_shared_edges():
    g = _graph()
    chains = [c["tiles"] for c in g["corridors"]]
    assert D67 in chains, chains
    by = {t["id"]: t for t in g["tiles"]}
    for a, b in zip(D67, D67[1:]):
        p = [p for p in g["portals"] if p["from"] == a and p["to"] == b]
        assert len(p) == 1, (a, b)
        p = p[0]
        assert p["gapM"] <= TG.PORTAL_TOL_M
        assert TG.on_seam([p["x"], p["y"]], by[a], p["side"])
        assert any(n["id"] == b and n["side"] == p["side"] for n in by[a]["neighbors"])


def test_non_adjacent_regions_have_no_link():
    g = _graph()
    by = {t["id"]: t for t in g["tiles"]}
    # Dojlidy is 4 km south-east of C (ADR 0224 not_adjacent): never a neighbour of C. Since D81 (ADR 0278 tiles 5-7)
    # C touches Maczka (W) and wygoda (E); Dojlidy touches mickiewicza (N) and, since krywlany-s24 (ADR 0278 tile 4,
    # ADR 0314), bialystok-krywlany (W); krywlany touches mickiewicza only at a corner. The ring tiles stay apart.
    # ADR 0315: dk8-wasilkow-01 (DK8 north) touches C on its north seam.
    assert {n["id"]: n["side"] for n in by["bialystok-dojlidy"]["neighbors"]} == {
        "bialystok-krywlany": "W", "bialystok-mickiewicza": "N", "bialystok-dojlidy-kolonia": "E",
        "bialystok-dojlidy-izabelin": "S", "bialystok-skorupy": "NE", "bialystok-dojlidy-gorne": "SE", "bialystok-piaski": "NW", "bialystok-krywlany-olmonty": "SW",
    }
    assert {n["id"]: n["side"] for n in by["bialystok-krywlany"]["neighbors"]} == {
        "bialystok-dojlidy": "E", "bialystok-piaski": "N", "bialystok-mickiewicza": "NE", "dw669-wiadukt": "W",
        "bialystok-krywlany-olmonty": "S", "bialystok-bema": "NW", "bialystok-dojlidy-izabelin": "SE", "dw678-01": "SW",
    }
    assert sorted(n["id"] for n in by["bialystok-industrial-c"]["neighbors"] if len(n["side"]) == 1) == \
        ["bialystok-maczka", "bialystok-sienkiewicza", "bialystok-wygoda", "dk8-wasilkow-01"]   # ADR 0315: DK8 north of C (N)
    assert "bialystok-dojlidy" not in {n["id"] for n in by["bialystok-industrial-c"]["neighbors"]}


def test_side_of_corner_and_overlap(tmp_path):
    a = {"id": "a", "xmin": 0.0, "ymin": 0.0, "xmax": 10.0, "ymax": 10.0}
    assert TG.side_of(a, {"id": "b", "xmin": 10.0, "ymin": 0.0, "xmax": 20.0, "ymax": 10.0}) == ("E", 10.0)
    assert TG.side_of(a, {"id": "c", "xmin": 10.0, "ymin": 10.0, "xmax": 20.0, "ymax": 20.0}) == ("NE", 0.0)
    assert TG.side_of(a, {"id": "d", "xmin": 30.0, "ymin": 0.0, "xmax": 40.0, "ymax": 10.0}) == (None, 0.0)
    try:
        TG.side_of(a, {"id": "e", "xmin": 5.0, "ymin": 5.0, "xmax": 15.0, "ymax": 15.0})
        raise AssertionError("overlap must raise")
    except ValueError:
        pass


def test_json_is_jsonutility_friendly():
    """JsonUtility reads arrays of objects and plain fields only: no dictionaries keyed by id, no nulls in tiles."""
    g = json.loads(TG.OUT.read_text(encoding="utf-8"))
    for t in g["tiles"]:
        for v in t.values():
            assert v is not None
            assert not isinstance(v, dict)
