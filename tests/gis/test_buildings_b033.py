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

def test_approach_profiles():
    from types import SimpleNamespace
    from roads.meshing import MeshBuf
    from roads import standards as S
    from streetscape import buildings_mesh as BM, paved as PV, plots as PL

    # approaches.csv: sill and terrain at the step front. Flat sampled grid,
    # 8 m walk and sidewalk elevation are synthetic WORKING_VALUE controls.
    for sill, ground in [(131.35012955, 131.57998947), (128.12255747, 126.43987604),
                         (None, 129.23069995), (130., 130.)]:
        road, house = box(-5, -2, 5, 0), box(-4, 8, 4, 14)
        p, n = np.array([0., 8.]), np.array([0., -1.])
        step = dict(p=p, n=n, front=p + n * PL.STEP_ZONE_M[1])
        wicket = dict(m=np.array([0., 1.]), n=n)
        plot = dict(id="lot", poly=box(-5, 1, 5, 15), foot=house, house_polys=[house],
                    houses=["house"], steps=[step], lay=dict(gate=None, wicket=wicket, wickets=[]))
        plan = dict(plots=[plot], roads_poly=road)
        items = PL.paved_items(plan, road, house, [])
        drive, = [i for i in items if i["mat"] != "plot_lawn"]
        buf = MeshBuf()
        if sill is not None:
            acc = BM.Acc()
            BM.wall_with_openings(acc, "buildings", "plaster_light", np.array([-4., 8.]),
                                  np.array([1., 0.]), n, 8., 124., 137.,
                                  [(3.5, 4.5, sill, sill + 2.25, .15, "door", "door")])
            acc.flush(buf, "house")
        sidewalk = ground if sill is None or sill == ground else ground + .1  # WORKING_VALUE
        PV.build_meshes(buf, [drive], np.full((20, 20), ground - S.PAVED_LIFT),
                        SimpleNamespace(x0=-10, y1=15), roads_poly=road,
                        road_surface=SimpleNamespace(top=lambda x, y: sidewalk))
        PL._grade_approaches(buf, plan)
        visible, collider = [part for part in buf.parts if part.src == drive["id"]]
        np.testing.assert_array_equal(visible.V, collider.V)
        x, y, z = visible.V.T
        target = ground if sill is None else sill
        print("profile", sill, sorted(set(zip(y.tolist(), z.tolist()))),
              "gaps XY/Z", 8-y.max(), max(abs(z[y == y.max()]-target)),
              y.min(), max(abs(z[y == y.min()]-sidewalk)))
        assert abs(y.min()) <= PV.EDGE_TOL_XY_M
        assert abs(y.max() - 8) <= PV.EDGE_TOL_XY_M
        np.testing.assert_allclose(z, sidewalk + (target-sidewalk)*y/8, atol=PV.EDGE_TOL_Z_M, rtol=0)
