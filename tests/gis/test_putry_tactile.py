"""B-031, ADR 0128. Actual SSW landing on a flat test road, no region export."""
import json
from types import SimpleNamespace

import numpy as np
import pytest
import shapely

from conftest import REGION_ID
from roads import gores, meshing, pipeline, standards
from streetscape import pavements as pv


@pytest.fixture
def approach(monkeypatch, tmp_path):
    overrides = pipeline.load_overrides(REGION_ID)
    nose = next(o for o in overrides if o["id"] == "biezenstwa-n-slip-nose")
    origin = pipeline.load_region(REGION_ID)["origin"]
    net = SimpleNamespace(region_id=REGION_ID, origin=(origin["x"], origin["y"]), authored=overrides)
    monkeypatch.setattr(pipeline, "REGIONS", tmp_path)
    ctx = tmp_path / REGION_ID / "generated" / "osm_context.json"
    ctx.parent.mkdir(parents=True)
    return net, nose, ctx


def test_no_crossing_no_drop(approach):
    net, nose, ctx = approach
    ctx.write_text('{"points":[]}', encoding="utf-8")
    pv.implied_plan(net)
    assert "kerb_drop" not in nose


def test_ssw_strip_on_lowered_paving_only(approach):
    net, nose, ctx = approach
    node = dict(kind="highway=crossing", osm_node=1882953931, crossing="uncontrolled",
                x=778531.62, y=595537.95)
    ctx.write_text(json.dumps({"points": [node]}), encoding="utf-8")
    pv.implied_plan(net)
    drop = nose["kerb_drop"]
    pv.implied_plan(net)  # second network pass must preserve the authored drop
    assert nose["kerb_drop"] is drop
    angle = np.deg2rad(drop["axis_bearing_deg"])
    island = gores.Island(nose["id"], shapely.Polygon(nose["polygon_en"]), nose["surface"])
    island.kerb_drop = gores.IslandKerbDrop(
        np.array(drop["center_en"]), np.array([np.sin(angle), np.cos(angle)]),
        drop["half_width_m"], drop["ramp_m"], drop["height_m"], np.empty((0, 2)), 0)
    island.patches = [(shapely.Polygon(p["polygon_en"]), p["surface"]) for p in nose["patches"]]
    buf = meshing.MeshBuf()
    flat = SimpleNamespace(z=lambda *args, **kwargs: 0.0)
    gores._build_island(buf, island, flat, flat)
    w = SimpleNamespace(buf=buf, gore_plan=SimpleNamespace(islands=[island]))
    assert pv._putry_tactile(w) == 0  # no P-10 mesh
    # Last P-10J stripe centre and measured direction, 3d783ddad.
    centre = np.array([534.872844, -688.140654])
    tangent = np.array([0.8705451, -0.49208865])
    xy = centre + np.array([[-2, -.25], [2, -.25], [2, .25], [-2, .25]]) @ [tangent, [-tangent[1], tangent[0]]]
    buf.add("markings", "marking_white", np.column_stack([xy, np.zeros(4)]), xy,
            [[0, 1, 2], [0, 2, 3]], src="P-10J@c:w177861600:1882953899-4391371827")
    assert pv._putry_tactile(w) > 0
    strip, = [p for p in buf.parts if p.mat == pv.TACTILE_MAT]
    triangles = shapely.polygons(strip.V[strip.T, :2])
    assert shapely.is_ccw(shapely.get_exterior_ring(triangles)).all()
    band = shapely.union_all(triangles)
    paving = shapely.union_all([g for p in buf.parts if p.mat == "sidewalk_paving"
                                for g in shapely.polygons(p.V[p.T, :2])])
    assert band.difference(paving).area < 1e-8
    assert band.distance(island.poly.boundary) >= standards.KERB_TOP_W - 1e-8
    assert np.ptp(strip.UV, axis=0) == pytest.approx([standards.P10_WIDTH, pv.TACTILE_WIDTH_M])
    assert strip.V[:, 2] == pytest.approx(pv.CROSSING_KERB_M + pv.TACTILE_LIFT_M)
    for o in net.authored:
        if o["id"] in ("biezenstwa-n-slip-d3", "biezenstwa-n-slip-d6"):
            assert band.distance(shapely.Point(o["at_en"])) > 1
            assert island.kerb_drop.height_at(np.array(o["at_en"])) == pytest.approx(standards.KERB_HEIGHT)
