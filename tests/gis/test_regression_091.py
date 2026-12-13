"""B-091: radial foreshortening of distant landmarks on Low."""

import math

import pytest


@pytest.mark.parametrize("azimuth", range(0, 360, 15))
def test_low_foreshortening_preserves_azimuth_and_radius(azimuth):
    from streetscape import far_field as FF

    radius = 4200.0
    angle = math.radians(azimuth)
    east, north = math.sin(angle), math.cos(angle)
    # Collapse the tile to the observer so every ray starts at the same border point.
    e, n, raw, effective = FF.foreshorten_point(radius * east, radius * north, half=0.0)

    distance = math.hypot(e, n)
    assert raw == pytest.approx(radius)
    assert effective == pytest.approx(FF.foreshorten_dist(radius))
    assert distance == pytest.approx(effective)
    assert 0.0 < distance <= 660.0  # Low cameraFarClip is 900 m.
    assert (e / distance, n / distance) == pytest.approx((east, north))
