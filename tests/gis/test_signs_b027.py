"""B-027: replay measurements on cropped triangles from existing High exports."""
import json
import math
from pathlib import Path
from types import SimpleNamespace

import numpy as np
import pytest
from scipy.spatial.transform import Rotation

from streetscape import furniture as FU, gate3_landmarks as G3, props as PP, signs as SG
from streetscape.signs_route import parse_traffic_sign

pytestmark = pytest.mark.unit
FIXTURES = Path(__file__).with_name("fixtures") / "b027"


def fixture(name):
    return json.loads((FIXTURES / f"anchor_{name}.json").read_text(encoding="utf-8-sig"))


def surface(triangles):
    verts = np.asarray(triangles).reshape(-1, 3)
    part = SimpleNamespace(layer="road", mat="test_surface", V=verts, T=np.arange(len(verts)).reshape(-1, 3))
    return FU.SurfaceTop([part])


def constant(z):
    return lambda e, n: np.full_like(e, z, dtype=float)


def test_d6_clearance_on_actual_chodnik_from_c_1_4(monkeypatch):
    record = fixture("c_1_4")
    old_post, old_plate = record["post"], record["plate"]
    sidewalk = surface(record["sidewalk_triangles"])
    pl = FU.Placer(constant(old_post["z"]), sidewalk_surface=sidewalk)
    p = np.array([old_post["e"], old_post["n"]])
    yaw = old_post["yaw"]
    monkeypatch.setattr(FU, "sign_wear_params", lambda *a, **k: (old_post["tilt"], [0] * 4, [0] * 4))
    FU.sign_assembly(pl, p, (-math.sin(yaw), math.cos(yaw)), ["D-6"], old_post["src"])
    post, plate = pl.items
    face = next(q["V"] for q in PP.plate("D-6")[0].out() if q["mat"] == "sign_D-6")
    e, n, z = Rotation.from_euler("z", yaw).apply(face).T
    tx, ty = old_post["tilt"]

    def bottom():
        xyz = np.column_stack((e, z + plate["pivot_dy"], n))
        posed = Rotation.from_euler("zx", [-tx, ty], degrees=True).apply(xyz)
        return plate["z"] - plate["pivot_dy"] + posed[:, 1].min()

    assert plate["z"] == pytest.approx(old_plate["z"], abs=0.001)
    z_walk = sidewalk.max_over(FU.sign_footprint(p, yaw, 0.6))
    assert z_walk == pytest.approx(128.53922, abs=1e-5)
    assert bottom() - z_walk < 2.20
    height = post["sz"]
    pl.refit_sign_clearance()
    assert bottom() - z_walk >= 2.20
    assert post["sz"] > height
    placed = [dict(it) for it in pl.items]
    pl.refit_sign_clearance()
    assert pl.items == placed


@pytest.mark.parametrize(("name", "limit", "surface_z"), [
    ("ec-island-f10", 2.20, 139.499),
    ("F-10-proba-DK65", 2.00, 134.484),
])
def test_f10_measures_from_the_exported_surface(name, limit, surface_z):
    record = fixture(name)
    spec = record["case"]
    terrain = surface(record["surfaces"]["terrain"])
    ground = surface(record["surfaces"]["road_paved"])
    sidewalk = surface(record["surfaces"]["sidewalk"])
    base = constant(record["base_z"])
    pl = FU.Placer(base, zground=base, surf=ground, sidewalk_surface=sidewalk,
                   zvis=lambda e, n: np.array([terrain.top(x, y) for x, y in zip(e, n)]))
    monkeypatch_registry = dict(G3.PROTOS)
    try:
        g3 = G3.build(pl, None, {"nodes": []}, [spec], np.zeros(2), {}, {})["signs"][0]
        mesh = G3.PROTOS[g3["proto"]][0].out()[0]
        face = mesh["V"][np.isclose(mesh["V"][:, 1], FU.SIGN_FACE_DEPTH)]
        assert g3["minimum_m"] == limit
        assert g3["surface_z"] == pytest.approx(surface_z, abs=0.001)
        assert pl.items[0]["z"] + face[:, 2].min() - surface_z >= limit
        assert record["base_z"] + spec.get("lower_edge_m", 2.0) - surface_z < limit
    finally:
        G3.PROTOS.clear()
        G3.PROTOS.update(monkeypatch_registry)


@pytest.mark.parametrize(("code", "reverse"), [("D-19", "D-20"), ("D-20", "D-19")])
def test_taxi_plate_has_two_sourced_faces(code, reverse):
    assert parse_traffic_sign(f"PL:{code}") == [code]
    assert SG.is_known(code)
    assert SG.face(code)[1].size == (1240, 600)
    for lod in PP.plate(code)[:2]:
        prims = {p["mat"]: p for p in lod.out()}
        front, back = (prims[f"sign_{c}"] for c in (code, reverse))
        for face in (front, back):
            assert np.ptp(face["V"][:, [0, 2]], axis=0) == pytest.approx((0.620, 0.300))
        assert front["V"][:, 1].min() > back["V"][:, 1].max()
        assert front["UV"][:, 0] == pytest.approx(1 - back["UV"][:, 0])
