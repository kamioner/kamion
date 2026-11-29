"""ADR 0102: visible contact, sign clearance, foundation reach and rigid fence construction."""
import numpy as np
import pytest
from shapely.geometry import LineString

from streetscape import furniture as F, props as P


class Top:
    def __init__(self, fn):
        self.fn = fn

    def top(self, e, n, below=None):
        return self.fn(e, n)


def test_axis_contact_and_local_search_avoid_a_sharp_step():
    flat = lambda e, n: np.zeros_like(e, dtype=float)
    pl = F.Placer(flat, flat, Top(lambda e, n: 1.087 if e >= 0 else 0),
                  Top(lambda e, n: 1.087 if e >= 0 else 0))
    z, step = pl.seat("lamp_12m", (0, 0))
    assert z == 1.087 and step == 1.087
    # Do not bury a metre of visible shaft: shift locally to stable ground, then use a shallow footing.
    pl.add("lamp_12m", (0, 0), 0)
    it = pl.items[-1]
    assert np.hypot(it["e"], it["n"]) <= 1.051
    assert abs(it["e"]) > 0.25
    assert it["z"] == pytest.approx(1.087 if it["e"] > 0 else 0)
    m = P.lamp(12, 2)[0].out()
    v = next(p["V"] for p in m if p["mat"] == "furniture_footing")[:, 2]
    # The native ground probe accepts a support up to 15 cm above the rendered minimum. A deeper hidden block
    # under a deck makes that probe incorrectly select the lower road/terrain instead of the deck.
    assert -0.15 < v.min() < 0 and v.max() > 0


def test_explicit_bridge_lamp_position_and_height_are_preserved():
    flat = lambda e, n: np.zeros_like(e, dtype=float)
    pl = F.Placer(flat, flat, Top(lambda e, n: 1.087 if e >= 0 else 0))
    pl.add("lamp_12m", (0, 0), 0, z=8)
    assert pl.items[-1]["e"] == 0 and pl.items[-1]["z"] == 8
    assert not pl.support_moves


def test_visual_gap_keeps_the_existing_collision_deck_level():
    flat = lambda e, n: np.zeros_like(e, dtype=float)
    pl = F.Placer(flat, flat, Top(lambda e, n: float('nan')), Top(lambda e, n: 8.0))
    assert pl.add('signal_pole', (0, 0), 0) == 8.0


def test_overlapping_visual_ribbon_does_not_raise_a_bridge_pole():
    flat = lambda e, n: np.zeros_like(e, dtype=float)
    pl = F.Placer(flat, flat, Top(lambda e, n: 14.0), Top(lambda e, n: 8.0))
    assert pl.add('lamp_12m', (0, 0), 0, z=8.0) == 8.0


def test_sign_assembly_keeps_legal_clearance_on_kerb():
    flat = lambda e, n: np.zeros_like(e, dtype=float)
    pl = F.Placer(flat, flat, Top(lambda e, n: 0.16))
    F.sign_assembly(pl, (0, 0), (0, 1), ["B-33_50"], "unit", sidewalk=True)
    post, plate = pl.items
    assert post["z"] == 0.16
    from roads import standards as S
    assert plate["z"] - S.SIGN_SIZE["disc"] / 2 - post["z"] == pytest.approx(S.SIGN_H_SIDEWALK)


@pytest.mark.parametrize("kind,height", [("concrete", 9), ("steel", 8)])
def test_lamp_lods_keep_material_slot_count_and_no_degenerate_triangles(kind, height):
    for mesh in P.lamp_old(height, kind)[:2]:
        prims = mesh.out()
        assert len(prims) == 4
        for p in prims:
            a, b, c = np.moveaxis(p["V"][p["T"]], 1, 0)
            assert np.all(np.linalg.norm(np.cross(b-a, c-a), axis=1) > 1e-10)


class Buffer:
    def __init__(self):
        self.parts = []

    def add(self, layer, mat, V, UV, T, **kwargs):
        self.parts.append((layer, mat, np.asarray(V), np.asarray(T)))


def test_panel_fence_keeps_regular_corner_posts_and_follows_the_grade():
    buf = Buffer()
    lin = F.Lin(buf, lambda e, n: 0.4 * e)
    F.panel_fence(lin, LineString([(0, 0), (4, 0), (4, 2)]), "fence_green", "test")
    mesh = [v for layer, mat, v, t in buf.parts if mat == "fence_green_mesh"]
    for v in mesh:
        top = v[len(v)//2:]
        from roads import standards as S
        assert np.max(np.abs(top[:,2]-.4*top[:,0]-S.FENCE_H)) < .02
    posts = next(v for layer, mat, v, t in buf.parts if mat == "fence_green")
    for v in posts.reshape(-1, 8, 3):
        e = v[:, 0].mean()
        assert v[:, 2].min() == pytest.approx(0.4 * e - 0.3)
    assert any(np.allclose(v[:, :2].mean(axis=0), [4, 0]) for v in posts.reshape(-1, 8, 3))


def test_shared_posts_keep_explicit_bridge_height_without_sampling_terrain():
    buf = Buffer()
    lin = F.Lin(buf, lambda e, n: np.zeros_like(e))
    lin.posts('barrier_post', np.array([[0., 0.], [4., 0.]]), 2., .06, .04, 1., zb=np.array([8., 8.]))
    v = buf.parts[0][2]
    assert v[:, 2].min() == pytest.approx(7.7)
    assert v[:, 2].max() == pytest.approx(9.)


@pytest.mark.parametrize("arm", [-1, 1])
def test_lamp_heritage_medallion_faces_point_outwards(arm):
    lod0, _, _ = P.lamp_heritage()
    iron = next(part for part in lod0.out() if part["mat"] == "fence_anthracite")
    triangles = iron["V"][iron["T"]]
    centres = triangles[:, 0]
    medallion = np.isclose(centres[:, 1], arm * 0.35) & np.isclose(centres[:, 2], 3.57)
    for face in (-1, 1):
        a, b, c = np.moveaxis(triangles[medallion & np.isclose(centres[:, 0], face * 0.008)], 1, 0)
        assert len(a) == 6
        assert np.count_nonzero(np.cross(b - a, c - a)[:, 0] * face > 0) == 6


def test_lamp_heritage_prototype_lods_optics_and_tykocin_override():
    import json
    import struct
    from pathlib import Path
    import yaml

    repo = Path(__file__).resolve().parents[2]
    m, l1, col = P.lamp_heritage()
    assert col is not None and len(col.out()) == 1
    p0, p1 = m.out(), l1.out()
    assert {p["mat"] for p in p0} == {"fence_anthracite", "lamp_glass"}
    assert {p["mat"] for p in p1} == {"fence_anthracite", "lamp_glass"}
    t0 = sum(len(p["T"]) for p in p0)
    t1 = sum(len(p["T"]) for p in p1)
    assert 0 < t1 < t0
    for mesh in (m, l1):
        for p in mesh.out():
            a, b, c = np.moveaxis(p["V"][p["T"]], 1, 0)
            assert np.all(np.linalg.norm(np.cross(b - a, c - a), axis=1) > 1e-10)
    v_all = np.concatenate([p["V"] for p in p0])
    assert -0.15 < v_all[:, 2].min() < 0.0
    assert v_all[:, 2].max() == pytest.approx(P.LAMP_HERITAGE_H_M, abs=0.05)
    # ADR 0191 LuminairesFromGlass: symmetric glass span across +-y must exceed DoubleSpanM (1.0 m)
    v_glass = next(p["V"] for p in p0 if p["mat"] == "lamp_glass")
    assert np.ptp(v_glass[:, 1]) >= 1.0 and abs(v_glass[:, 1].mean()) < 0.05

    # Exported library & metadata
    meta = json.loads((repo / "art-source/world/props/props_meta.json").read_text(encoding="utf-8"))["prototypes"]
    assert "lamp_heritage_4m" in meta and meta["lamp_heritage_4m"]["tris_lod1"] < meta["lamp_heritage_4m"]["tris_lod0"]
    raw = (repo / "art-source/world/props/street_props.glb").read_bytes()
    jlen = struct.unpack_from("<I", raw, 12)[0]
    nodes = {nd["name"] for nd in json.loads(raw[20:20 + jlen].decode("utf-8"))["nodes"]}
    assert {"lamp_heritage_4m", "lamp_heritage_4m.lod1", "lamp_heritage_4m.col", "lamp_heritage_4m.contact"} <= nodes

    # Tykocin Rynek override wiring
    ov = (yaml.safe_load((repo / "Data/Regions/tykocin/overrides.yaml").read_text(encoding="utf-8")) or {})["overrides"]
    mp = F.osm_lamp_overrides(ov)
    expected_nodes = set(range(3051976115, 3051976125))
    assert expected_nodes <= set(mp)
    assert all(mp[nid]["proto"] == "lamp_heritage_4m" and mp[nid]["face_nearest_road"] for nid in expected_nodes)
    # Placer uses lamp_heritage_4m override with road-facing yaw
    from types import SimpleNamespace
    from roads.geom import Polyline
    flat = lambda e, n: np.zeros_like(e, dtype=float)
    pl = F.Placer(flat, flat)
    chain = SimpleNamespace(meta={}, roundabout=False, length=100.0,
                          line=Polyline(np.array([[0.0, 10.0], [100.0, 10.0]])),
                          section=lambda *_: SimpleNamespace(cls="X", highway="service", provenance={}))
    net = SimpleNamespace(chains=[chain], sections={}, sec_list=[])
    nodes_osm = [{"osm_node": 3051976120, "tags": {"highway": "street_lamp"}, "geometry": {"coordinates": [50.0, 5.0]}}]
    rep = {}
    F.lamps(pl, net, nodes_osm, np.array([0.0, 0.0]), rep, ov)
    assert rep["lamps"]["osm"] == 1 and rep["lamps"]["osm_overridden"] == 1
    assert pl.items[0]["p"] == "lamp_heritage_4m" and pl.items[0]["yaw"] == pytest.approx(0.0, abs=1e-4)

