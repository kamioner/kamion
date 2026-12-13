"""B-004: synthetic carriageways and source trees, independent of region data."""

import pytest

from validate import common, overlaps


@pytest.mark.parametrize("reverse_order", [False, True])
@pytest.mark.parametrize("reverse_south", [False, True])
@pytest.mark.parametrize("reverse_north", [False, True])
def test_tree_in_carriageway_independent_of_edge_order_and_direction(
    reverse_order, reverse_south, reverse_north
):
    world = common.World(region_id="synth", origin=(0.0, 0.0))
    for name, northing, reverse in (("south", -5.0, reverse_south), ("north", 5.0, reverse_north)):
        coords = [[-20.0, northing], [20.0, northing]]
        if reverse:
            coords.reverse()
        world.edges.append({"id": name, "coords": coords, "width_m": 6.0})
    if reverse_order:
        world.edges.reverse()

    world.trees = [
        {"id": "canopy:median", "e": 0.0, "n": 0.0, "r": 1.0},
        {"id": "canopy:inside", "e": 4.0, "n": 6.0, "r": 1.0},
    ]

    assert {(f.id, f.category) for f in overlaps.check(world)} == {
        ("canopy:inside", "tree_source_in_carriageway")
    }
