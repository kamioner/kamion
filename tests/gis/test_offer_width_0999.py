"""Offer widths are opt-in and use the D94 clearance budget."""
from types import SimpleNamespace

import numpy as np
import pytest

from roads import markings, network as N


def section(oneway=False, lanes=2):
    return N.EdgeSection("test", "service", "D", oneway, lanes, lanes if oneway else 1,
                         0 if oneway else 1, 2.5, 0., 2.5 * lanes, "test", "test",
                         False, 0, False, None, None, None)


def route(sec):
    net = SimpleNamespace(sections={"test": sec}, overrides_applied=[], overrides_stale=[])
    N.apply_edge_overrides(net, {}, [{"id": "test", "target": {"edge": "test"}, "set": {"offer_route": True}}])
    return net


def test_only_offer_gets_floor():
    sec = section()
    net = route(sec)
    net.sections["ordinary"] = other = section()
    N.gameplay_widen(net, 0)
    assert sec.width == 5
    N.gameplay_widen(net, .25)
    N.gameplay_widen(net, .25)
    assert (sec.width, sec.lane_w, other.width) == (6.5, 3.25, 5.5)


def test_partial_clearance(monkeypatch):
    sec = section()
    net = route(sec)
    monkeypatch.setattr(N, "widening_clearance", lambda *_: {"test": [0., .8]})
    N.gameplay_widen(net, .25, {})
    assert sec.width == 5.8
    assert sec.center_offset == -.4
    assert sec.provenance["gameplay_widen_limited_m"] == .7


def test_lane_gain():
    sec = section(True, 3)
    N.gameplay_widen(route(sec), .25)
    for hw, n in [(4.49, 2), (4.5, 3)]:
        _, bounds, centres = markings.lane_layout(sec, hw, 1)
        assert len(centres["fwd"]) == n
        assert min(-np.diff([hw, *bounds, -hw])) >= 3 - 1e-8
        assert sec.lanes == 3


@pytest.mark.parametrize("dirn", [1, -1])
@pytest.mark.parametrize("hw", [4.0, 4.49, 4.5, 5.0, 5.25])
def test_taper_lines_separate_lane_centres_both_ways(dirn, hw):
    """A reversed one-way edge had its lines laid out from the right gutter and its centres from the left one."""
    sec = section(True, 3)
    N.gameplay_widen(route(sec), .25)
    assert sec.offer_taper()
    _, bounds, centres = markings.lane_layout(sec, hw, dirn)
    fwd = centres["fwd"]
    assert len(bounds) == len(fwd) - 1
    for line, a, b in zip(bounds, fwd, fwd[1:]):
        assert line == pytest.approx((a + b) / 2)
    # same lines painted at another half-width inside the lane count
    for k, line in enumerate(bounds):
        moved = markings.follow_edge(sec, line, hw, hw, dirn)
        assert moved == pytest.approx(line)
        other = markings.follow_edge(sec, line, hw, 5.25, dirn)
        assert other == pytest.approx(dirn * (5.25 - sec.edge_strip - (k + 1) * sec.lane_w_at(5.25)))


def test_limited_widening_keeps_all_lanes(monkeypatch):
    sec = section(True, 2)
    net = route(sec)
    monkeypatch.setattr(N, "widening_clearance", lambda *_: {"test": [0., .2]})
    N.gameplay_widen(net, .25, {})
    assert (sec.width, sec.lane_w) == (5.2, 2.6)
    assert sec.lanes_at(2.6) == 2
    assert sec.lane_w_at(2.6) == pytest.approx(2.6)
def test_paint_runs_at_lane_gain_and_section_boundary():
    sec = section(True, 3)
    N.gameplay_widen(route(sec), .25)
    assert markings.lane_run_cuts([0, 0, 0, 1], [4.1, 4.5, 4.6, 3.0], [sec, section()]) == [0, 1, 3, 4]


def test_recover_normal_d94_at_junction(monkeypatch):
    sec = section()
    net = route(sec)
    sec.provenance["offer_taper_end"] = [.75, .85]
    monkeypatch.setattr(N, "widening_clearance", lambda *_: {"test": [0., 2.]})
    N.gameplay_widen(net, .25, {})
    assert sec.width_profile[-1] == (1., 5.5)
    assert sec.center_offset_profile[-1] == (1., -.25)
    assert sec.lane_w_at(2.75) == 2.75
