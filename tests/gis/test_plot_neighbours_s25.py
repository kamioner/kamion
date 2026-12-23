import sys
from pathlib import Path

import shapely
from shapely.geometry import box

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/worldgen"))
from streetscape.plots import _near_indices


def test_plot_neighbours_keep_source_order_duplicates_and_strict_cutoff():
    origin = box(0, 0, 1, 1)
    polys = [box(x, 0, x + 1, 1) for x in (31, 40, -2, 41, 30, -2, 0, 100)]
    for radius in (30, 40):
        ids = _near_indices(shapely.STRtree(polys), origin, radius)
        assert ids == [i for i, p in enumerate(polys) if p.distance(origin) < radius]
        assert _near_indices(shapely.STRtree([]), origin, radius) == []
