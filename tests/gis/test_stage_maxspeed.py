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
