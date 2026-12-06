from types import SimpleNamespace

import numpy as np
import pytest

from roads.geom import Polyline
from roads.profile import apply_seam_crossfall
from terrain import sample


def test_south_and_east_nmt_samples_use_the_inclusive_grid():
    bbox = (780924, 591103, 780925, 591104)
    z = np.array([[np.nan, 142.0], [140.0, 141.0]])
    assert sample(z, bbox, 780924.717, 591103.0) == pytest.approx(140.717)
    assert sample(z, bbox, 780925.0, 591103.5) == pytest.approx(141.5)
    assert sample(z, bbox, 780925.0, 591103.0) == 141
    assert np.isnan(sample(z, bbox, 780925.001, 591103.0))
    assert np.isnan(sample(z, bbox, 780924.5, 591103.5))


@pytest.mark.parametrize("reverse", [False, True])
def test_seam_crossfall_prescribes_the_same_eastward_slope_in_both_chain_directions(reverse):
    p = np.array([[0, 0], [10, -5], [30, -15]], dtype=float)
    if reverse:
        p = p[::-1]
    chain = SimpleNamespace(line=Polyline(p), e=np.full(len(p), .02),
                            node_a="interior" if reverse else "cut",
                            node_b="cut" if reverse else "interior")
    chain.length = chain.line.length
    east = np.array([1., 0.])
    net = SimpleNamespace(chains=[chain], nodes={
        "cut": {"seam_u": east, "override": {"seam_crossfall": .009}},
        "interior": {},
    })
    apply_seam_crossfall(net)
    end = -1 if reverse else 0
    _, n = chain.line.frame(chain.line.s[end])
    assert chain.e[end] / (east @ n) == pytest.approx(.009)
    assert chain.e[0 if reverse else -1] == .02
