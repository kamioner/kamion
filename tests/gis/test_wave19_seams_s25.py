"""Wave 19 seams on the pinned road graphs and generated context, offline."""
import json

import pytest

from tools.worldgen.qa import edge_closures_check as closures
from tools.worldgen.qa import seams

pytestmark = pytest.mark.generated_world

# The extended class S cross-sections use a rural median on these three inner sides (ADR 0288).
S8_CASES = (
    (("s8-06", "s8-07"), 251431121, "L", 7.225, "pas dzielący wiejski"),
    (("s8-06", "s8-07"), 536211828, "P", 5.475, "pas dzielący wiejski"),
    (("s8-10", "s8-11"), 536432121, "P", 5.475, "pas dzielący wiejski"),
)
KRYWLANY = "bialystok-krywlany"
DW_PAIR = (KRYWLANY, "dw669-wiadukt")


@pytest.fixture(scope="module")
def report():
    tiles = sorted({tile for pair, *_ in S8_CASES for tile in pair} | set(DW_PAIR))
    return seams.run(tiles, base=None)


def _roads(report, pair, way):
    match, = (s for s in report["seams"] if (s["a"], s["b"]) == pair)
    return [road for road in match["roads"] if road["osm_way"] == way]


@pytest.mark.parametrize("pair,way,side,edge_m,profile", S8_CASES)
def test_s8_constrained_edge_matches_at_seam(report, pair, way, side, edge_m, profile):
    road, = _roads(report, pair, way)
    rows = {r["param"]: r for r in road["rows"]}
    for param, expected in ((f"pobocze {side}", profile),
                            (f"krawędź asfaltu {side} [m od osi]", edge_m)):
        row = rows[param]
        assert row["status"] == "OK"
        assert row["left"] == row["right"] == expected


@pytest.mark.parametrize("way,crossings", ((251389617, 2), (271890047, 1)))
def test_krywlany_road_crosses_seam(report, way, crossings):
    roads = _roads(report, DW_PAIR, way)
    assert len(roads) == crossings
    for road in roads:
        assert road["chain_left"] and road["chain_right"]
        rows = {row["param"]: row for row in road["rows"]}
        assert rows["położenie osi na szwie [m]"]["delta"] == 0
        for side in ("L", "P"):
            for param in (f"pobocze {side}", f"krawędź asfaltu {side} [m od osi]"):
                assert rows[param]["left"] == rows[param]["right"]


@pytest.mark.parametrize("way,conflicting_way", ((251389617, 211179100), (271890047, 257258194)))
def test_restored_roads_clear_the_old_closure_conflicts(tmp_path, monkeypatch, way, conflicting_way):
    tile = seams.load_tile(KRYWLANY)
    doc = json.loads((seams.REG / KRYWLANY / "world_edge.authored.json").read_bytes())
    old_dir = tmp_path / "Data" / "Regions" / KRYWLANY
    old_dir.mkdir(parents=True)
    (old_dir / "region.yaml").write_bytes((seams.REG / KRYWLANY / "region.yaml").read_bytes())
    doc["closures"] = [row for row in doc["closures"] if not row["id"].startswith("west-")]
    (old_dir / "world_edge.authored.json").write_text(json.dumps(doc), encoding="utf-8")

    def conflict_distance(rows):
        return min(a["row"].distance(b["row"]) for a in rows if a["way"] == way
                   for b in rows if b["way"] == conflicting_way)

    with monkeypatch.context() as old:
        old.setattr(closures, "REPO", tmp_path)
        assert conflict_distance(closures.closures(KRYWLANY, tile.graph)) < 0.5
    assert conflict_distance(closures.closures(KRYWLANY, tile.graph)) > 0.5
