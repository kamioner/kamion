"""D67 authored speed must cross tile seams and yield to OSM evidence."""
import geopandas as gpd
import pytest
from shapely import LineString

import osm_extract
import roadgraph
from navgraph import build_route_graph
from roads import network
from streetscape import furniture


DK65 = {"highway": "primary", "ref": "65", "lanes": "2", "bridge": "yes"}
WAY = 272699573


def test_authored_speed_reaches_both_tile_graphs_and_gps(monkeypatch):
    roads = gpd.GeoDataFrame([
        dict(DK65, osm_id=WAY, node_ids=[101, 102], service=None,
             geometry=LineString([(0, 100), (240, 100)]))
    ])
    points = gpd.GeoDataFrame(columns=["osm_id", "kind", "geometry"], geometry="geometry")
    overrides = roadgraph.load_authored_speeds()
    assert overrides[WAY]["confidence"] == "WORKING_VALUE"
    for bbox in [(-10, 0, 120, 200), (120, 0, 250, 200)]:
        before = roadgraph.build(roads, points, bbox)
        after = roadgraph.build(roads, points, bbox, authored_speeds=overrides)
        assert before["nodes"] == after["nodes"]
        edge, = after["edges"]
        assert before["edges"][0]["id"] == edge["id"]
        assert before["edges"][0]["attrs"]["maxspeed"]["v"] == 50
        assert edge["attrs"]["maxspeed"] == {"v": 90, "src": "authored_override", "conf": "low"}
        assert "maxspeed" in edge["low_confidence"]
        binary = build_route_graph.build(after, (0, 0), [])
        parsed, = build_route_graph.parse(build_route_graph.serialize(binary))["edges"]
        assert parsed["maxspeed"] == 90 and parsed["maxspeed_src"] == 0

        net = network.load(after, (0, 0))
        # Exercise the speed source guard even if the sampled sign station is off the deck.
        chain, = net.chains
        chain.bridge[:] = False
        monkeypatch.setattr(furniture, "side_surface_offset", lambda *_: ("rural", 0.0, 0.0, 0.0))
        monkeypatch.setattr(furniture, "sign_assembly", lambda *args, **kwargs: None)
        report, codes = {}, set()
        furniture.speed_signs(None, net, report, codes)
        assert report["speed_signs"] == 0
        assert not codes
        net.sec_list[0].maxspeed_src = "osm"
        furniture.speed_signs(None, net, report, codes)
        assert report["speed_signs"] == 2
        assert codes == {"B-33_90"}


@pytest.mark.parametrize(("extra", "expected"), [
    ({"maxspeed": "70"}, {"v": 70, "src": "osm", "conf": "high"}),
    ({"maxspeed": "PL:urban"}, {"v": 50, "src": "derived", "conf": "medium"}),
    ({"maxspeed:forward": "70"}, {"v": 50, "src": "default", "conf": "low"}),
    ({"maxspeed:conditional": "60 @ (wet)"}, {"v": 50, "src": "default", "conf": "low"}),
    ({"source:maxspeed": "PL:urban"}, {"v": 50, "src": "default", "conf": "low"}),
    ({"oneway": "yes"}, {"v": 50, "src": "default", "conf": "low"}),
    ({"junction": "roundabout"}, {"v": 50, "src": "default", "conf": "low"}),
    ({"lanes": "4"}, {"v": 50, "src": "default", "conf": "low"}),
    ({"ref": "670"}, {"v": 50, "src": "default", "conf": "low"}),
    ({"bridge": "no"}, {"v": 50, "src": "default", "conf": "low"}),
])
def test_authored_speed_yields_to_osm_evidence_or_changed_road(extra, expected):
    override = roadgraph.load_authored_speeds()[WAY]
    assert set(roadgraph.SPEED_OVERRIDE_TAGS) <= set(osm_extract.ROAD_TAGS)
    assert roadgraph.edge_attrs(DK65 | extra, 100, override)["maxspeed"] == expected

@pytest.mark.parametrize("direction, expected", [("forward", 90), ("backward", 70)])
def test_directional_speed_survives_graph_without_changing_shared_limit(direction, expected):
    from qa.lipowa_speed import speed

    tags = {"highway": "secondary", "maxspeed:forward": "90", "maxspeed:backward": "70"}
    roads = gpd.GeoDataFrame([dict(tags, osm_id=1352199065, node_ids=[1, 2], service=None,
                                   geometry=LineString([(0, 0), (100, 0)]))])
    points = gpd.GeoDataFrame(columns=["osm_id", "kind", "geometry"], geometry="geometry")
    edge, = roadgraph.build(roads, points, (-1, -1, 101, 1))["edges"]
    assert speed(edge["attrs"], direction) == (expected, "osm")
    assert edge["attrs"]["maxspeed"] == {"v": 50, "src": "default", "conf": "low"}


def test_lipowa_boundary_does_not_infer_a_speed_from_the_sign():
    from qa.lipowa_speed import boundary_issue, speed

    # n12184867233 on w1316507807, 30.290 m before w1315296135 on return.
    tags = {"highway": "secondary", "maxspeed": "90", "source:maxspeed": "PL:rural",
            "maxspeed:hgv": "70", "maxspeed:trailer": "70"}
    attrs = roadgraph.edge_attrs(tags, 136.665)
    assert boundary_issue(attrs, "backward", "backward") == "D-42/90 UNVERIFIED"
    assert boundary_issue(attrs, "forward", "backward") == ""
    assert speed(attrs, "backward") == speed(attrs, "forward") == (90, "osm")
    specific = roadgraph.edge_attrs(tags | {"maxspeed:backward": "50"}, 136.665)
    assert boundary_issue(specific, "backward", "backward") == ""
    assert speed(specific, "forward") == (90, "osm")
    assert speed(specific, "backward") == (50, "osm")


def test_lipowa_explicit_default_and_missing_are_distinct():
    from qa.lipowa_speed import speed

    tags = {"highway": "secondary"}
    for direction in ("forward", "backward"):
        assert speed({}, direction) == (None, "missing")
        assert speed(roadgraph.edge_attrs(tags, 100), direction) == (50, "default")
        assert speed(roadgraph.edge_attrs(tags | {"maxspeed": "50"}, 100), direction) == (50, "osm")
    partial = roadgraph.edge_attrs(tags | {"maxspeed:forward": "70"}, 100)
    assert speed(partial, "forward") == (70, "osm")
    assert speed(partial, "backward") == (50, "default")

def test_node_signs_bound_speed():
    roads = gpd.GeoDataFrame([dict(highway="residential", osm_id=1, node_ids=[1, 2, 3, 4], service=None,
                                   geometry=LineString([(x, 0) for x in range(4)]))])
    points = gpd.GeoDataFrame([dict(osm_id=i, kind="traffic_sign=maxspeed", traffic_sign="maxspeed",
                                    maxspeed="40", direction=d, geometry=None)
                               for i, d in [(2, "forward"), (3, "backward")]])
    graph = roadgraph.build(roads, points, (-1, -1, 4, 1))
    assert [e["attrs"]["maxspeed"]["v"] for e in graph["edges"]] == [50, 40, 50]
    single = roadgraph.build(roads, points.iloc[:1], (-1, -1, 4, 1))["edges"][-1]["attrs"]
    assert single["maxspeed:forward"]["v"] == 40
    assert "maxspeed:backward" not in single
