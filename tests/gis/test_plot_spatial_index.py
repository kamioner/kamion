"""Regression checks for the spatial candidate filters in plot planning."""
import sys
from pathlib import Path
from types import SimpleNamespace

import shapely

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools" / "worldgen"))
from streetscape import plots  # noqa: E402


def test_isolated_plots_do_not_union_or_measure_the_whole_tile(monkeypatch):
    houses = [{"id": str(x), "poly": shapely.box(x, 0, x + 10, 10)} for x in range(-1200, 1200, 100)]
    obstacles = [shapely.box(x, 100, x + 5, 105) for x in range(-1200, 1200, 100)]
    union = shapely.unary_union
    distance = shapely.geometry.base.BaseGeometry.distance
    calls = []

    def local_union(items, *args, **kwargs):
        assert len(items) == 1
        return union(items, *args, **kwargs)

    def local_distance(a, b):
        calls.append(1)
        return distance(a, b)

    monkeypatch.setattr(shapely, "unary_union", local_union)
    monkeypatch.setattr(shapely.geometry.base.BaseGeometry, "distance", local_distance)
    result = plots.plan(houses, shapely.box(-1500, -20, 1500, -15), obstacles)
    assert len(result) == len(houses)
    assert len(calls) <= 4 * len(houses)


def test_gate_chain_candidates_keep_boundary_and_input_order():
    def chain(y):
        return SimpleNamespace(meta={}, line=SimpleNamespace(p=[(-10, y), (10, y)]))

    chains = [chain(25), chain(25.01), chain(-25), chain(0)]
    index = plots._GateChains(SimpleNamespace(chains=chains))
    assert list(index.nearby((0, 0))) == [chains[0], chains[2], chains[3]]
