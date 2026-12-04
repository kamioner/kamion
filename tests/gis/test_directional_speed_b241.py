"""B-33 placement and KRTG agree in the original OSM travel directions."""

import geopandas as gpd
import pytest
from shapely import LineString

import roadgraph
from navgraph import build_route_graph as krtg
from roads import network
from streetscape import furniture


@pytest.mark.parametrize(("tags", "reverse_chain", "east", "west"), [
    ({"maxspeed": "60", "maxspeed:forward": "40", "maxspeed:backward": "70"}, False, 40, 70),
    ({"maxspeed": "60", "maxspeed:forward": "40", "maxspeed:backward": "70"}, True, 40, 70),
    ({"maxspeed": "60", "maxspeed:forward": "40", "maxspeed:backward": "70", "oneway": "-1"}, False, None, 70),
    ({"maxspeed": "60", "maxspeed:forward": "40 km/h"}, False, 40, 60),
    ({"maxspeed": "60", "maxspeed:forward": "30 @ (wet)", "maxspeed:backward": "70"}, False, 60, 70),
    ({"maxspeed:forward": "50"}, False, 50, None),
    ({"maxspeed": "60", "maxspeed:forward:conditional": "30 @ (wet)"}, False, 60, 60),
])
def test_sign_side_and_face_match_directed_graph(monkeypatch, tags, reverse_chain, east, west):
    node_ids = [102, 101] if reverse_chain else [101, 102]
    roads = gpd.GeoDataFrame([dict(tags, highway="secondary", osm_id=100, node_ids=node_ids,
                                   service=None, geometry=LineString([(0, 0), (160, 0)]))])
    points = gpd.GeoDataFrame(columns=["osm_id", "kind", "geometry"], geometry="geometry")
    graph = roadgraph.build(roads, points, (-20, -50, 180, 50))
    for key in ("maxspeed:forward", "maxspeed:backward"):
        if key in tags:
            assert graph["edges"][0]["attrs"][key] == {"v": tags[key], "src": "osm", "conf": "high"}
    net = network.load(graph, (0, 0))
    chain, = net.chains
    assert (chain.line.p[0, 0] > chain.line.p[-1, 0]) == reverse_chain

    placed = {}

    def record(_, position, face, codes, source, **kwargs):
        direction = 1 if position[1] < 0 else -1
        assert direction not in placed
        assert tuple(face) == pytest.approx((-direction, 0))
        placed[direction] = codes[0]

    monkeypatch.setattr(furniture, "side_surface_offset", lambda *_: (network.RURAL, 0, 0, 0))
    monkeypatch.setattr(furniture, "sign_assembly", record)
    report = {}
    furniture.speed_signs(None, net, report, set())
    assert placed == {d: f"B-33_{v}" for d, v in ((1, east), (-1, west)) if v is not None}
    assert report["speed_signs"] == len(placed)

    built = krtg.build(graph, (0, 0), [])
    parsed = krtg.parse(krtg.serialize(built))
    edge, = parsed["edges"]
    if tags.get("oneway") == "-1":
        assert edge["flags"] & krtg.F_ONEWAY
        assert edge["pts"][0][0] > edge["pts"][-1][0]
        assert (edge["maxspeed"], edge["maxspeed_src"]) == (west, 1)
        assert parsed["version"] == 2
    else:
        assert edge["pts"][0][0] < edge["pts"][-1][0]
        assert (edge["maxspeed"], edge["maxspeed_src"]) == (east, 1)
        assert edge["backward_speed"] == ((50, 0) if west is None else (west, 1))
        assert parsed["version"] == (2 if east == west else 4)
        if east != west:
            with pytest.raises(ValueError, match="KRTG v4"):
                krtg.serialize(built, version=3)
