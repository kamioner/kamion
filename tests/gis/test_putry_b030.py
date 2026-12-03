"""B-030: the two P-21 fields and the lane wear at the Andersa exit to Putry."""

import numpy as np
import pytest
from shapely.geometry import Polygon

from roads import meshing, pipeline


REGION = "bialystok-industrial-c"
LINK_EDGE = "w606396463:2840742308-2840742310"


@pytest.mark.unit
def test_s1440_band_stops_at_the_chevrons():
    fields = {o["id"]: o for o in pipeline.load_overrides(REGION) if o.get("kind") == "painted_zone"}
    band = Polygon(fields["s1440-diverge-p21-band"]["polygon_en"])
    nose = Polygon(fields["s1440-diverge-p21"]["polygon_en"])
    assert band.is_valid and nose.is_valid
    assert band.touches(nose)
    assert band.intersection(nose).area == 0


@pytest.mark.unit
def test_putry_link_wear_uses_the_single_lane_even_when_chain_middle_has_two():
    net, _, _, _ = pipeline.build_network(REGION, seam_taper=False)
    chain = next(c for c in net.chains if any(edge == LINK_EDGE for edge, _ in c.edges))
    middle = chain.section(chain.length / 2, net.sec_list)
    assert middle.lanes == 2
    link = net.sections[LINK_EDGE]
    assert link.lanes == 1 and link.lane_follow

    st = np.array([chain.length / 2, chain.length - 20, chain.length - 5])
    hw = chain.hw_at(st)
    lat = hw[:, None] * np.array([-0.5, 0.0, 0.5])
    old_coord = middle.lane_coord(lat, hw[:, None])
    coord = meshing._follow_single_lane_wear(chain, net.sec_list, st, lat, old_coord.ravel()).reshape(lat.shape)

    np.testing.assert_array_equal(coord[0], old_coord[0])
    np.testing.assert_allclose(coord[1:] % 1, [[0.25, 0.5, 0.75]] * 2)
