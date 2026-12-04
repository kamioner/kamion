"""Radule hero placement, collision fallback and shipping mesh contract."""

import json
import struct

import numpy as np
import pytest
import shapely

from conftest import require_lfs
from roads import pipeline
from roads.build_world import instance_ends
from roads.meshing import MeshBuf
from streetscape import buildings_mesh as BM, hero_building as HB
from streetscape.materials import M

REGION = "s8-09"
ASSET = "radule_church"
PROTOTYPE = "landmark_radule_church"


@pytest.fixture
def site():
    directory, glb, meta = HB.asset_paths(ASSET)
    require_lfs(glb)
    data = json.loads((directory / "lod2-bdot.json").read_text())
    override = next(o for o in pipeline.load_overrides(REGION) if o.get("asset") == ASSET)
    origin = np.array([753419.0, 594175.0])
    ring = (np.array(data["footprint_local_en"]) + origin).tolist()
    fc = {"features": [{"id": override["buildings"][0], "properties": {"height_m": 12.03},
                        "geometry": {"type": "MultiPolygon", "coordinates": [[ring]]}}]}
    return override, origin, fc, glb, json.loads(meta.read_text())


def test_radule_override_replaces_only_the_render_mesh(site, monkeypatch):
    override, origin, fc, _, meta = site

    def unexpected_spec(*args):
        pytest.fail("A terrain-independent asset should not write a generated spec")

    monkeypatch.setattr(HB, "write_spec", unexpected_spec)
    for z in (142.29, 143.5):
        report, instances = {}, []
        plan = HB.plan(REGION, [override], fc, origin, lambda e, n: z, report)
        assert [p["spec"]["asset"] for p in plan] == [ASSET]
        assert HB.targets(plan) == {fc["features"][0]["id"]: ASSET}
        assert not HB.keepout(plan) and not HB.fence_cut(plan)
        model = BM.load(fc, origin, [override], hero=HB.targets(plan))

        class Ground:
            def sample(self, e, n):
                return np.full_like(e, z, dtype=float)

        buf = MeshBuf()
        ground = Ground()
        BM.build(buf, model, ground, ground.sample, shapely.Polygon(), None, {})
        assert {p.layer for p in buf.parts} == {"collision"}
        assert HB.apply(buf, plan, instances, report) == {
            PROTOTYPE: {f"tris_lod{k}": n for k, n in enumerate(meta["tris"])}
        }
        assert len(instances) == 1
        assert instances[0]["p"] == PROTOTYPE
        assert instances[0]["z"] == z and instances[0]["yaw"] == 0
        assert not report["hero_buildings"]["stale"]

    fc["features"][0]["geometry"]["coordinates"][0][0][1][0] += 1
    report = {}
    assert not HB.plan(REGION, [override], fc, origin, lambda e, n: 142.3, report)
    assert "footprint_changed" in report["hero_buildings"]["stale"][0]["why"]


def test_radule_shipping_lods(site):
    _, _, _, glb, meta = site
    assert M["radule_lime"]["runoff"] is True
    assert M["radule_lime"]["runoff_strength"] == 1.65
    dims = json.loads((glb.parent / "dims.json").read_text())["authored_overrides"]
    raw = glb.read_bytes()
    magic, version, file_size, header_len, kind = struct.unpack_from("<4sIIII", raw)
    assert (magic, version, file_size, kind) == (b"glTF", 2, len(raw), 0x4E4F534A)
    doc = json.loads(raw[20:20 + header_len])
    accessors = doc["accessors"]
    assert [n["name"] for n in doc["nodes"]] == [PROTOTYPE, PROTOTYPE + ".lod1"]
    counts = []
    for level, mesh in enumerate(doc["meshes"]):
        counts.append(sum(accessors[p["indices"]]["count"] // 3 for p in mesh["primitives"]))
        for p in mesh["primitives"]:
            at = p["attributes"]
            assert {"POSITION", "NORMAL", "TEXCOORD_0"} <= at.keys()
            material = doc["materials"][p["material"]]["name"]
            assert material in M
            if material == "radule_lime":
                runoff = accessors[at["TEXCOORD_1"]]
                assert runoff["count"] == accessors[at["POSITION"]]["count"]
                view = doc["bufferViews"][runoff["bufferView"]]
                # Export flips V. Decode it back into the shader's metre / sill convention.
                uvs = np.frombuffer(raw, dtype="<f4", count=2 * runoff["count"],
                                    offset=28 + header_len + view.get("byteOffset", 0)).reshape(-1, 2)
                depths = 1 - uvs[:, 1]
                assert ((depths >= 1) & (depths < 48)).any()
                assert (depths >= 65).any()
        height = max(accessors[p["attributes"]["POSITION"]]["max"][1] for p in mesh["primitives"])
        assert height == pytest.approx(dims["bell_tower"]["height_m"] + (0.025 if level == 0 else 0))
        assert {"radule_window_frame", "radule_steps", "radule_iron", "yard_paving"} <= {
            doc["materials"][p["material"]]["name"] for p in mesh["primitives"]
        }
    assert 0 < counts[1] < counts[0] <= 12000 and counts[1] <= 3000
    assert counts == meta["tris"]
    assert instance_ends(PROTOTYPE, len(counts)) == ([70.0, 20000.0], False)


def test_radule_foundation_grade_preserves_low_and_distant_ground(site):
    override, _, _, _, _ = site
    grading = override["foundation_grading"]
    ground = np.array([-.4, .8, .8, .8])
    e = np.array([0, 0, 1 + grading["shoulder_m"] / 2, 1 + grading["shoulder_m"]])
    graded = HB.foundation_grade(e, np.zeros_like(e), ground, shapely.box(-1, -1, 1, 1), 0, grading)
    assert graded == pytest.approx(ground - np.array([0, .55, .275, 0]))


@pytest.mark.parametrize("cut_m", [0.0, 2.0])
def test_radule_plinth_is_checked_between_corners_after_grading(site, cut_m):
    override, origin, fc, _, _ = site
    report, instances = {}, []
    heroes = HB.plan(REGION, [override], fc, origin, lambda e, n: 100.0, report, defer_plinth=True)
    assert len(heroes) == 1

    # Test the closing edge with a 1 m terrain node between its two corners.
    heroes[0]["spec"]["footprints"][override["buildings"][0]] = [[1, 3], [3, 3], [3, 1], [1, 1]]
    heroes[0]["spec"]["dims"]["min_plinth_depth_m"] = 1.5
    grid = np.full((5, 5), 100.0)
    grid[2, 1] -= cut_m
    grid = HB.foundation_grade(*np.meshgrid(np.arange(5), np.arange(4, -1, -1)), grid,
                               shapely.box(1, 1, 3, 3), 100, override["foundation_grading"])
    fitted = HB.fit_plinths(heroes, grid, 0, 4, report)
    HB.apply(MeshBuf(), fitted, instances, report)
    assert len(instances) == int(cut_m == 0)
    stale = report["hero_buildings"]["stale"]
    if cut_m == 0:
        assert not stale
    else:
        assert not HB.targets(fitted)
        assert stale[0]["why"] == "asset terrain_below_plinth"
        assert stale[0]["plinth_contact"] == {
            "local_en": [1.0, 2.0], "ground_m": 98.0, "plinth_bottom_m": 98.5, "clearance_m": -0.5,
        }


def test_plinth_contact_includes_a_diagonal_break_inside_a_cell():
    grid = np.array([[98., 100.], [100., 98.]])
    contact = HB.plinth_contact([[0.1, 0.5], [0.9, 0.5], [0.5, 0.9]], grid, 0, 1, 98.5)
    assert contact["local_en"] == pytest.approx([0.5, 0.5])
    assert contact["clearance_m"] == pytest.approx(-0.5)


def test_radule_lantern_has_six_raised_corners_and_lancets_clear_the_cornice(site):
    _, _, _, glb, _ = site
    asset_dims = json.loads((glb.parent / "dims.json").read_text())
    dims = asset_dims["authored_overrides"]
    raw = glb.read_bytes()
    header_len = struct.unpack_from("<I", raw, 12)[0]
    doc = json.loads(raw[20:20 + header_len])
    binary_offset = 28 + header_len

    def positions(mesh, material):
        primitive = next(p for p in mesh["primitives"] if doc["materials"][p["material"]]["name"] == material)
        accessor = doc["accessors"][primitive["attributes"]["POSITION"]]
        view = doc["bufferViews"][accessor["bufferView"]]
        coords = np.frombuffer(raw, dtype="<f4", count=accessor["count"] * 3,
                               offset=binary_offset + view.get("byteOffset", 0))
        return coords.reshape(-1, 3)

    for mesh in doc["meshes"]:
        patina = positions(mesh, "radule_patina")
        tips = np.unique(patina[np.isclose(patina[:, 1], dims["lantern_eaves"]["tip_m"])], axis=0)
        assert len(tips) == 6
        xz = tips[:, [0, 2]] - tips[:, [0, 2]].mean(axis=0)
        bearings = np.sort(np.arctan2(xz[:, 1], xz[:, 0]))
        assert np.diff(np.r_[bearings, bearings[0] + 2 * np.pi]) == pytest.approx([np.pi / 3] * 6, abs=0.01)

        glass = positions(mesh, "glass")
        sill = dims["lancets"]["sill_m"]
        lancets = glass[((glass[:, 1] > 6.7) | np.isclose(glass[:, 1], sill)) & (glass[:, 1] < 16)]
        assert len(lancets) == 36
        assert min(lancets[:, 1]) == pytest.approx(sill)
        assert sill > dims["facade"]["cornice_z_m"][1]

        door = positions(mesh, "wood_planks_stain")
        x0, x1, bottom, top = dims["doors_m"]["37"]
        assert min(door[:, 1]) == pytest.approx(bottom)
        assert max(door[:, 1]) == pytest.approx(top)
        span = np.ptp(door[:, (0, 2)], axis=0)
        assert np.linalg.norm(span) == pytest.approx(x1 - x0, abs=0.001)
        plinth = positions(mesh, "radule_plinth")[:, 1]
        assert np.ptp(plinth) > 1.5
        assert min(plinth) == pytest.approx(-asset_dims["min_plinth_depth_m"])
