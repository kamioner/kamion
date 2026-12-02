"""Offline geometry regressions for wave 19 terrain and pavement fits."""

from types import SimpleNamespace

import numpy as np
import pytest
import shapely

from roads import standards as S
from roads.meshing import MeshBuf
from roads.network import RURAL
from streetscape import furniture as FU, paved as PV, plots as PLT
from terrain_mesh import conform as CF


def _grade(**kwargs):
    return {"id": "test", "kind": "terrain_grade", "sigma_m": 2.0, "feather_m": 8.0,
            "polygon_en": [[12, 12], [35, 12], [35, 35], [12, 35]], **kwargs}


def test_local_grade_softens_the_field_step_without_moving_protected_ground():
    j, i = np.indices((50, 50))
    ground = 100.0 + 1.3 * (i >= 24) + 0.02 * j
    hf = SimpleNamespace(z=ground, x0=0, y1=49)
    keep = (j == 9) | (j == 10)
    out = CF.feather_grades(ground, hf, [_grade()], keep)
    assert np.abs(np.diff(ground[26])).max() == pytest.approx(1.3)
    assert np.abs(np.diff(out[26])).max() < 0.4
    np.testing.assert_array_equal(out[keep], ground[keep])
    np.testing.assert_array_equal(out[[0, -1]], ground[[0, -1]])
    assert out[26, 19] < out[26, 29]
    with pytest.raises(ValueError, match="invalid terrain grade"):
        CF.feather_grades(ground, hf, [_grade() | {"sigma_m": 0}], keep)


def test_paving_grade_smooths_the_ddr_bump_on_the_shared_height_grid():
    ground = np.full((50, 50), 128.0)
    ground[20:23, 23:26] += 1.4
    hf = SimpleNamespace(z=ground, x0=0, y1=49)
    road = np.full_like(ground, -np.inf)
    road[:, 12] = 128.0
    rmask = np.isfinite(road)
    ddr = np.zeros_like(rmask)
    ddr[:, 23:26] = True
    before = PV.paved_heights(hf, road, rmask, ddr)
    after = PV.paved_heights(hf, road, rmask, ddr, [_grade(paving=True)])
    assert np.nanmax(after) - 128 < 0.75 * (np.nanmax(before) - 128)
    assert np.array_equal(np.isfinite(after), ddr)
    np.testing.assert_array_equal(PV.paved_heights(hf, road, rmask, ddr, [_grade()]), before)
    # Road cuttings request the full grid before limiting the slope of their path planes.
    cutting_input = PV.paved_heights(hf, road, rmask, None, [_grade(paving=True)])
    assert np.isfinite(cutting_input).all()
    np.testing.assert_array_equal(cutting_input[ddr], after[ddr])


def test_rural_crossing_fills_the_dip_and_uses_the_same_height_for_its_edge():
    carriage = shapely.box(-10, -5, 10, 0)
    roads = shapely.box(-10, -5, 10, 5)
    gate = {"m": np.array([0., 6.]), "n": np.array([0., -1.]), "w": 3.5}
    plot = {"lay": {"gate": gate}, "access": {"kind": RURAL, "d_cw": 6.}}
    # Road crown and apron at 100 m, a ditch in the road-side profile dips 0.8 m.
    surf = SimpleNamespace(top=lambda e, n: 100.0 - 0.8 * max(0., 1 - abs(n - 2.5)))
    buf = MeshBuf()
    assert PLT._verge_overlay(buf, plot, surf, "drive", lambda q: 99.3, roads, carriage,
                              paving_zf=lambda q: 100.0) == 1
    top, edge = buf.parts
    assert top.V[:, 2].min() >= 100.0
    assert np.min(top.V[:, 1]) > 0.0
    assert edge.mat == "curb_concrete"
    # Every boundary station in the restraint must follow the actual ruled paving.
    top_of = FU.SurfaceTop([top], layers=(PLT.GROUND_LAYER,))
    z = np.array([top_of.top(e, n) for e, n, _ in edge.V])
    lip = np.isfinite(z)
    assert lip.any()
    assert np.all(np.abs(edge.V[lip, 2] - z[lip]) <= S.EDGING_H + 1e-5)


@pytest.mark.parametrize("reverse", [False, True])
def test_terminal_profile_ignores_ruts_between_rail_and_tip(reverse):
    x = np.arange(18, dtype=float)
    p = np.column_stack([x, np.zeros_like(x)])
    if reverse:
        p = p[::-1]
    ends = (not reverse, reverse)

    def profile(ruts):
        buf = MeshBuf()
        ground = lambda e, n: 100.0 - 0.4 * (e == 0) - ruts * ((e == 1) | (e == 3))
        FU.guardrail(FU.Lin(buf, ground), p, np.full(len(p), 100.0), "test", term=ends)
        beam = np.concatenate([part.V for part in buf.parts if part.mat == "barrier_steel"])
        stations = np.unique(beam[:, 0])
        heights = [beam[beam[:, 0] == s, 2].max() for s in stations]
        return np.interp(x[:5], stations, heights)

    expected = profile(0.0)
    np.testing.assert_array_equal(profile(0.8), expected)
    assert expected[0] == pytest.approx(99.6 + S.GUARDRAIL_TERMINAL_END_TOP)
    assert expected[-1] == pytest.approx(100.0 + S.GUARDRAIL_H)
    assert np.all(np.diff(expected) > 0)
    assert expected[-1] - expected[-2] < expected[-2] - expected[-3]
