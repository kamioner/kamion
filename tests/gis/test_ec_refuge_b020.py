"""B-020: the surveyed EC refuge, crossings and attached street furniture."""

from types import SimpleNamespace

import numpy as np
import pytest
from shapely import intersection, polygons
from shapely.geometry import LineString, Point, Polygon

from roads import consistency, gores, meshing, pipeline, standards
from streetscape import furniture, gate3_landmarks, materials


def test_ec_refuge_surface_outline_and_furniture(monkeypatch):
    overrides = {o["id"]: o for o in pipeline.load_overrides("bialystok-industrial-c")}
    spec = overrides["ec-refuge"]
    assert spec["kind"] == "traffic_island"
    assert not overrides["ec-access-plantings"].get("islands")
    outline = Polygon(spec["polygon_en"])
    assert outline.is_valid
    # Ortho transect through the cycle crossing, between its two lowered kerbs.
    section = LineString([(531.13, -748.29), (540.85, -753.64)])
    old_outline = Polygon([(531.5, -755.27), (534.81, -746.46), (537.68, -740.18), (538.37, -739.31),
                           (539.2, -739.08), (540.03, -739.34), (545.12, -741.89), (535.87, -759.29),
                           (531.72, -756.87), (531.42, -756.1)])
    assert outline.intersection(section).length == pytest.approx(3.39, abs=0.1)
    assert outline.area < old_outline.area

    surface = spec["surface"]
    assert surface == "sidewalk_paving_red"
    assert materials.M[surface]["texture_set"] == "paving_20x10_tint"
    assert materials.M[surface]["surface"] == "paving_stones"

    class FlatRoad:
        def __init__(self, _):
            pass

        def parallel_sections(self, _):
            return ()

        def z(self, p, *args, **kwargs):
            return 139.0

    gap = outline.buffer(1)
    carriage = gap.buffer(10)
    monkeypatch.setattr(gores, "carriageway_union", lambda *_: carriage.difference(gap))
    monkeypatch.setattr(gores, "_ChainSurface", FlatRoad)
    monkeypatch.setattr(gores, "_MeshSurface", FlatRoad)
    net = SimpleNamespace(chains=[])
    plan = gores.plan(net, [], [overrides["ec-refuge-roadbed"], spec], (0, 0))
    buf = meshing.MeshBuf()
    gores.build(buf, net, plan)
    assert not plan.overrides_stale
    assert {o["id"] for o in plan.overrides_applied} == {"ec-refuge", "ec-refuge-roadbed"}
    asphalt = next(g for g in plan.gores if g.why == "override:ec-refuge-roadbed")
    assert asphalt.built
    assert gap.difference(asphalt.poly).area < 0.1
    island, = plan.islands
    assert island.built
    assert island.asphalt_tris_cut > 0
    inner_roadbed = outline.buffer(-0.03)
    for part in buf.parts:
        if part.mat in ("road_asphalt", "collision_asphalt"):
            triangles = polygons(part.V[part.T, :2])
            assert all(p.area < 1e-6 for p in intersection(inner_roadbed, triangles))
    paving = [p for p in buf.parts if p.mat == surface]
    colliders = [p for p in buf.parts if p.mat == "collision_paving"]
    assert len(paving) == len(colliders) == 5
    for visual, collider in zip(paving, colliders):
        assert np.array_equal(visual.V, collider.V)
        assert np.array_equal(visual.T, collider.T)
    drop = island.kerb_drop
    assert island.top_z(drop.center) == pytest.approx(139.02)
    assert island.top_z([539.1, -741.6]) == pytest.approx(139.0 + standards.KERB_HEIGHT)
    face = next(p for p in buf.parts if p.mat == "curb_concrete")
    kerb = next(p for p in buf.parts if p.mat == "collision_curb")
    assert np.array_equal(face.V, kerb.V)
    assert np.array_equal(face.T, kerb.T)
    lowered = np.isclose(island.ring_top, 139.02)
    assert np.any(lowered & (island.ring[:, 0] < drop.center[0]))
    assert np.any(lowered & (island.ring[:, 0] > drop.center[0]))
    full = (meshing.URBAN, standards.KERB_HEIGHT, 1.5, 0.3, 0)
    landing = drop.landings[0]
    road_kerbs = np.array([landing, drop.landings[1], landing + drop.axis * 8])
    profiles = [full] * len(road_kerbs)
    meshing._lower_crossing_landings(road_kerbs, profiles, [drop])
    assert [p[1] for p in profiles] == pytest.approx([0.02, 0.02, standards.KERB_HEIGHT])
    assert all(p[2:] == full[2:] for p in profiles)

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


def test_carriageway_profiles_are_applied_to_the_ec_approaches():
    net, _, _, _ = pipeline.build_network("bialystok-industrial-c", seam_taper=False)
    assert {"ec-west-carriageway-ortho", "ec-east-carriageway-ortho"} <= {o["id"] for o in net.overrides_applied}
    for edge in ("w177903961:1882953821-1883043017", "w177903962:1883043012-1882953792"):
        sec = net.sections[edge]
        assert sec.width_profile and sec.center_offset_profile and sec.lane_follow


def test_y_row_has_two_heads_per_column_and_a_single_mounted_sign_stack():
    rows = [o for o in pipeline.load_overrides("bialystok-industrial-c") if o["id"].startswith("ec-access-y-")]
    pl = furniture.Placer(lambda e, n: np.full_like(e, 139.0))
    pl.add("lamp_10m", (563, -749), 0.0, src="rule:approach")
    pl.add("lamp_10m", (580, -742), 0.0, src="rule:other-road")
    pl.add("lamp_10m", (563, -749), 0.0, z=145, src="rule:overpass")
    pl.add("sign_post", (568, -752), 0.0, src="osm:node/1882953780")
    pl.add("plate_D-6", (568, -752), 0.0, src="osm:node/1882953780")
    rep = gate3_landmarks.build(pl, None, {"nodes": []}, rows, (0, 0), {}, {})
    assert not rep["stale"]
    assert len(rep["lamps"]) == 3
    assert sum(o["rule_lamps_removed"] for o in rep["lamps"]) == 1
    assert any(p["src"] == "rule:other-road" for p in pl.items)
    assert any(p["src"] == "rule:overpass" for p in pl.items)
    assert {o["proto"] for o in rep["lamps"]} == {"lamp_double_10m"}
    row_xy = np.array([o["at"] for o in rep["lamps"]])
    assert np.linalg.norm(np.diff(row_xy, axis=0), axis=1) == pytest.approx([29.5, 30.2], abs=0.1)
    sign, = rep["signs"]
    assert sign["faces"] == ["D-3", "D-6"]
    assert sign["replaces_crossing_sign_node"] == 1882953780
    assert not any(p["src"] == "osm:node/1882953780" for p in pl.items)
    first = next(p for p in pl.items if p["src"] == "override:ec-access-y-1")
    plate = next(p for p in pl.items if p["p"] == sign["proto"])
    assert [first[k] for k in ("e", "n", "z")] == [plate[k] for k in ("e", "n", "z")]
    *_, collision = gate3_landmarks.prototypes()[sign["proto"]]
    assert collision is None
