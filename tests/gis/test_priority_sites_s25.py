"""Regression tests for the production priority-site filter."""
from types import SimpleNamespace

import numpy as np
import pytest
import shapely

from test_znaki_naprawa_s25 import _make_chain, _make_net
from roads import network
from streetscape import furniture as F
from streetscape.priority_sites import PrioritySites


@pytest.mark.parametrize("dn", [1, -1])
def test_upstream_right_of_crossing_with_flare(dn):
    c, sec = _make_chain("in", (0., 0.), (100., 0.), dirn=dn)
    network.assign_sides(_make_net([(c, sec)]), [], built_up=True)
    s = 50.
    c.meta["crossings"] = [s - 5 * dn]
    roads = shapely.STRtree([shapely.box(0, -3, 100, 3), shapely.box(38, -7, 62, 7)])
    sites = PrioritySites(roads, [], [], [])
    pl = F.Placer(lambda e, n: np.zeros(np.shape(e)))
    p, face, _, station = sites.find(pl, c, s, dn, "osm:node/1")
    assert 12 < (s - station) * dn <= 25
    assert dn * p[1] < -3 and face[0] * dn < 0
    assert not any(sites.conflicts(shapely.Point(p), .95))


@pytest.mark.parametrize("block", ["asphalt", "junction", "island"])
def test_no_site_and_reject_moved_post(block):
    c, sec = _make_chain("in", (0., 0.), (100., 0.), dirn=1)
    network.assign_sides(_make_net([(c, sec)]), [], built_up=True)
    area = shapely.box(0, -9, 100, 9)
    j = SimpleNamespace(boundary=[(xy, None) for xy in area.exterior.coords])
    roads = [shapely.box(0, -3, 100, 3)]
    sites = PrioritySites(shapely.STRtree(roads + ([area] if block == "asphalt" else [])),
                          [j] if block == "junction" else [],
                          [SimpleNamespace(poly=area)] if block == "island" else [], [])
    pl = F.Placer(lambda e, n: np.zeros(np.shape(e)))
    assert sites.find(pl, c, 50., 1, "osm:node/1") is None
    with pytest.raises(AssertionError):
        sites.verify([dict(p=k, src="rule:minor", e=50., n=-4.) for k in ("sign_post", "plate_B-20")])


def test_custom_priority_on_island_keeps_only_independent_d1():
    from streetscape import gate3_landmarks as G3
    overrides = [dict(kind="gate3_sign", id=sid, parts=[{"face": f} for f in faces],
                      at_en=[0., 0.], travel_bearing_deg=0)
                 for sid, faces in [("single", ["A-7", "C-12"]), ("mixed", ["D-1", "A-7"])]]
    pl = F.Placer(lambda e, n: np.zeros(np.shape(e)))
    pl.priority = PrioritySites(shapely.STRtree([]), [], [SimpleNamespace(poly=shapely.box(-1,-1,1,1))],
                                [], overrides)
    rep = G3.build(pl, None, {"nodes": []}, overrides, np.zeros(2), {}, {})
    assert rep["priority_excluded"] == ["single"]
    assert pl.priority.dropped == ["override:single", "override:mixed"]
    assert [s["id"] for s in rep["signs"]] == ["mixed"]
    assert pl.items[0]["p"] == "sign_g3_" + G3.assembly_key([{"face": "D-1"}], "galv", F.S.SIGN_H_MIN)
    pl.priority.verify(pl.items)
