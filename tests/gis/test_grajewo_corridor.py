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
