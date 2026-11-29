"""Pinned Geofabrik snapshot (podlaskie-261108, OSM contributors, ODbL)."""
import json

import geopandas as gpd
import pytest
from shapely.geometry import LineString

import roadgraph
from tools.worldgen.qa import edge_closures_check as closures

WAY = 1155215350
NEIGHBOUR = 245695246
NORTH = "bialystok-knyszynska"
SOUTH = "bialystok-porosly"


def test_driveway_crosses_seam_without_overlapping_closures(tmp_path, monkeypatch):
    # Coordinates from the source way in EPSG:2180, rounded to graph precision.
    roads = gpd.GeoDataFrame([{
        "osm_id": WAY, "highway": "service", "service": "driveway", "access": "destination",
        "node_ids": list(range(10743238068, 10743238062, -1)),
        "geometry": LineString([(771924.881, 595192.984), (771920.796, 595193.510),
                                (771915.201, 595193.849), (771907.985, 595195.222),
                                (771897.088, 595198.493), (771891.844, 595200.425)]),
    }, {
        "osm_id": NEIGHBOUR, "highway": "residential",
        "node_ids": [2528431327, 10743238068, 10743238056, 3084995457, 9761832013],
        "geometry": LineString([(771918.544, 595237.912), (771924.881, 595192.984),
                                (771930.262, 595154.848), (771933.454, 595132.218),
                                (771942.213, 595073.704)]),
    }], crs=2180)
    points = gpd.GeoDataFrame(columns=["osm_id", "kind", "geometry"], geometry="geometry", crs=2180)
    regions = closures.REPO / "Data" / "Regions"
    north = json.loads((regions / NORTH / "roads.graph.json").read_bytes())
    south = json.loads((regions / SOUTH / "roads.graph.json").read_bytes())
    graph_filter = json.loads((regions / SOUTH / "graph_filter.authored.json").read_bytes())
    old_filter = graph_filter["drop_osm_ways"] + [WAY]
    excluded = roadgraph.build(roads, points, south["bbox"], drop_ways=old_filter)
    assert all(e["osm_way"] != WAY for e in excluded["edges"])
    restored = roadgraph.build(roads, points, south["bbox"], drop_service=graph_filter["drop_service"],
                               drop_ways=graph_filter["drop_osm_ways"])
    south_edge, = (e for e in restored["edges"] if e["osm_way"] == WAY)
    north_edge, = (e for e in north["edges"] if e["osm_way"] == WAY)
    assert south_edge["geometry"][-1] == north_edge["geometry"][0]
    assert south_edge["length_m"] == pytest.approx(29.913, abs=0.002)

    # Restoring the driveway splits the residential way at a shared OSM node.
    shared_node = south_edge["from"]
    assert sum(e["osm_way"] == NEIGHBOUR and shared_node in (e["from"], e["to"])
               for e in restored["edges"]) == 2
    with monkeypatch.context() as m:
        m.setattr(closures, "REPO", tmp_path)
        before = closures.closures(SOUTH, restored)
    after = closures.closures(SOUTH, restored)
    original, = (r for r in before if r["way"] == WAY)
    moved, = (r for r in after if r["way"] == WAY)
    conflicting = [r for r in before if r["way"] == NEIGHBOUR and original["row"].distance(r["row"]) < 0.5]
    neighbour, = conflicting
    assert original["row"].distance(neighbour["row"]) == pytest.approx(0.0)
    assert not closures.crossing_resolved(original, neighbour)
    assert min(moved["row"].distance(r["row"]) for r in after if r is not moved) > 0.5
    assert [x["way"] for x, y in zip(before, after) if x["cp"] != y["cp"]] == [WAY]
