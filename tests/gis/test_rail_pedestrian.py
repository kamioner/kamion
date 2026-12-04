"""B-272: deck fit, approach seams and isolation from level crossings."""

import numpy as np
import pytest
from shapely import box

from roads.build_world import LAYERS, assemble
from roads.meshing import MeshBuf
from streetscape import rail as RL, rail_pedestrian as RP
from streetscape.furniture import SurfaceTop


def ground(e, n):
    return 100 + 0.01 * np.asarray(e) + 0.002 * np.asarray(n)


def fixture(stale=False, road=None):
    source = {
        "ways": [{"osm_way": i, "coords": [[-20.0, y], [20.0, y]], "tags": {"railway": "rail"}}
                 for i, y in ((1, -2.0), (2, 2.0))],
        "nodes": [{"osm_node": i, "xy": [0.0, y], "tags": {"railway": "crossing", "crossing:barrier": "full"}}
                  for i, y in ((3, -2.0), (4, 2.0))],
    }
    entry = {"id": "test", "kind": "rail_pedestrian_crossing", "osm_nodes": [3, 5 if stale else 4],
             "axis_epsg2180": [[0.0, -6.0], [0.0, 6.0]], "width_m": 2.0}
    buf = MeshBuf()
    for a, b in ((-8, -6), (6, 8)):
        xy = np.array([[-1, a], [1, a], [1, b], [-1, b]], float)
        buf.add("paved", "sidewalk_paving", np.column_stack([xy, ground(*xy.T) + 0.08]), xy,
                [[0, 1, 2], [0, 2, 3]])
    plan = RL.Plan(source, (0, 0), box(-20, -20, 20, 20), road_poly=road, overrides=[entry])
    plan.build(buf, ground, ground, log=lambda *_: None)
    return buf, plan


def test_pedestrian_panels_fit_both_tracks_and_paving():
    buf, plan = fixture()
    before = len(buf.parts)
    RP.emit(buf, plan, ground)
    panel, = buf.parts[before:]
    assert panel.layer == "rail_crossing"
    assert not plan.report["crossings"] and not plan.report["markers"] and not plan.report["skipped"]
    row, = plan.report["pedestrian_crossings"]
    assert row["heads"] == 4 and row["paving_tie_in_samples"] == [9, 9]
    assert row["triangles"] == len(panel.T) == plan.report["triangles"]["rail_crossing"]
    surface = SurfaceTop([panel], layers=("rail_crossing",))
    for e in (-0.75, 0.0, 0.75):
        for n in (-6.0, 6.0):
            assert surface.top(e, n) == pytest.approx(ground(e, n) + 0.08)
        for axis in (-2.0, 2.0):
            for sign in (-1, 1):
                inner = axis + sign * RL.GAUGE_DEFAULT_MM / 2000
                outer = inner + sign * RL.RAIL_HEAD_W
                assert np.isnan(surface.top(e, inner - sign * 0.04))
                assert np.isnan(surface.top(e, (inner + outer) / 2))
                assert surface.top(e, inner - sign * RL.FLANGEWAY) == pytest.approx(
                    ground(e, axis) + RL.TRACK_H - RP.DECK_DROP_M)
                assert surface.top(e, outer + sign * RP.EDGE_CLEARANCE_M) == pytest.approx(
                    ground(e, axis) + RL.TRACK_H - RP.DECK_DROP_M)
    assert assemble([panel], LAYERS, 1024.0)


@pytest.mark.parametrize(("stale", "road", "reason"), [
    (True, None, "missing from the source"),
    (False, box(-1, -6, 1, -5), "overlaps a road"),
])
def test_stale_or_overlapping_override_emits_no_deck(stale, road, reason):
    buf, plan = fixture(stale, road)
    before = len(buf.parts)
    RP.emit(buf, plan, ground)
    assert len(buf.parts) == before
    assert "pedestrian_crossings" not in plan.report
    assert reason in plan.report["warnings"][-1]["why"]
