"""Synthetic local metre fixtures only (WORKING_VALUE)."""

import shapely as sg

from tools.tilelab.wave25_b620 import Intrusion, compare_fences

YARD = sg.box(0, 0, 10, 10)
NOTCH = sg.Polygon([(0, 0), (2, 0), (5, 4), (8, 0), (10, 0), (10, 10), (0, 10)])
GATE = sg.box(8, -1, 9, 1)
LANE = sg.box(4, -2, 6, 2)


def test_cut_concave_corner_and_reverse():
    result = compare_fences(620, NOTCH, YARD, GATE, LANE)
    assert result.before == ()
    assert result.new == result.after == (
        Intrusion(620, ((0, 0), (10, 0)), (4, 0), (6, 0), 2),
    )
    assert compare_fences(620, NOTCH.reverse(), YARD.reverse(), GATE, LANE) == result


def test_gate_clear_and_partial():
    clear = compare_fences(620, NOTCH, YARD, sg.box(3, -1, 7, 1), LANE)
    assert not clear.after and not clear.new
    gate = sg.LineString([(4.5, 0), (5.5, 0)])
    split = compare_fences(620, NOTCH, YARD, gate, LANE)
    assert [i.length_m for i in split.new] == [0.5, 0.5]


def test_old_collision_survives_vertex_removal():
    old = sg.Polygon([(0, 0), (5, 0), (10, 0), (10, 10), (0, 10)])
    result = compare_fences(620, old, YARD, GATE, LANE)
    assert sum(i.length_m for i in result.before) == result.after[0].length_m == 2
    assert not result.new


def test_same_length_elsewhere_is_new():
    result = compare_fences(620, sg.box(0, 1, 10, 10), YARD, GATE, LANE)
    assert result.before[0].length_m == result.new[0].length_m == 2


def test_boundary_run_and_point_contact():
    for lane, contact in [
        (sg.box(4, -2, 6, 0), sg.LineString([(4, 0), (6, 0)])),
        (sg.Polygon([(4, -2), (6, -2), (5, 0)]), sg.Point(5, 0)),
    ]:
        result = compare_fences(620, NOTCH, YARD, GATE, lane)
        assert not result.after and not result.new
        assert result.touches_after.equals(contact)
