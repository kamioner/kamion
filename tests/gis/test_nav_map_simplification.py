"""Regression coverage for B-382 in the KNAV geometry baker."""

import importlib.util
from pathlib import Path

import pytest


ROOT = Path(__file__).resolve().parents[2]
SPEC = importlib.util.spec_from_file_location("build_nav_map", ROOT / "tools/ui/build_nav_map.py")
NAV = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(NAV)


@pytest.mark.parametrize(
    ("points", "expected"),
    [
        ([(0, 0), (20, 0), (10, 0)], [(0, 0), (20, 0), (10, 0)]),
        ([(0, 0), (-10, 0), (10, 0)], [(0, 0), (-10, 0), (10, 0)]),
        ([(0, 0), (5, 0), (10, 0)], [(0, 0), (10, 0)]),
        ([(0, 0), (10.5, 0), (10, 0)], [(0, 0), (10, 0)]),
        ([(0, 0), (0, 0), (5, 0), (10, 0), (10, 0)], [(0, 0), (10, 0)]),
        ([(0, 0), (20, 0), (0, 0)], [(0, 0), (20, 0), (0, 0)]),
        ([(0, 0), (0, 0), (0, 0)], [(0, 0), (0, 0)]),
    ],
)
def test_road_simplification(points, expected):
    assert NAV.dp(points, 0.6) == expected


def test_building_ring_simplification_and_triangulation():
    # The baker strips the closing duplicate from the GeoJSON ring before dp_ring.
    closed = [(0, 0), (5, 0), (10, 0), (10, 6), (0, 6), (0, 0)]
    ring = NAV.dp_ring(closed[:-1], 0.4)
    assert ring == [(0, 0), (10, 0), (10, 6), (0, 6)]
    triangles = NAV.ear_clip(ring)
    assert len(triangles) == 2
    areas = [NAV.area2([ring[i] for i in triangle]) / 2 for triangle in triangles]
    assert all(area > 0 for area in areas)
    assert sum(areas) == 60
