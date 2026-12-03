"""The two Dojlidy fence overrides must keep the driveway and DDR free of fence collision."""

import numpy as np
from shapely.geometry import LineString, Polygon
from shapely import union_all

from roads import pipeline
from roads.meshing import MeshBuf
from streetscape import cycleways, furniture as F, sources


ORIGIN = np.array([780043.0, 590079.0])
REGION = "bialystok-dojlidy"


def test_kuronia_gate_cuts_the_source_fence_and_parks_clear_of_both_routes():
    overrides = pipeline.load_overrides(REGION)
    points = sources.load(REGION)["osm"]
    gate = next(o for o in overrides if o["id"] == "kuronia3-west-open-gate")
    driveway = next(o for o in overrides if o["id"] == "kuronia3-gate-driveway")
    frontage = next(w for w in points["ways"] if w["osm_way"] == gate["osm_way"])
    hall = next(w for w in points["ways"] if w["osm_way"] == 702465389)
    src = {"osm": {"ways": [frontage, hall]}, "bdot10k": {"OT_BUUO_L": []}}

    def generate(rules):
        buf, report = MeshBuf(), {}
        F.fences(F.Lin(buf, lambda e, n: np.zeros_like(e)), src, ORIGIN, None, report,
                 styles=F.fence_styles(rules), overrides=rules)
        return buf.parts, report["fences"]

    before, _ = generate([])
    after, report = generate(overrides)
    assert 7.0 < report["gate_opening_m"][gate["id"]] < 7.5
    assert not report["gate_stale"]
    assert 702465389 in report["styled_ways"]

    def collision(parts):
        return union_all([LineString(part.V[t, :2]).convex_hull for part in parts
                          if part.layer == "collision" for t in part.T])

    driveway_ring = np.asarray(driveway["polygon_epsg2180"]) - ORIGIN
    approach = LineString([driveway_ring[:2].mean(axis=0), driveway_ring[2:].mean(axis=0)])
    corridor = approach.buffer(1.5, cap_style="flat")
    assert corridor.intersects(collision(before))
    assert corridor.disjoint(collision(after))
    ddr = next(w for w in cycleways.load(REGION)["ways"] if w["osm_way"] == 212811563)
    path = LineString(np.asarray(ddr["geometry"]) - ORIGIN)
    path_at_driveway = path.intersection(Polygon(driveway_ring).buffer(10))
    assert path_at_driveway.intersects(approach)
    assert path_at_driveway.buffer(2.5).disjoint(collision(after))

    leaf = [p for p in after if p.src == f"override:{gate['id']}" and p.layer == "furniture"]
    assert leaf and {p.mat for p in leaf} == {"fence_anthracite"}
    posts = next(p for p in after if p.src.startswith("osm:way/702465389:") and p.mat == "steel_painted_grey")
    old_posts = next(p for p in before if p.src == posts.src and p.mat in F.FENCE_COLOURS)
    np.testing.assert_array_equal(posts.V, old_posts.V)
