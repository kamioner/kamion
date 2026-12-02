import numpy as np
import pytest
from shapely.geometry import MultiPoint, box

from roads import meshing, pipeline
from streetscape import plantings, vegetation


@pytest.mark.unit
@pytest.mark.parametrize("model, stake_vertices", [("staked", 120), ("sapling", 0)])
def test_roadside_saplings_are_filtered_before_meshing(model, stake_vertices):
    rows = [[e, 0, 3.2, 1.8, "maple"] for e in (0, 5, 10, 15, 20)]
    spec = {"id": "test", "kind": "tree_groups", "form": "kit", "crown_model": model,
            "crown_base_m": 1.65, "points_en": rows}
    report = {}
    plan = plantings.plan_staked_trees(
        [spec], box(0.45, -1, 1, 1), box(6.1, -1, 7, 1), MultiPoint([(10.8, 0)]),
        lambda e, n: e == 15, report,
    )
    assert plan[0]["points_en"] == rows[-1:]
    assert spec["points_en"] == rows
    assert report["staked_tree_plan"]["placed"] == 1
    assert [r["e"] for r in report["staked_tree_plan"]["skipped"]] == [0, 5, 10, 15]
    assert vegetation._tree_point_overrides(plan) == []

    buf = meshing.MeshBuf()
    qa = plantings.authored_trees(buf, plan, lambda p: 100 + 0.1 * (p[0] - 20), report)
    assert qa["trees"] == 1
    assert qa["tris_high"] > qa["tris_low"] > 0
    assert {p.mat for p in buf.parts} == {"plot_kit"}
    wood = plantings.PLT.PK.SWATCH["wood_grey"]
    for part in buf.parts:
        stake = part.V[np.all(np.isclose(part.UV, wood), axis=1)]
        # Six wooden boxes: three footings and three braces. Each footing
        # penetrates the local sloped surface, and the braces stay level.
        assert len(stake) == stake_vertices
        if stake_vertices:
            assert qa["tris_low"] > 70
            assert np.count_nonzero(stake[:, 2] < 100) == 24
            assert stake[:, 2].max() == pytest.approx(101.65)


@pytest.mark.unit
def test_tysiaclecia_overrides_remain_local_and_sapling_sized():
    specs = [o for o in pipeline.load_overrides("bialystok-industrial-c") if o.get("crown_model") == "staked"]
    points = [p for spec in specs for p in spec["points_en"]]
    assert len(specs) == 1
    assert 35 <= len(points) <= 55
    assert len({tuple(p[:2]) for p in points}) == len(points)
    assert all(-580 < e < -300 and -800 < n < 135 and 2.5 < h < 4 and 1 < d < 2
               for e, n, h, d, _ in points)
    assert {p[4] for p in points} == {"maple", "linden"}
