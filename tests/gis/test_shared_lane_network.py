"""B-242. Test the cross-section with both shared attributes present at the graph boundary."""

import pytest

from roadgraph import edge_attrs
from roads.markings import lane_layout
from roads.network import edge_section


def section(**changes):
    tags = {"highway": "secondary", "lanes": "3", "lanes:forward": "1", "lanes:backward": "1",
            "lanes:both_ways": "1", "turn:lanes:both_ways": "left",
            "turn:lanes:forward": "through;right", "turn:lanes:backward": "through"}
    tags.update(changes)
    attrs = edge_attrs(tags, 100)
    # roadgraph currently omits these OSM keys.
    for key in ("lanes:both_ways", "turn:lanes:both_ways"):
        if tags[key] is not None:
            attrs[key] = {"v": tags[key], "src": "osm", "conf": "high"}
    return edge_section({"id": "w42:1-2", "attrs": attrs})


def test_way_42_preserves_width_and_both_directional_p8_inputs():
    sec = section()
    base = section(**{"lanes:both_ways": None, "turn:lanes:both_ways": None})
    assert (sec.lanes, sec.width, sec.lane_w) == (3, base.width, base.lane_w)
    assert (sec.lanes_fwd, sec.lanes_bwd, sec.lanes_both_ways) == (1, 1, 1)
    assert sec.turn_both_ways == ["left"]
    assert (sec.turn_fwd, sec.turn_bwd) == (["through;right"], ["through"])
    _, _, centres = lane_layout(sec, sec.width / 2, 1)
    assert len(centres["fwd"]) == len(sec.turn_fwd) == 1
    assert len(centres["bwd"]) == len(sec.turn_bwd) == 1


@pytest.mark.parametrize("changes, expected", [
    ({"lanes:forward": None, "lanes:backward": None}, (1, 1, 1)),
    ({"lanes": "4", "lanes:forward": None, "lanes:backward": "2"}, (1, 2, 1)),
    ({"lanes": "4", "lanes:backward": None}, (1, 2, 1)),
    ({"lanes:both_ways": None}, (2, 1, 0)),
    ({"lanes:both_ways": "bogus"}, (2, 1, 0)),
    ({"lanes:both_ways": "2"}, (2, 1, 0)),
    ({"lanes": "4"}, (2, 2, 0)),
    ({"oneway": "yes"}, (3, 0, 0)),
])
def test_partition_or_legacy_fallback(changes, expected):
    sec = section(**changes)
    assert (sec.lanes_fwd, sec.lanes_bwd, sec.lanes_both_ways) == expected
    assert sec.lanes == sum(expected)
    assert sec.turn_both_ways == ["left"]
    assert "left" not in (sec.turn_fwd or [])
