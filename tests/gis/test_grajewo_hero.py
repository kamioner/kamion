"""Grajewo landmark placement and output budgets without rebuilding dk65-grajewo-23."""
import copy
import json

import numpy as np
import pytest
import shapely

from conftest import require_lfs
from qa.seam_section import acc, read_glb
from roads import pipeline
from roads.build_world import instance_ends
from roads.meshing import MeshBuf
from streetscape import buildings_mesh as BM, hero_building as HB, paved as PV

REGION = "dk65-grajewo-23"
ASSETS = ("grajewo_church", "grajewo_belfry", "grajewo_square")


@pytest.fixture
def site(monkeypatch):
    directory = HB.asset_paths(ASSETS[0])[0]
    fc = json.loads((directory / "bdot-shells.geojson").read_text(encoding="utf-8"))
    region = pipeline.load_region(REGION)
    origin = np.array([region["origin"]["x"], region["origin"]["y"]])
    for asset in ASSETS:
        require_lfs(HB.asset_paths(asset)[1])

    def no_write(*_):
        pytest.fail("Grajewo prebuilt assets must not write a generated spec")

    monkeypatch.setattr(HB, "write_spec", no_write)
    return fc, origin, pipeline.load_overrides(REGION)


class Ground:
    @staticmethod
    def sample(e, n):
        return 123 + .004 * (np.asarray(e) + 540) - .002 * (np.asarray(n) - 665)


def test_grajewo_replaces_both_render_meshes_and_keeps_gate_clear(site):
    fc, origin, overrides = site
    report, instances, buf = {}, [], MeshBuf()
    heroes = HB.plan(REGION, overrides, fc, origin, Ground.sample, report)
    assert [h["spec"]["asset"] for h in heroes] == list(ASSETS)
    assert HB.targets(heroes) == dict(zip((f["id"] for f in fc["features"]), ASSETS))
    models = BM.load(fc, origin, overrides, hero=HB.targets(heroes))
    BM.build(buf, models, Ground(), Ground.sample, shapely.Polygon(), None, {})
    assert {p.layer for p in buf.parts} == {"collision"}
    HB.apply(buf, heroes, instances, report)
    assert not report["hero_buildings"]["stale"]
    church = report["hero_buildings"]["applied"][0]
    assert church["site_fence_tris"]["lod0"] <= 1800
    assert church["site_fence_tris"]["lod1"] <= 400
    assert {"fieldstone_plinth", "brick_red"} <= {p.mat for p in buf.parts if p.src.endswith(":fence")}
    assert church["fence_collision_boxes"] > 0
    gate = shapely.Point(np.array([728306.92, 648079.18]) - origin)
    assert any(p.covers(gate) for p in HB.fence_cut(heroes))
    for p in buf.parts:
        if p.layer == "collision" and p.mat == "collision_fence":
            assert not shapely.MultiPoint(p.V[:, :2]).convex_hull.covers(gate)
    assert instances[-1]["p"] == "landmark_grajewo_square"
    np.testing.assert_allclose(np.array([instances[-1]["e"], instances[-1]["n"]]) + origin,
                               [728259.68, 648076.78], atol=.002)
    assert sum(p.src == "hero:grajewo-square-s25:prop" for p in buf.parts) == 6
    area = next(o for o in overrides if o["kind"] == "paved_area")
    poly = shapely.Polygon(np.asarray(area["polygon_epsg2180"]) - origin)
    assert poly.is_valid and poly.covers(shapely.Point(instances[-1]["e"], instances[-1]["n"]))
    assert len(PV.triangulate(poly)) <= 600


def test_grajewo_changed_footprint_leaves_rule_fallback(site):
    fc, origin, overrides = site
    changed = copy.deepcopy(fc)
    for p in changed["features"][1]["geometry"]["coordinates"][0][0]:
        p[0] += .3
    report = {}
    heroes = HB.plan(REGION, overrides, changed, origin, Ground.sample, report)
    assert changed["features"][1]["id"] not in HB.targets(heroes)
    stale, = report["hero_buildings"]["stale"]
    assert stale["id"] == "grajewo-belfry-s25" and stale["why"] == "asset footprint_changed"
    assert "make_grajewo_church.py" in stale["rebuild"]
    assert "grajewo_belfry/dims.json" in stale["rebuild"]
    assert "grajewo_church/bdot-shells.geojson" in stale["rebuild"]


def test_grajewo_fence_collision_covers_footing_and_piers(site):
    fc, origin, overrides = site
    report, buf = {}, MeshBuf()
    heroes = HB.plan(REGION, overrides, fc, origin, Ground.sample, report)
    HB.apply(buf, heroes, [], report)
    footprints = [shapely.MultiPoint(p.V[:, :2]).convex_hull for p in buf.parts
                  if p.mat == "collision_fence"]
    collision = shapely.union_all(footprints)
    lines = [np.asarray(line) for line in heroes[0]["spec"]["ground"]["fence"]]
    for line in lines:
        for a, b in zip(line[:-1], line[1:]):
            tangent = b[:2] - a[:2]
            tangent /= np.linalg.norm(tangent)
            normal = np.array([-tangent[1], tangent[0]])
            mid = (a[:2] + b[:2]) / 2
            for sign in (-1, 1):
                assert collision.covers(shapely.Point(mid + sign * .195 * normal))
        end = line[-1, :2]
        tangent = end - line[-2, :2]
        tangent /= np.linalg.norm(tangent)
        normal = np.array([-tangent[1], tangent[0]])
        assert collision.covers(shapely.Point(end + .32 * tangent + .275 * normal))
    dims = heroes[0]["spec"]["dims"]
    a, b = np.asarray(dims["fence"]["opening_uv"])
    axis = np.asarray(dims["axis"]["u"])
    axis /= np.linalg.norm(axis)
    lateral = np.array([-axis[1], axis[0]])
    gap = [(a + t * (b - a)) @ np.array([axis, lateral]) + dims["axis"]["origin_en"] for t in (.15, .85)]
    assert not collision.intersects(shapely.LineString(gap))


@pytest.mark.parametrize("hole", [False, True])
def test_grajewo_primary_footprint_claim_preserves_other_geometry(site, hole):
    fc, origin, overrides = site
    fc = copy.deepcopy(fc)
    church = fc["features"][0]
    polygons = church["geometry"]["coordinates"]
    ring = np.asarray(polygons[0][0])
    polygons.append([(ring + [80, 0]).tolist()])
    if hole:
        centre = ring.mean(axis=0)
        polygons[0].append((centre + .05 * (ring - centre)).tolist())
    report = {}
    heroes = HB.plan(REGION, overrides, fc, origin, Ground.sample, report)
    targets = HB.targets(heroes)
    assert (church["id"] in targets) is (not hole)
    if hole:
        assert "unsupported footprint topology" in report["hero_buildings"]["stale"][0]["why"]
    models = BM.load(fc, origin, overrides, hero=targets)
    first, second = [b for b in models if b["id"].split("#")[0] == church["id"]]
    assert ("hero_asset" in first["ovr"]) is (not hole)
    assert "hero_asset" not in second["ovr"]
    buf = MeshBuf()
    BM.build(buf, [second], Ground(), Ground.sample, shapely.Polygon(), None, {})
    assert {"buildings", "buildings_low", "collision"} <= {p.layer for p in buf.parts}


def test_grajewo_competing_claims_emit_one_owner(site):
    fc, origin, overrides = site
    church = next(o for o in overrides if o.get("asset") == ASSETS[0])
    duplicate = {**church, "id": "duplicate"}
    shell = {"id": "survey", "target": {"building": church["buildings"][0]}, "set": {"lod2_shell": {"mesh": "survey"}}}
    for competitors, owner, count in (([duplicate], church["id"], 1), ([shell], "lod2_shell", 0)):
        report, instances, buf = {}, [], MeshBuf()
        plan = HB.plan(REGION, overrides + competitors, fc, origin, Ground.sample, report)
        HB.apply(buf, plan, instances, report)
        assert sum(row["p"] == "landmark_grajewo_church" for row in instances) == count
        stale, = report["hero_buildings"]["stale"]
        assert stale["why"].endswith("already owned by " + owner)
        assert ("duplicate" if count else church["id"]) == stale["id"]
        assert any(p.src == f"hero:{church['id']}:fence" for p in buf.parts) is bool(count)


@pytest.mark.parametrize("asset,budget,ends", [
    (ASSETS[0], [4500, 1200, 350], [70, 280, 20000]),
    (ASSETS[1], [900, 250], [55, 450]),
    (ASSETS[2], [4100, 750], [45, 160]),
])
def test_grajewo_glb_geometry(asset, budget, ends):
    _, path, meta_path = HB.asset_paths(asset)
    require_lfs(path)
    meta = json.loads(meta_path.read_text(encoding="utf-8"))
    dims = json.loads((path.parent / "dims.json").read_text(encoding="utf-8"))
    u = np.asarray(dims["axis"]["u"], dtype=float)
    u /= np.linalg.norm(u)
    doc, data, off = read_glb(path)
    proto = "landmark_" + asset
    assert [n["name"] for n in doc["nodes"]] == [proto] + [f"{proto}.lod{i}" for i in range(1, len(budget))]
    assert instance_ends(proto, len(budget)) == (ends, False)
    assert all("baseColorTexture" not in m["pbrMetallicRoughness"] for m in doc["materials"])
    for level, mesh in enumerate(doc["meshes"]):
        count = 0
        heights = []
        for p in mesh["primitives"]:
            pos, normals, uv = (acc(doc, data, off, p["attributes"][name])
                                for name in ("POSITION", "NORMAL", "TEXCOORD_0"))
            assert all(np.isfinite(x).all() for x in (pos, normals, uv))
            np.testing.assert_allclose(np.linalg.norm(normals, axis=1), 1.0, atol=.001)
            heights.extend(pos[:, 1])
            count += doc["accessors"][p["indices"]]["count"] // 3
            material = doc["materials"][p["material"]]["name"]
            if asset == ASSETS[1]:
                local_y = pos[:, [0, 2]] @ [u[1], u[0]]
                index = doc["accessors"][p["indices"]]
                view = doc["bufferViews"][index["bufferView"]]
                assert index["componentType"] == 5123
                indices = np.frombuffer(data, "<u2", index["count"],
                                        off + view.get("byteOffset", 0) + index.get("byteOffset", 0)).reshape(-1, 3)
                triangles = np.column_stack((local_y, pos[:, 1]))[indices]
                ray = shapely.Point(1.29, 8.31)
                assert not any(poly.area > 1e-6 and poly.covers(ray) for poly in shapely.polygons(triangles))
            if material == "grajewo_lamp_opal":
                # Each globe corner points radially from the same sphere centre.
                centers = pos - .24 * normals
                uv = [(x, y + offset) for x, y in dims["authored_overrides"]["lamps_uv"] for offset in (-.75, .75)]
                en = np.asarray(uv) @ np.array([u, [-u[1], u[0]]])
                expected = np.column_stack((-en[:, 0], np.full(len(en), 3.86), en[:, 1]))
                distance = np.linalg.norm(centers[:, None, :] - expected, axis=2)
                assert distance.min(axis=1).max() < .001  # GLB positions are rounded to the nearest millimetre.
                assert len(set(distance.argmin(axis=1))) == 4
        assert 0 < count == meta["tris"][level] <= budget[level]
        if asset == ASSETS[0]:
            assert max(heights) == pytest.approx(37.4, abs=.002)


@pytest.mark.parametrize("region", ["s8-09", "dk65-grajewo-23", "dk8-korycin-17", "dw676-suprasl-08",
                                    "dw670-02", "dw670-20"])
def test_shipped_hero_primitive_materials_match_world_manifest(region):
    from roads.build_world import MATERIALS

    for override in pipeline.load_overrides(region):
        if override.get("kind") not in (HB.KIND, HB.PROP_KIND):
            continue
        _, path, meta_path = HB.asset_paths(override["asset"])
        require_lfs(path)
        doc, _, _ = read_glb(path)
        meta = json.loads(meta_path.read_text(encoding="utf-8"))
        materials = {doc["materials"][p["material"]]["name"]
                     for mesh in doc["meshes"] for p in mesh["primitives"]}
        assert materials == set(meta["materials"]), path
        assert materials <= MATERIALS.keys(), (path, sorted(materials - MATERIALS.keys()))


def test_landmark_manifest_pins_shipping_sources():
    from roads.build_world import landmark_prototypes

    glb = {"asset": "radule_church", "prototype": "landmark_radule_church", "glb_sha256": "radule",
           "tris": {"lod0": 1489, "lod1": 995}}
    segmented = {"asset": "kwadrat_park", "prototypes": ["landmark_depot_kwadrat_park_00",
                 "landmark_depot_kwadrat_park_roof"], "glb_sha256": "park", "tris": {"lod0": 1, "lod1": 1, "lod2": 1}}
    required = landmark_prototypes([glb], [segmented], [])
    assert required == {
        "landmark_radule_church": {"file": "radule_church/radule_church.glb", "sha256": "radule", "lod_count": 2},
        "landmark_depot_kwadrat_park_00": {"file": "kwadrat_park/kwadrat_park.glb", "sha256": "park", "lod_count": 3},
        "landmark_depot_kwadrat_park_roof": {"file": "kwadrat_park/kwadrat_park.glb", "sha256": "park", "lod_count": 3},
    }
