"""PTB2022 clearance, explicit limits, source priority and B-009 access rules."""

import geopandas as gpd
import pytest
from shapely.geometry import LineString

import osm_extract
import roadgraph
from navgraph import build_route_graph as krtg
from streetscape import limit_signs


def graph(tags, way=1, overrides=None):
    roads = gpd.GeoDataFrame(
        [{"osm_id": way, "node_ids": [1, 2], "highway": "secondary", "service": None, **tags}],
        geometry=[LineString([(0, 0), (100, 0)])], crs=2180,
    )
    return roadgraph.build(
        roads, gpd.GeoDataFrame(columns=["osm_id", "kind"]), (25, -10, 75, 10), authored_truck_access=overrides,
    )


@pytest.mark.parametrize(("tags", "design"), [
    ({}, 4.5),
    ({"highway": "motorway"}, 5.0),
    ({"highway": "trunk", "ref": "DK19; S8"}, 5.0),
    ({"highway": "trunk", "ref": "DK19"}, 4.5),
    ({"highway": "secondary", "ref": "669"}, 4.5),
])
def test_design_clearance_tracks_the_carriageway_and_is_never_a_limit(tags, design):
    g = graph({"tunnel": "yes", "maxheight": "default", **tags})
    edge = g["edges"][0]
    assert edge["attrs"]["design_clearance_m"] == {"v": design, "src": "default", "conf": "low"}
    assert "design_clearance_m" in edge["low_confidence"]
    assert limit_signs.edge_limits(edge["attrs"]) == (None, None)
    assert krtg.parse(krtg.serialize(krtg.build(g, (0, 0), [])))["edges"][0]["maxheight_cm"] == 0


@pytest.mark.parametrize(("height", "source", "expected"), [
    ("3,7 m", "osm", 370),
    (3.8, "authored_override", 380),
    (4.5, "default", 0),
    ("4.5 t", "osm", 0),
])
def test_posted_height_survives_krtg_roundtrip_and_signs_use_same_value(height, source, expected):
    g = graph({"bridge": "yes"})
    attrs = g["edges"][0]["attrs"]
    attrs["maxheight"] = {"v": height, "src": source}
    signs = limit_signs.plates_for(*limit_signs.edge_limits(attrs))
    decoded = krtg.parse(krtg.serialize(krtg.build(g, (0, 0), [])))
    assert decoded["edges"][0]["maxheight_cm"] == expected
    assert signs == ([f"B-16_{expected / 100}"] if expected else [])


@pytest.mark.parametrize(("tags", "expected_flags", "conflict"), [
    ({"hgv": "no", "maxweight": "12"}, krtg.F_NO_TRUCK, True),
    ({"hgv": "no", "maxweight": "12", "goods": "delivery"}, krtg.F_HGV_DESTINATION, True),
    ({"hgv": "no", "maxweight": "12", "goods": "delivery", "access": "no"}, krtg.F_NO_TRUCK, True),
    ({"goods": "delivery", "maxweight": "12"}, 0, False),
])
def test_conflicting_access_is_conservative_and_delivery_keeps_weight(tags, expected_flags, conflict):
    table = krtg.build(graph(tags), (0, 0), [])
    edge = krtg.parse(krtg.serialize(table))["edges"][0]
    assert edge["flags"] & (krtg.F_NO_TRUCK | krtg.F_HGV_DESTINATION) == expected_flags
    assert edge["maxweight_c"] == 1200
    assert bool(table["truck_access_unverified"]) is conflict


def test_official_access_and_mass_win_over_osm():
    overrides = {1: {
        "hgv": {"id": "test-ban", "value": "no", "confidence": "high"},
        "maxweight": {"id": "test-mass", "value": 8, "confidence": "high"},
    }}
    g = graph({"bridge": "yes", "hgv": "yes", "goods": "delivery", "maxweight:hgv": "12"}, overrides=overrides)
    edge = krtg.build(g, (0, 0), [])["edges"][0]
    assert edge["flags"] & krtg.F_NO_TRUCK
    assert not edge["flags"] & krtg.F_HGV_DESTINATION
    assert edge["maxweight_c"] == 800
    assert limit_signs.edge_limits(g["edges"][0]["attrs"]) == (None, 8)


def test_toll_uses_official_way_mapping_and_keeps_osm_for_comparison():
    assert {"goods", "toll:hgv"} <= set(osm_extract.ROAD_TAGS) & set(roadgraph.RAW_TAGS)
    overrides = roadgraph.load_authored_truck_access()
    for way, raw, expected in [(1379858310, "no", "yes"), (957612926, "yes", "no"), (1, "yes", None)]:
        g = graph({"highway": "motorway", "ref": "S8", "toll:hgv": raw}, way=way, overrides=overrides)
        edge = g["edges"][0]
        assert edge["clipped"]
        attrs = edge["attrs"]
        assert attrs["toll:hgv:osm"]["v"] == raw
        assert attrs.get("toll:hgv", {}).get("v") == expected
        if expected is not None:
            assert attrs["toll:hgv"]["src"] == "authored_override"
