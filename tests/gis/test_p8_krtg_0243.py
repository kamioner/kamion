"""B-243: lane order of emitted P-8 triangles and serialized KRTG."""

import numpy as np
import pytest

from navgraph import build_route_graph as krtg
from roadgraph import edge_attrs
from roads import junctions, markings, network, standards
from roads.meshing import MeshBuf


TURN_LANES = "left;through|through|right"
EXPECTED = [0x05, 0x04, 0x10]  # KRTG: left+through, through, right
OPPOSITE = "right|left|through"
CASES = {
    "forward-plain": ("yes", {"turn:lanes": TURN_LANES}),
    "reverse-plain": ("-1", {"turn:lanes": TURN_LANES, "turn:lanes:backward": OPPOSITE}),
    "reverse-directional": ("-1", {"turn:lanes:forward": OPPOSITE, "turn:lanes:backward": TURN_LANES}),
    "forward-directional": ("yes", {"turn:lanes:forward": TURN_LANES, "turn:lanes:backward": OPPOSITE}),
}


def build_approach(case):
    oneway, tags = CASES[case]
    points = {"n0": (120, 0), "n1": (0, 0), "n2": (170, 0), "n3": (120, 50), "n4": (120, -50)}

    def edge(way, a, b, **tags):
        return {"id": f"w{way}", "osm_way": way, "from": a, "to": b, "geometry": [points[a], points[b]],
                "attrs": edge_attrs({"highway": "secondary", **tags}, 50)}

    source, target = ("n0", "n1") if oneway == "-1" else ("n1", "n0")
    graph = {
        "nodes": [{"id": n, "x": x, "y": y, "osm_node": i} for i, (n, (x, y)) in enumerate(points.items(), 1)],
        "edges": [edge(1, source, target, oneway=oneway, lanes="3", **tags),
                  edge(2, "n0", "n2"), edge(3, "n0", "n3"), edge(4, "n0", "n4")],
    }
    net = network.load(graph, (0, 0), [
        {"id": "test-width", "target": {"edge": "w1"}, "set": {"lane_width": 5.00}},
    ])
    for chain in net.chains:
        chain.z = np.zeros(len(chain.line.s))
        chain.e = np.zeros_like(chain.z)
    juncs = junctions.build_junctions(net)
    assert len(juncs) == 1 and len(juncs[0].arms) == 4
    buf = MeshBuf()
    markings.build_markings(buf, net, juncs, [], {})
    paint = [part for part in buf.parts if part.src == "P-8@c:w1"]
    route = krtg.parse(krtg.serialize(krtg.build(graph, (0, 0), [])))
    return paint, route["edges"][0]


def p8_vectors(paint):
    """Measure each glyph from its used triangle vertices, in the eastbound driver's frame."""
    for part in paint:
        forward, left = part.V[np.unique(part.T), :2].T
        tail_x = forward.min()
        tail_y = left[np.isclose(forward, tail_x)].mean()
        vectors = {
            "left": left.max() - tail_y,
            "through": forward.max() - tail_x,
            "right": tail_y - left.min(),
        }
        # A lateral head extends past the width of the straight head.
        half_head = standards.ARROW_SHORT["head_w"] / 2
        mask = (0x01 if vectors["left"] > half_head + 1e-6 else 0)
        mask |= (0x04 if np.isclose(vectors["through"], standards.ARROW_SHORT["len"]) else 0)
        mask |= (0x10 if vectors["right"] > half_head + 1e-6 else 0)
        yield tail_x, tail_y, mask, vectors


@pytest.mark.unit
@pytest.mark.parametrize("case", CASES)
def test_p8_lane_order_matches_serialized_krtg(case):
    paint, route = build_approach(case)
    assert route["flags"] & krtg.F_ONEWAY
    assert route["pts"] == [(0, 0), (120, 0)]
    assert route["lanes"] == (EXPECTED, [])

    # Each row of arrows must have the same ordering. Sort actual positions, not emission order.
    arrows = list(p8_vectors(paint))
    rows = sorted({round(x, 6) for x, _, _, _ in arrows})
    assert len(rows) == 2, f"Expected two P-8 rows, found {len(rows)}"
    for x in rows:
        lane_masks = [mask for _, _, mask, _ in sorted(
            (arrow for arrow in arrows if round(arrow[0], 6) == x), key=lambda arrow: -arrow[1])]
        assert lane_masks == route["lanes"][0]
