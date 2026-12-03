"""B-033: preserve parapet coordinates without new facade geometry, clear the whole bin row."""
import sys
from pathlib import Path

import numpy as np
from shapely.geometry import Polygon, box

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools" / "worldgen"))


def test_far_facade_preserves_atlas_and_wall_top_coordinates():
    from streetscape import buildings_mesh as BM, materials as MT

    start, end = np.array([0., 0.]), np.array([24., 0.])
    args = ("block", "plaster_light", start, end, np.array([0., -1.]), 24.,
            -1., 0., 32., 13., 11, 2.8, 1., "block", False)
    before, after = BM.Acc(), BM.Acc()
    runoff = (32., 14.5, 0.55)
    BM.lod1_wall(before, *args)
    BM.lod1_wall(after, *args, parapet_runoff=runoff)
    assert before.d.keys() == after.d.keys()
    assert MT.M["plaster_light__far_block"]["runoff"]
    far_count = 0
    for (layer, mat), old in before.d.items():
        new = after.d[layer, mat]
        assert len(new) == len(old)
        for (v0, t0, uv0, ro0, _), (v, t, uv, ro, _) in zip(old, new):
            np.testing.assert_array_equal(v0, v)
            np.testing.assert_array_equal(t0, t)
            np.testing.assert_array_equal(uv0, uv)
            assert ro0 is None
            if mat in ("plaster_light", "plaster_light__far_block"):
                assert (ro[:, 1] < 0).all()
                np.testing.assert_allclose((ro[:, 0] - (v[:, 0] + 27.5)) % 24, 0)
                np.testing.assert_allclose(-ro[:, 1], 1 + (32 - v[:, 2]) / 0.55)
                far_count += "__far_" in mat
            else:
                assert ro is None
    assert far_count > 0


def test_bin_row_rejects_last_lid_on_paving_fence_or_collision_plane():
    from streetscape import plots as PL

    gate = dict(m=np.array([0., 0.]), t=np.array([1., 0.]), n=np.array([0., -1.]), w=2., ph=0.1)
    plot = box(-5, 0, 5, 5)
    fence = np.array([[3., 0.7, 0.], [3.2, 0.7, 0.], [3.2, 0.7, 1.], [3., 0.7, 1.]])
    collision = [(fence[0,:2], fence[1,:2], 0., 1.)]
    paving = box(3.0, 0.7, 3.2, 0.9)
    assert PL.bin_row_position(gate, 1, 2, plot, paving, [fence], collision) is not None
    assert PL.bin_row_position(gate, 1, 3, plot, paving, [], []) is None
    assert PL.bin_row_position(gate, 1, 3, plot, Polygon(), [fence], []) is None
    assert PL.bin_row_position(gate, 1, 3, plot, Polygon(), [], collision) is None
    assert PL.bin_row_position(gate, -1, 3, plot, paving, [fence], collision) is not None
