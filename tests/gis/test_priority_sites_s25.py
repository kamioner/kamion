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
