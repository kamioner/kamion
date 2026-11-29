"""Checks a DDR curb at a shared station between two neighbouring pavements."""

from pathlib import Path
from types import SimpleNamespace
import sys

import numpy as np
from shapely.geometry import Polygon, box
from shapely.ops import unary_union

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/worldgen"))
from streetscape import paved


def main():
    # A Z change at x=8 preserves the shared station on this straight edge.
    path = box(2, 8, 14, 10)
    first = box(4.6, 7.6, 5.8, 7.97)
    second = box(9.1, 7.6, 10.3, 7.88)
    grid = np.ones((17, 17))
    grid[:, 8] += 0.025
    ground = np.full_like(grid, 0.72)
    hf = SimpleNamespace(x0=0, y1=16, step=1)
    meshes = {}

    def add(layer, material, vertices, uv, triangles, **kwargs):
        meshes[material] = unary_union([Polygon(vertices[t, :2]) for t in triangles])

    def build(neighbors):
        paved._edges(
            SimpleNamespace(add=add),
            {"id": "two-neighbors", "poly": path, "mat": "cycle_asphalt"},
            grid,
            hf,
            ground=ground,
            occupied=path.union(neighbors),
        )
        return meshes["curb_concrete"].intersection(first).area

    points = np.array([[2., 0.], [8., 0.], [14., 0.]])
    outward = np.array([[0., -1.]] * 3)
    skips = np.array([False, False])
    near = box(4.6, -0.4, 5.8, -0.03)
    far = box(9.1, -0.4, 10.3, -0.12)
    one = paved._cycle_edge_reach(points, outward, skips, near)[1]
    both = paved._cycle_edge_reach(points, outward, skips, near.union(far))[1]
    a = build(first)
    b = build(first.union(second))
    print(f"Shared station reach, one -> two neighbours: {one:.3f} -> {both:.3f} m")
    print(f"Concrete overlap with first neighbour: {a:.6f} -> {b:.6f} m2")
    assert np.isclose(one, 0.02) and np.isclose(both, 0.02)
    assert a == 0 and b == 0


if __name__ == "__main__":
    main()
