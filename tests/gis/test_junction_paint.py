"""Junction paint from the orthophoto and lines carried through junction patches (ADR 0093).

Reads Data/Regions/<id>/generated/roads_qa.json (roads/build_world.py) and overrides.yaml.
"""
from __future__ import annotations

import json

import numpy as np
import pytest
import yaml
from shapely.geometry import Polygon

from conftest import REGION_DIR

QA = REGION_DIR / "generated" / "roads_qa.json"


@pytest.fixture(scope="module")
def qa():
    if not QA.exists():
        pytest.skip("roads_qa.json not built")
    q = json.loads(QA.read_text(encoding="utf-8"))
    if "painted_zones" not in q["summary"]:
        pytest.fail("old roads_qa.json: rebuild the region (ADR 0093)")
    return q


@pytest.fixture(scope="module")
def overrides():
    return yaml.safe_load((REGION_DIR / "overrides.yaml").read_text(encoding="utf-8"))["overrides"]


def test_painted_zone_polygons_are_valid(overrides):
    """Traced polygons: no self-intersection, at least 1 m2, evidence named."""
    zones = [o for o in overrides if o.get("kind") == "painted_zone"]
    assert zones, "no painted zones: s 610 / s 1440 need them"
    for o in zones:
        pg = Polygon(o["polygon_en"])
        assert pg.is_valid, f"{o['id']}: self-intersecting polygon"
        assert pg.area >= 1.0, o["id"]
        assert o.get("reason") and o.get("verify"), o["id"]


def test_authored_islands_with_local_polygons_are_valid(overrides):
    for o in overrides:
        if o.get("kind") == "traffic_island" and o.get("polygon_en"):
            assert Polygon(o["polygon_en"]).is_valid, o["id"]


def test_every_painted_zone_is_built(qa, overrides):
    want = {o["id"] for o in overrides if o.get("kind") == "painted_zone"}
    built = {z["id"] for z in qa["summary"]["painted_zones"] if z["built"]}
    assert want == built, f"not built: {sorted(want - built)}"
    assert not (want & set(qa["summary"]["overrides_stale"]))


def test_painted_zones_lie_on_the_carriageway(qa):
    """Paint triangles off the generated carriageway are dropped; a zone that loses most of its paint is traced on
    something the generator did not build (the NW part of the s 1440 diverge zone is documented as not built)."""
    for z in qa["summary"]["painted_zones"]:
        total = z["tris"] + z["tris_off_carriageway"]
        assert z["tris"] >= 0.55 * total, z


def test_lines_run_through_junction_patches(qa):
    """REVIEW 0076 #1-#5 / 0077 #5, #7, #8: junction patches used to be bare asphalt."""
    t = qa["summary"]["through_lines"]
    assert t["junctions"] >= 40, t
    assert t["lines"].get("lane", 0) >= 80, t
    assert t["lines"].get("P-7b", 0) >= 20, t


def test_no_stacked_crossings(qa):
    assert "crossings_merged" in qa["summary"]


@pytest.mark.parametrize("reverse", [False, True])
@pytest.mark.parametrize("control", ["mixed", "signal", "roundabout", "ambiguous", "outbound", "graph_only"])
def test_stop_sign_and_line_on_the_same_inbound_arm(reverse, control):
    from roads import junctions, markings, network
    from roads.meshing import MeshBuf
    from streetscape import furniture

    xy = [(0, 0), (-100, 0), (100, 0), (0, -100), (0, 100)]
    ids = ["n5" if reverse else "n0", "n1", "n2", "n3", "n4"]
    nodes = [{"id": node, "x": x, "y": y} for node, (x, y) in zip(ids, xy)]
    edges = []
    for i in range(1, len(xy)):
        a, b = (i, 0) if reverse else (0, i)
        attrs = {"highway": {"v": "primary" if i <= 2 else "tertiary"},
                 "oneway": {"v": "no"}, "lanes": {"v": 2}}
        if i == 3 and control == "outbound":
            attrs["oneway"]["v"] = "-1" if reverse else "yes"
        edges.append({"id": f"e{i}", "from": ids[a], "to": ids[b],
                      "geometry": [xy[a], xy[b]], "attrs": attrs})
    points = [{"kind": "highway=stop", "osm_node": 31,
               "e": 0.0, "n": 0.0 if control == "ambiguous" else -15.0},
              {"kind": "highway=give_way", "osm_node": 41, "e": 0.0, "n": 15.0}]
    if control == "signal":
        points.append({"kind": "highway=traffic_signals", "osm_node": 51, "e": 0.0, "n": 0.0})
    if control == "graph_only":
        nodes[0]["feature"] = "highway=stop"
        points = []

    net = network.load({"nodes": nodes, "edges": edges}, (0, 0))
    for c in net.chains:
        c.z, c.e = np.zeros_like(c.line.s), np.zeros_like(c.line.s)
    network.assign_sides(net, [], built_up=True)
    if control == "roundabout":
        next(c for c in net.chains if c.id == "c:e1").roundabout = True
    (j,) = junctions.build_junctions(net, points)
    network.assign_sides(net, [], built_up=True, trims=True)

    pl = furniture.Placer(lambda e, n: np.zeros(np.shape(e)))
    rep = {}
    furniture.junction_signs(pl, net, [j], points, rep, set())
    signs = {j.arms[i].chain.id: code for i, code in getattr(j, "minor_signs", [])}

    buf = MeshBuf()
    markings._build_markings(buf, net, [j], points, {})
    lines = {}
    for part in buf.parts:
        kind, _, chain = part.src.partition("@")
        if kind in {"P-12", "P-13", "P-14"}:
            lines.setdefault(chain, set()).add(kind)

    assert (signs.get("c:e3"), signs.get("c:e4"),
            lines.get("c:e3"), lines.get("c:e4")) == {
        "mixed": ("B-20", "A-7", {"P-12"}, {"P-13"}),
        "signal": (None, None, {"P-14"}, {"P-14"}),
        "roundabout": (None, None, {"P-13"}, {"P-13"}),
        "ambiguous": ("B-20", "B-20", {"P-12"}, {"P-12"}),
        "outbound": (None, "A-7", None, {"P-13"}),
        "graph_only": ("A-7", "A-7", {"P-12"}, {"P-12"}),
    }[control]
    if control == "roundabout":
        assert rep["junction_signs"] == {"A-7": 3, "C-12": 3}
    if control == "ambiguous":
        assert any("STOP 31: UNVERIFIED" in note for note in j.notes)
    if control == "mixed":
        (stop_line,) = [p for p in buf.parts if p.src == "P-12@c:e3"]
        assert np.all(stop_line.V[:, 0] > 0)  # right-hand side for northbound traffic
        assert np.all(stop_line.V[:, 1] < 0)
        (stop_post,) = [post for post, _ in pl.sign_assemblies if post["n"] < 0 and post["e"] > 0]
        assert stop_post["e"] > stop_line.V[:, 0].max()
