"""B-022: the authored EC island uses the production landmark/prototype path."""

from types import SimpleNamespace

import numpy as np
import pytest
from shapely.geometry import box

from roads import pipeline
from roads import standards as S
from streetscape import furniture as FU, gate3_landmarks as G3, props as PP
from streetscape import signs as SG


def _cluster():
    return [o for o in pipeline.load_overrides("bialystok-industrial-c")
            if o["id"].startswith("ec-island-") and o["kind"] in ("gate3_sign", "gate3_lamp")]


def _place(overrides, **kwargs):
    pl = FU.Placer(lambda e, n: np.full_like(e, 140.0, dtype=float))
    boards = {}
    report = G3.build(pl, None, {"nodes": []}, overrides, (0, 0), boards, {}, **kwargs)
    return pl, report, boards


def _face_bounds(mesh):
    primitive, = mesh.out()
    vertices, uv = primitive["V"], primitive["UV"]
    face = vertices[uv[:, 0] < 0.94]
    return face.min(axis=0), face.max(axis=0)


def test_ec_stack_matches_photo_heights_without_resizing_elsewhere():
    _, report, _ = _place(_cluster())
    sign = next(s for s in report["signs"] if s["id"] == "ec-island-a7-c12")
    assert sign["face_confidence"] == {"C-12": "UNVERIFIED"}
    for lod in G3.prototypes()[sign["proto"]][:2]:
        low, high = _face_bounds(lod)
        assert high[0] - low[0] == pytest.approx(0.72)
        assert low[2] == pytest.approx(2.58)
        assert high[2] == pytest.approx(3.56 + 0.72 * 3**0.5 / 2)
        mesh, = lod.out()
        # Rear flange extends behind the back, within the original face outline.
        rim = np.isclose(mesh["V"][:, 1], S.SIGN_POST_D / 2)
        assert np.any(rim & (np.abs(mesh["V"][:, 0]) > 0.26))
    assert G3.face_dim("A-7")[1] == pytest.approx(0.90)
    assert G3.face_dim("C-12")[1] == pytest.approx(0.60)


def test_crossing_face_has_both_symbols_and_a_flush_panel():
    _, report, _ = _place(_cluster())
    sign = next(s for s in report["signs"] if s["id"] == "ec-island-d6")
    assert sign["faces"] == ["D-6b", "D-6b-panel"]
    assert sign["face_confidence"] == {"D-6b-panel": "UNVERIFIED"}
    assert sign["travel_bearing_deg"] == 195
    for lod in G3.prototypes()[sign["proto"]][:2]:
        low, high = _face_bounds(lod)
        assert low[2] == pytest.approx(2.10)
        assert high[2] == pytest.approx(2.80)
        assert np.any(np.isclose(lod.out()[0]["V"][:, 2], 2.20))
    pixels = np.asarray(G3.draw_face("D-6b", 252, 252))
    black = np.all(pixels == SG.BLACK, axis=2)
    assert black[108:191, 44:130].sum() > 200  # cyclist
    assert black[122:208, 132:192].sum() > 200  # pedestrian


def test_plate_and_lamp_share_the_paved_island_anchor():
    island = SimpleNamespace(poly=box(539, -743, 540, -742), id="test-island", top_z=lambda p: 140.12)
    carriage = box(530, -750, 550, -735)
    items = [o for o in _cluster() if o["kind"] == "gate3_lamp" or "mount_lamp" in o]
    pl, report, _ = _place(items, islands=[island], carriage=carriage)
    assert report["stale"] == []
    assert report["signs"][0]["island"] == "test-island"
    FU.clear_carriageway(pl, carriage, pl.zsurf, {})
    lamp, mounted = pl.items
    assert lamp["p"] == "lamp_flush_10m"
    assert [lamp[k] for k in ("e", "n", "z")] == [mounted[k] for k in ("e", "n", "z")] == [539.7, -742.6, 140.12]
    assert mounted["yaw"] == pytest.approx(G3.PP_yaw(G3._bearing_vec(310)), abs=0.0001)
    prototypes = PP.build_all([], {})
    lod0, lod1, collision = prototypes[mounted["p"]]
    assert collision is None
    for lod in (lod0, lod1):
        vertices = lod.out()[0]["V"]
        assert vertices[:, 0].min() == pytest.approx(-1.20)
        assert vertices[:, 0].max() == pytest.approx(0.0)
        assert vertices[:, 2].min() == pytest.approx(3.10)
        assert vertices[:, 2].max() == pytest.approx(3.35)
    for lod in prototypes["lamp_flush_10m"][:2]:
        assert "concrete_base" not in lod.prims
        shaft = lod.prims["steel_galv"][0][0]
        assert shaft[:, 2].min() < 0
        assert np.hypot(*shaft[0, :2]) == pytest.approx(0.105)


def test_missing_mount_is_stale():
    mounted = next(o for o in _cluster() if "mount_lamp" in o)
    pl, report, _ = _place([mounted])
    assert pl.items == []
    assert "ec-island-lamp" in report["stale"][0]
