"""Continuity of the DK65 control route and clipped roads on the Grajewo tiles."""
import json
from pathlib import Path

import pytest
import yaml

REGIONS = Path(__file__).resolve().parents[2] / "Data" / "Regions"


def boundary(tile, axis, coordinate, endpoint):
    directory = REGIONS / f"dk65-grajewo-{tile}"
    graph = json.loads((directory / "roads.graph.json").read_bytes())
    route = json.loads((directory / "route_start.json").read_bytes())
    origin = yaml.safe_load((directory / "region.yaml").read_bytes())["origin"]
    east, north = route["points_en"][endpoint]
    crossings = sorted(
        (edge["osm_way"], point[1 - axis])
        for edge in graph["edges"]
        for point in (edge["geometry"][0], edge["geometry"][-1])
        if point[axis] == coordinate
    )
    return crossings, (origin["x"] + east, origin["y"] + north)


@pytest.mark.parametrize("tile", range(19, 23))
def test_grajewo_boundary(tile):
    # The corridor leaves westwards at 19 and 22, northwards at 20 and 21.
    bbox = json.loads((REGIONS / f"dk65-grajewo-{tile}" / "roads.graph.json").read_bytes())["bbox"]
    axis, coordinate = (0, bbox[0]) if tile in (19, 22) else (1, bbox[3])
    outgoing, end = boundary(tile, axis, coordinate, -1)
    incoming, start = boundary(tile + 1, axis, coordinate, 0)
    assert outgoing and outgoing == incoming
    assert end == pytest.approx(start, rel=0, abs=0.001)  # route export precision in metres


def test_grajewo_turns_follow_chain_direction():
    from roads import network

    graph = json.loads((REGIONS / "dk65-grajewo-23/roads.graph.json").read_bytes())
    net = network.load(graph, graph["bbox"][:2])
    for eid, turns, forward in [
        ("w1162758538:9530545077-1846170585", ["left", "through;right"], False),
        ("w442591048:6853408019-6853408016", ["left", "through"], True),
    ]:
        chain = next(c for c in net.chains if eid in dict(c.edges))
        assert dict(chain.edges)[eid]
        sec = net.sections[eid]
        assert (sec.turn_fwd if forward else sec.turn_bwd) == turns
        assert (sec.lanes_fwd if forward else sec.lanes_bwd) == len(turns)
        assert (sec.turn_bwd if forward else sec.turn_fwd) is None


def test_yard_batter_keeps_cross_slope_on_short_edges():
    import numpy as np
    from streetscape.paved import _yard_offsets

    ring = np.array([[0, 0], [20, 0], [20, 1], [0, 1], [0, 0]], dtype=float)
    for points in (ring, ring[::-1]):
        offsets = _yard_offsets(points)
        np.testing.assert_allclose(offsets[0], offsets[-1])
        for i, span in enumerate(np.diff(points, axis=0)):
            normal = np.array([span[1], -span[0]]) / np.linalg.norm(span)
            np.testing.assert_allclose(offsets[i:i + 2] @ normal, 1)
