"""B-020: the narrower red refuge and the seats of its existing street furniture."""

from types import SimpleNamespace

import numpy as np
import pytest
from shapely.geometry import LineString, Point, Polygon

from roads import consistency, gores, meshing, pipeline
from streetscape import furniture, gate3_landmarks, materials


def test_ec_refuge_surface_outline_and_furniture(monkeypatch):
    overrides = {o["id"]: o for o in pipeline.load_overrides("bialystok-industrial-c")}
    spec = overrides["ec-refuge"]
    assert spec["kind"] == "traffic_island"
    assert not overrides["ec-access-plantings"].get("islands")
    outline = Polygon(spec["polygon_en"])
    assert outline.is_valid
    # Same cross-section in the old High GLB and in the authored ring, perpendicular to
    # the east edge of the old island. Preserve the opposite edge near the D-6 post.
    section = LineString([(528.0, -751.0), (547.0, -761.05)])
    old_outline = Polygon([(531.5, -755.27), (534.81, -746.46), (537.68, -740.18), (538.37, -739.31),
                           (539.2, -739.08), (540.03, -739.34), (545.12, -741.89), (535.87, -759.29),
                           (531.72, -756.87), (531.42, -756.1)])
    assert old_outline.intersection(section).length - outline.intersection(section).length == pytest.approx(1.5, abs=0.25)

    surface = spec["surface"]
    assert surface == "sidewalk_paving_red"
    assert materials.M[surface]["texture_set"] == "paving_20x10_tint"
    assert materials.M[surface]["surface"] == "paving_stones"

    class FlatRoad:
        def __init__(self, _):
            pass

        def same_direction(self, _):
            return False

        def z(self, p, *args, **kwargs):
            return 139.0

    carriage = old_outline.buffer(10)
    monkeypatch.setattr(gores, "carriageway_union", lambda *_: carriage.difference(old_outline))
    monkeypatch.setattr(gores, "_ChainSurface", FlatRoad)
    monkeypatch.setattr(gores, "_MeshSurface", FlatRoad)
    net = SimpleNamespace(chains=[])
    plan = gores.plan(net, [], [overrides["ec-refuge-roadbed"], spec], (0, 0))
    buf = meshing.MeshBuf()
    gores.build(buf, net, plan)
    assert not plan.overrides_stale
    asphalt = next(g for g in plan.gores if g.why == "override:ec-refuge-roadbed")
    assert asphalt.built
    assert old_outline.difference(asphalt.poly).area < 0.1
    island, = plan.islands
    assert island.built
    paving = next(p for p in buf.parts if p.mat == surface)
    collider = next(p for p in buf.parts if p.mat == "collision_paving")
    assert np.array_equal(paving.V, collider.V)
    assert np.array_equal(paving.T, collider.T)

    props = [o for o in overrides.values() if o["id"].startswith("ec-island-")]
    assert len(props) == 5
    inner_outline = outline.buffer(-0.2)
    for prop in props:
        anchor = overrides[prop["mount_lamp"]] if "mount_lamp" in prop else prop
        assert inner_outline.contains(Point(*anchor["at_en"]))
    pl = furniture.Placer(lambda e, n: np.full_like(e, 139.0))
    report = {}
    gate3_landmarks.build(pl, None, {"nodes": []}, props, (0, 0), {}, report, carriage=carriage, islands=[island])
    furniture.clear_carriageway(pl, carriage, pl.zsurf, report)
    landmarks = report["gate3_landmarks"]
    assert not landmarks["stale"]
    assert all(o["snapped_m"] == 0 for o in landmarks["signs"] + landmarks["lamps"])
    lamp = next(p for p in pl.items if p["src"] == "override:ec-island-lamp")
    assert [lamp["e"], lamp["n"]] == overrides["ec-island-lamp"]["at_en"]
    assert lamp["z"] == pytest.approx(island.top_z([lamp["e"], lamp["n"]]))
    assert consistency.SurfaceIndex(buf.parts).classify([[lamp["e"], lamp["n"], lamp["z"]]])[0] == "sidewalk"
