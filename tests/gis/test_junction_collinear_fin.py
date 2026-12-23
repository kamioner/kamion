"""Regression test for collinear zero-plan fins in junction patches (dw669-wiadukt j:n5882095986)."""

from types import SimpleNamespace

import numpy as np

from roads import meshing as M
from terrain_mesh import conform as CF


def test_drop_collinear_tris_removes_n5882095986_fins_and_keeps_valid_road_tris():
    # Exact 3D vertices extracted from dw669-wiadukt chunk_1_2.glb around j:n5882095986.
    # Fins #60 and #156 are nearly collinear in plan (h2d 0.45 mm / 0.08 mm) with a 0.218 m Z dip at C,
    # standing 6.899 m above the lower road cutting in terrain_walls QA.
    V = np.array([
        [-518.7852, 302.5622, 149.3787],  # 0: QA point (6.899 m above zc=142.480)
        [-519.5197, 302.4059, 149.1610],  # 1: C (-0.218 m dip)
        [-510.5992, 304.3048, 149.3787],  # 2: QA point (0.251 m above zc=149.127)
        [-520.1495, 302.2718, 149.3787],  # 3
        [-522.8781, 301.6909, 149.3787],  # 4
        [-519.4490, 302.1060, 149.1630],  # 5: valid road neighbor south
        [-519.6660, 303.0230, 149.1580],  # 6: valid road neighbor north
    ])
    T = np.array([
        [0, 1, 2],  # fin #60: h2d ~ 0.45 mm
        [3, 4, 1],  # fin #156: h2d ~ 0.08 mm
        [5, 0, 1],  # valid road tri
        [6, 3, 1],  # valid road tri
    ])

    # Before filtering: terrain_walls flags the vertical fins as a 6.899 m wall over the cutting.
    hf = SimpleNamespace(x0=-530.0, y1=310.0)
    zc = np.full((20, 25), 142.480)
    zc[:, 19:] = 149.127  # east edge near (-510.6, 304.3)
    part_before = SimpleNamespace(layer="road", mat="road_asphalt", src="j:n5882095986", V=V, T=T)
    walls_before = CF.terrain_walls([part_before], zc, hf)
    assert walls_before["count"] >= 1
    assert walls_before["max_m"] > 6.0

    # After filtering: both collinear fins are dropped, both real road triangles survive.
    T_clean = M._drop_collinear_tris(V[:, :2], T)
    np.testing.assert_array_equal(T_clean, T[2:])
    part_after = SimpleNamespace(layer="road", mat="road_asphalt", src="j:n5882095986", V=V, T=T_clean)
    walls_after = CF.terrain_walls([part_after], zc, hf)
    assert walls_after["count"] == 0
    assert walls_after["max_m"] == 0.0


def test_drop_collinear_tris_handles_empty_array():
    empty = np.zeros((0, 3), dtype=int)
    pts = np.zeros((0, 2))
    assert len(M._drop_collinear_tris(pts, empty)) == 0
