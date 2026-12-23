"""Regression for the DW669 apron. All dimensions in the synthetic scene are test fixtures."""

from types import SimpleNamespace

import numpy as np
import pytest
from shapely.geometry import Polygon, box

from roads.meshing import MeshBuf
from streetscape import paved


@pytest.mark.parametrize("join", [False, True])
def test_yard_join_matches_road_on_visual_and_collision_mesh(join):
    source = {"osm": {"areas": []}, "bdot10k": {"OT_PTPL_A": [], "OT_KUKO_A": [], "OT_SKRP_L": []}}
    road = box(-10, -5, 10, 0)
    area = {
        "id": "test",
        "kind": "paved_area",
        "material": "yard_asphalt",
        "polygon_epsg2180": [[-5, -1], [5, -1], [5, 8], [-5, 8]],
        "park_flush": True,
        "keep_clear": join,
        "join_road": join,
    }
    items = paved.collect(source, (0, 0), [area], [], road, Polygon(), {})
    assert len(items) == 1
    assert items[0].get("keep_clear", False) is join
    buf = MeshBuf()
    grid = np.zeros((31, 31))
    hf = SimpleNamespace(x0=-15, y1=15, z=grid)
    top = SimpleNamespace(top=lambda x, y: 0.38 if abs(y) < 1e-6 else np.nan)
    paved.build_meshes(buf, items, grid, hf, roads_poly=road, road_surface=top)
    assert {part.layer for part in buf.parts} == {"collision", "paved"}
    for part in buf.parts:
        seam = part.V[part.V[:, 1] < 0.08, 2]
        assert len(seam) >= 2
        np.testing.assert_allclose(seam, 0.38 if join else 0)
        np.testing.assert_allclose(part.V[part.V[:, 1] > 4, 2], 0)
