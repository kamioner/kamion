"""B-241. Synthetic graph attributes at the network/KRTG boundary."""
import numpy as np
import pytest

import roadgraph
from navgraph import build_route_graph as gps
from roads import network
from streetscape import furniture


def graph_of(ways, oneway="no", source="osm"):
    nodes = [{"id": f"n{i}", "x": i * 120, "y": 0} for i in range(len(ways) + 1)]
    edges = []
    for i, (reverse, forward, backward) in enumerate(ways):
        a, b = nodes[i:i + 2]
        if reverse:
            a, b = b, a
        attrs = roadgraph.edge_attrs({"highway": "primary", "oneway": oneway, "maxspeed": "70"}, 120)
        attrs["maxspeed"]["src"] = source
        # roadgraph.edge_attrs currently drops these raw tags.
        for key, value in (("forward", forward), ("backward", backward)):
            if value is not None:
                attrs["maxspeed:" + key] = {"v": value, "src": "osm", "conf": "high"}
        edges.append({"id": f"e{i}", "osm_way": i + 1, "from": a["id"], "to": b["id"],
                      "length_m": 120, "geometry": [[a["x"], 0], [b["x"], 0]], "attrs": attrs})
    return {"nodes": nodes, "edges": edges, "bbox": [-50, -50, 500, 50]}


@pytest.mark.parametrize("ways,oneway,source,expected", [
    ([(False, "60", "80")], "no", "osm", [60, 80]),
    ([(True, "60", "80")], "no", "osm", [80, 60]),
    ([(True, "40", "60"), (False, "90", "80"), (False, "30", "20")], "no", "osm", [60, 20]),
    ([(False, "60", "80")], "-1", "osm", [None, 80]),
    ([(False, None, None)], "no", "osm", [70, 70]),
    ([(True, "50", None)], "no", "osm", [70, None]),
    ([(False, None, None)], "no", "authored_override", [None, None]),
])
def test_signs_follow_gps(monkeypatch, ways, oneway, source, expected):
    graph = graph_of(ways, oneway, source)
    edges = gps.parse(gps.serialize(gps.build(graph, (0, 0), [])))["edges"]
    net = network.load(graph, (0, 0))
    chain, = net.chains
    signs = []
    monkeypatch.setattr(furniture, "side_surface_offset", lambda *_: ("rural", 0, 0, 0))
    monkeypatch.setattr(furniture, "sign_assembly",
                        lambda _, p, normal, codes, *args, **kw: signs.append((p, normal, codes)))
    report = {}
    furniture.speed_signs(None, net, report, set())
    assert len(signs) == report["speed_signs"] == sum(v is not None for v in expected)
    for i, speed in enumerate(expected):
        if speed is None:
            continue
        pts = np.asarray(edges[0 if i == 0 else -1]["pts"])
        if oneway == "no" and ways[0 if i == 0 else -1][0] != bool(i):
            pts = pts[::-1]
        tangent = (pts[-1] - pts[0]) / np.linalg.norm(pts[-1] - pts[0])
        (p, normal, codes), = [s for s in signs if np.dot(s[1], tangent) < 0]
        np.testing.assert_allclose(normal, -tangent)
        assert np.dot(p - pts[0], [tangent[1], -tangent[0]]) > 0
        assert np.dot(p - pts[0], tangent) == pytest.approx(furniture.S.SPEED_SIGN_AFTER_JUNCTION)
        assert codes == [f"B-33_{speed}"]

def test_directional_krtg_round_trip():
    for oneway, expected in (("no", (90, 70)), ("-1", (70, 90))):
        graph = graph_of([(False, "90", "70")], oneway)
        result = gps.parse(gps.serialize(gps.build(graph, (0, 0), [])))
        assert result["version"] == 4
        assert result["edges"][0]["speeds"] == expected


def test_zone_only_at_entry(monkeypatch):
    graph = graph_of([(False, None, None)] * 3)
    for e in graph["edges"][1:]:
        e["attrs"] = roadgraph.edge_attrs({"highway": "living_street"}, 120)
        assert e["attrs"]["maxspeed"]["v"] == 20
    edges = gps.parse(gps.serialize(gps.build(graph, (0, 0), [])))["edges"]
    assert edges[1]["speeds"] == (20, 20)
    monkeypatch.setattr(furniture, "side_surface_offset", lambda *_: ("rural", 0, 0, 0))
    plates = []
    monkeypatch.setattr(furniture, "sign_assembly", lambda _, p, t, codes, *a, **kw: plates.extend(codes))
    furniture.speed_signs(None, network.load(graph, (0, 0)), {}, set())
    assert plates.count("D-40") == 1
    assert "B-33_20" not in plates
