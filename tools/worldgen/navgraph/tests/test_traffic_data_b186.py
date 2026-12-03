"""Offline evidence for B-186. Synthetic metres and IDs describe a fixture only."""

import json
import math
from pathlib import Path

import pytest

from tools.worldgen.navgraph import build_route_graph as brg


ROOT = Path(brg.REPO)
STREAMING = ROOT / "game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming"
SOUTH, NORTH = "dk65-03", "dk65-04"
EDGE_IDS = {
    SOUTH: ("w1024956365:2295268357-839431354",),
    NORTH: ("w1024956365:2295268357-8974770999", "w1024956365:8974770999-8974771003"),
}


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def sample(region):
    graph = brg.load_graph(region)
    origin = brg.read_origin(ROOT / "Data" / "Regions" / region)
    raw = {edge["id"]: edge for edge in graph["edges"]}
    nodes = {node["id"]: node for node in graph["nodes"]}
    shipped = brg.parse((Path(brg.OUT_DIR) / f"{region}_route.bytes").read_bytes())

    def matching_node(node_id):
        source = nodes[node_id]
        local = source["x"] - origin[0], source["y"] - origin[1]
        matches = [i for i, node in enumerate(shipped["nodes"]) if math.dist(node[:2], local) < 0.001]
        assert len(matches) == 1, (region, node_id, matches)
        return matches[0]

    selected = []
    for edge_id in EDGE_IDS[region]:
        edge = raw[edge_id]
        assert brg.osm_attr(edge, "lanes") == 2, edge_id
        start, end = matching_node(edge["from"]), matching_node(edge["to"])
        matches = [e for e in shipped["edges"] if (e["from"], e["to"]) == (start, end)]
        assert len(matches) == 1, (region, edge_id)
        link = matches[0]
        assert link["lanes"] == ([], []), edge_id
        assert not link["flags"] & (brg.F_ONEWAY | brg.F_LINK), edge_id
        selected.append((edge, link))
        print(region, edge_id, f"KRTG v{shipped['version']}", start, end, link["lanes"])
    return selected


def test_local_road_and_portal():
    south = sample(SOUTH)
    north = sample(NORTH)
    south_edge, south_link = south[0]
    north_edge, north_link = north[0]
    assert south_edge["to"] != north_edge["from"]
    assert south_edge["geometry"][-1] == north_edge["geometry"][0]
    assert north_link["to"] == north[1][1]["from"]

    graph = read_json(STREAMING / "tile_graph.json")
    tiles = {tile["id"]: tile for tile in graph["tiles"]}
    assert any(n["id"] == NORTH for n in tiles[SOUTH]["neighbors"])
    assert any(n["id"] == SOUTH for n in tiles[NORTH]["neighbors"])
    portals = [p for p in graph["portals"] if {p["from"], p["to"]} == {SOUTH, NORTH}]
    assert [(p["from"], p["to"], p["side"]) for p in portals] == [(SOUTH, NORTH, "N")]
    links = read_json(STREAMING / "route_links.json")["links"]
    assert not [link for link in links if link["tile"] in (SOUTH, NORTH)]
    print("Portal ADR 0235", portals[0], "Wspólny punkt osi OSM", north_edge["geometry"][0])


# Each approach has one directed lane, a transverse P-12 on that lane and an
# explicit successor across the seam. Coordinates are arbitrary fixture metres.
FIXTURE = {
    "S-N": {
        "approach": ("S.N.in", (2, -20), (2, 0)),
        "exit": ("N.N.out", (2, 0), (2, 20)),
        "stop": ("STOP-S", "S.N.in", (1, -5), (3, -5)),
        "connector": ("S.N.in", "N.N.out"),
        "neighbour_present": True,
    },
    "N-S": {
        "approach": ("N.S.in", (-2, 20), (-2, 0)),
        "exit": ("S.S.out", (-2, 0), (-2, -20)),
        "stop": ("STOP-N", "N.S.in", (-3, 5), (-1, 5)),
        "connector": ("N.S.in", "S.S.out"),
        "neighbour_present": True,
    },
}


@pytest.mark.parametrize("direction,northbound", [("S-N", True), ("N-S", False)])
def test_fixture_has_directed_stop_and_successor(direction, northbound):
    fixture = FIXTURE[direction]
    approach_id, start, seam_in = fixture["approach"]
    exit_id, seam_out, end = fixture["exit"]
    _, stop_lane, left, right = fixture["stop"]
    assert (start[1] < left[1] < seam_in[1] < end[1] if northbound
            else start[1] > left[1] > seam_in[1] > end[1])
    assert left[1] == right[1] and left[0] < start[0] < right[0]
    assert stop_lane == approach_id
    assert fixture["connector"] == (approach_id, exit_id)
    assert seam_in == seam_out


def missing_inputs(case):
    """Data admission only. The runtime seam predicate has its own .NET tests."""
    required = {
        "DIR": "approach", "CIAG": "exit", "STOP": "stop",
        "LNK": "connector", "SAS": "neighbour_present",
    }
    return [code for code, field in required.items() if not case.get(field)]


@pytest.mark.parametrize("direction", FIXTURE)
@pytest.mark.parametrize("field,code", [
    ("approach", "DIR"), ("exit", "CIAG"), ("stop", "STOP"),
    ("connector", "LNK"), ("neighbour_present", "SAS"),
])
def test_fixture_excludes_each_data_gap_and_recovers(direction, field, code):
    case = dict(FIXTURE[direction])
    assert not missing_inputs(case)
    saved = case[field]
    case[field] = False if field == "neighbour_present" else None
    assert missing_inputs(case) == [code]
    case[field] = saved
    assert not missing_inputs(case)
