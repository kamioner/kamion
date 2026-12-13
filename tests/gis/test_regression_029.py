"""B-029 / ADR 0198. All dimensions are synthetic WORKING_VALUE fixtures."""
import json
from types import SimpleNamespace

import numpy as np
import pytest

from roads import geom, network
from streetscape import hero_bridge as H


def _deck(way, north):
    edge = f"w{way}:1-2"
    east = np.arange(0, 60 + network.DENSE / 2, network.DENSE)
    points = np.column_stack((east, np.full_like(east, north)))
    n = len(points)
    chain = network.Chain(f"c:{edge}", "1", "2", [(edge, False)], points, [],
                          line=geom.Polyline(points), bridge=np.ones(n, bool),
                          hw=np.full(n, 3.5), z=np.full(n, 8.0), e=np.zeros(n))
    for side in ("L", "R"):
        chain.side[side] = dict(kind=np.full(n, network.BRIDGE), mat=np.zeros(n, int),
                                w=np.ones(n), h=np.zeros(n), depth=np.zeros(n))
    return chain


@pytest.mark.unit
def test_parallel_deck_rows_survive_reordering_and_local_keepout(tmp_path, monkeypatch):
    first, second = _deck(11, 10), _deck(22, 22)
    cfg = {"id": "parallel", "asset": "parallel", "target": {"osm_way": [11, 22]},
           "set": {"col_offset_m": 2.0},
           "pier_lines_en": {"11": [[20, 10], [40, 10]], "22": [[20, 22], [45, 22]]}}
    # An absolute region path keeps both config and generated spec in pytest's sandbox.
    (tmp_path / "viaduct_underdeck.json").write_text(json.dumps(cfg), encoding="utf-8")
    monkeypatch.setattr(H, "BLOCKED_COLS", [])
    mask = np.zeros((33, 61), bool)
    blocked = H.keepout(SimpleNamespace(x0=0, y1=32), mask)

    def run(chains):
        world = SimpleNamespace(net=SimpleNamespace(chains=chains), region={"id": "parallel"}, stats={})
        plans = H.plan(world, str(tmp_path), [], lambda e, n: 0.0, blocked)
        decks = [deck for plan in plans for deck in plan["spec"]["decks"]]
        assert len(decks) == 2
        rows = {deck["chain"]: deck["piers"] for deck in decks}
        return rows, world.stats["hero_bridges"]["pier_cols_on_carriageway"]

    baseline, conflicts = run([first, second])
    assert conflicts == []
    assert {key: [row["s"] for row in rows] for key, rows in baseline.items()} == {
        first.id: [20, 40], second.id: [20, 45]}
    assert all(len(row["cols"]) == 2 for row in baseline[second.id])

    # Same station on both decks. Only the first deck's northern column is blocked.
    mask[32 - 12, 20] = True
    for order in ([first, second], [second, first]):
        rows, conflicts = run(order)
        assert conflicts == [[20, 12]]
        assert rows == baseline
