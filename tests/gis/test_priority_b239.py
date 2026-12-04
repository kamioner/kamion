"""B-239: mixed priority controls on a four-arm junction."""

import numpy as np

from roads import markings, network
from roads.junctions import build_junctions
from roads.meshing import MeshBuf
from streetscape import furniture


ORIGIN = (0, 0)
POINTS = {"west": (-80, 0), "east": (80, 0), "south": (0, -80), "north": (0, 80)}
CONTROLS = [
    {"kind": "highway=stop", "osm_node": 11, "e": 0, "n": -15, "direction": "forward"},
    {"kind": "highway=give_way", "osm_node": 12, "e": 0, "n": 15, "direction": "backward"},
]


def four_arms(points=CONTROLS, south_oneway="no", signalized=False):
    nodes = [{"id": name, "x": x, "y": y} for name, (x, y) in POINTS.items()]
    nodes.append({"id": "centre", "x": 0, "y": 0, "feature": "highway=traffic_signals" if signalized else None})
    edges = []
    for name, xy in POINTS.items():
        # OSM direction is forward towards the junction on the STOP way and backward on the A-7 way.
        inbound_order = name == "south"
        ends = (name, "centre") if inbound_order else ("centre", name)
        geometry = [xy, ORIGIN] if inbound_order else [ORIGIN, xy]
        edges.append({
            "id": name, "from": ends[0], "to": ends[1], "geometry": geometry,
            "attrs": {"highway": {"v": "tertiary" if xy[1] else "primary"}, "lanes": {"v": 2},
                      "oneway": {"v": south_oneway if name == "south" else "no"}},
        })
    net = network.load({"nodes": nodes, "edges": edges}, ORIGIN)
    for c in net.chains:
        c.z = np.zeros_like(c.line.s)
        c.e = np.zeros_like(c.line.s)
    network.assign_sides(net, [])
    juncs = build_junctions(net, points)
    network.assign_sides(net, [], trims=True)
    buf = MeshBuf()
    markings.build_markings(buf, net, juncs, points, {})
    pl = furniture.Placer(lambda e, n: np.zeros(np.shape(e)))
    furniture.junction_signs(pl, net, juncs, points, {}, set())
    return net, juncs[0], pl, buf


def results(pl, buf):
    signs = dict.fromkeys(POINTS)
    paint = {name: set() for name in POINTS}
    for post, plates in pl.sign_assemblies:
        # Find the inbound arm using the post station and the same outward side as the generator.
        x, y = post["e"], post["n"]
        name = ("east" if x > 0 else "west") if abs(x) > abs(y) else ("north" if y > 0 else "south")
        signs[name] = plates[0][0]["p"].removeprefix("plate_")
    for part in buf.parts:
        code, _, chain = part.src.partition("@")
        if code in {"P-12", "P-13", "P-14"}:
            paint[chain.removeprefix("c:")].add(code)
    return signs, paint


def test_stop_and_give_way_stay_on_their_own_arms():
    _, _, pl, buf = four_arms()
    signs, paint = results(pl, buf)
    assert signs == {"west": "D-1", "east": "D-1", "south": "B-20", "north": "A-7"}
    assert paint == {"west": set(), "east": set(), "south": {"P-12"}, "north": {"P-13"}}
