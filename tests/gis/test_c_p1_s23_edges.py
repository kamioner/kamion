"""c-p1-s23 (REVIEW-2026-11-14-s20-gate3-phone P1-1 / P1-2 / P2-10) on synthetic data, no Data/raw:
- back-of-sidewalk flange over open ground -> edging BACK_EDGE_FACE_M + grass batter (":vg", merged into the terrain);
  kept where a hard footprint lies beyond the edge;
- walled-ramp mask: ground beside a walled run is excluded from clamp_under_decks, ground beside a span is not;
- ramp wall courses: v = absolute height (level courses on a sloping foot)."""
import sys
from pathlib import Path
from types import SimpleNamespace

import numpy as np

REPO = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPO / "tools" / "worldgen"))

from roads import meshing as M  # noqa: E402
from roads import standards as S  # noqa: E402
from terrain_mesh import conform as CF  # noqa: E402


def _hf(n=41, x0=-20.0, y1=20.0, z=100.0):
    return SimpleNamespace(z=np.full((n, n), z), x0=x0, y1=y1)


def _flange(buf, x0, x1, y, top, depth, out=(0.0, 1.0), stations=6):
    """vertical flange along E at N = y, facing +N (outward), rows [top, bottom] per station like _emit_strip."""
    xs = np.linspace(x0, x1, stations)
    rows = [[[x, y, top], [x, y, top - depth]] for x in xs]
    V = np.array(rows).reshape(-1, 3)
    T = M.grid_tris(stations, 2)
    buf.add("road", "curb_concrete", V, V[:, :2].copy(), T, src="w1:L")
    buf.parts[-1].back_out = np.tile(np.asarray(out, float), (stations, 1))
    return buf.parts[-1]


def test_back_flange_over_open_ground_becomes_edging_and_batter():
    buf = M.MeshBuf()
    p = _flange(buf, -5, 5, 0.0, 100.30, S.FLANGE_DEPTH)
    hard = np.zeros((41, 41), bool)
    rep = M.back_flange_batter(buf, hard, _hf())
    assert rep["parts"] == 1 and rep["stations_battered"] == 6
    # concrete face cut to the edging
    face = p.V[0::2, 2] - p.V[1::2, 2]
    assert np.allclose(face, M.BACK_EDGE_FACE_M)
    g = [q for q in buf.parts if q.src.endswith(":vg")]
    assert len(g) == 1 and g[0].mat == "verge_grass" and not g[0].footprint
    Vg = g[0].V
    # batter foot is the old flange foot, run = (depth - edging) * VERGE_SKIRT_SLOPE outward (+N)
    assert np.allclose(Vg[1::2, 2], 100.30 - S.FLANGE_DEPTH)
    assert np.allclose(Vg[1::2, 1], (S.FLANGE_DEPTH - M.BACK_EDGE_FACE_M) * S.VERGE_SKIRT_SLOPE)
    assert np.allclose(Vg[0::2, 2], 100.30 - M.BACK_EDGE_FACE_M)
    # faces up-and-outward (normal z > 0, normal N > 0): same winding as the outward flange
    a, b, c = (Vg[g[0].T[:, k]] for k in range(3))
    nrm = np.cross(b - a, c - a)
    flange_n = np.cross(*(p.V[p.T[0, k]] - p.V[p.T[0, 0]] for k in (1, 2)))
    assert np.all(np.sign(nrm[:, 1]) == np.sign(flange_n[1])) and np.all(np.abs(nrm[:, 2]) > 0)


def test_back_flange_next_to_hard_footprint_is_kept():
    buf = M.MeshBuf()
    p = _flange(buf, -5, 5, 0.0, 100.30, S.FLANGE_DEPTH)
    hard = np.zeros((41, 41), bool)
    hard[: 20 - 0, :] = True          # rows j < 20 = N > 0 (y1 - j): a paving beyond the edge
    hard[19, :] = True
    V0 = p.V.copy()
    rep = M.back_flange_batter(buf, hard, _hf())
    assert rep["stations_battered"] == 0
    assert np.array_equal(p.V, V0) and not any(q.src.endswith(":vg") for q in buf.parts)


def test_partly_free_flange_has_no_vertical_grass():
    buf = M.MeshBuf()
    _flange(buf, -10, 10, 0.0, 100.30, S.FLANGE_DEPTH, stations=11)
    hard = np.zeros((41, 41), bool)
    hard[:20, 20:] = True                     # paving beyond the east half only
    M.back_flange_batter(buf, hard, _hf())
    g = [q for q in buf.parts if q.src.endswith(":vg")][0]
    a, b, c = (g.V[g.T[:, k]] for k in range(3))
    nrm = np.cross(b - a, c - a)
    nz = np.abs(nrm[:, 2]) / np.linalg.norm(nrm, axis=1)
    assert nz.min() > CF.GRASS_STEEP_NZ                  # no face steeper than the verge-strip QA limit


def test_tight_inner_corner_keeps_flange():
    """outward vectors converging on a 0.6 m radius: the batter foot would fold back -> concrete flange kept"""
    buf = M.MeshBuf()
    a = np.linspace(0, np.pi / 2, 7)
    C = np.column_stack([0.6 * np.cos(a), 0.6 * np.sin(a)])
    V = np.array([[[x, y, 100.3], [x, y, 99.8]] for x, y in C]).reshape(-1, 3)
    buf.add("road", "curb_concrete", V, V[:, :2].copy(), M.grid_tris(7, 2), src="j:x:corner0")
    buf.parts[-1].back_out = -C / 0.6                     # toward the centre
    M.back_flange_batter(buf, np.zeros((41, 41), bool), _hf())
    assert not any(q.src.endswith(":vg") for q in buf.parts)
    conc = [q for q in buf.parts if q.mat == "curb_concrete"]
    assert sum(len(q.T) for q in conc) == 12
    assert all(np.isclose(q.V[1::2, 2], 99.8).all() for q in conc)


def test_oblique_out_still_gives_a_1_in_2_batter():
    """OUT 45 deg off the edge normal (junction corner / miter): the batter is laid square to the edge"""
    buf = M.MeshBuf()
    _flange(buf, -5, 5, 0.0, 100.30, S.FLANGE_DEPTH, out=(0.7071, 0.7071))
    M.back_flange_batter(buf, np.zeros((41, 41), bool), _hf())
    g = [q for q in buf.parts if q.src.endswith(":vg")][0]
    a, b, c = (g.V[g.T[:, k]] for k in range(3))
    nrm = np.cross(b - a, c - a)
    nz = np.abs(nrm[:, 2]) / np.linalg.norm(nrm, axis=1)
    assert np.allclose(nz, 1 / np.hypot(1, 1 / S.VERGE_SKIRT_SLOPE), atol=1e-6)
    # 80 deg off: kept as a flange
    buf = M.MeshBuf()
    _flange(buf, -5, 5, 0.0, 100.30, S.FLANGE_DEPTH, out=(0.985, 0.174))
    M.back_flange_batter(buf, np.zeros((41, 41), bool), _hf())
    assert not any(q.src.endswith(":vg") for q in buf.parts)


def test_untagged_flange_untouched():
    buf = M.MeshBuf()
    xs = np.linspace(-5, 5, 4)
    V = np.array([[[x, 0, 100.3], [x, 0, 99.8]] for x in xs]).reshape(-1, 3)
    buf.add("road", "curb_concrete", V, V[:, :2].copy(), M.grid_tris(4, 2), src="kerb")
    rep = M.back_flange_batter(buf, np.zeros((41, 41), bool), _hf())
    assert rep["parts"] == 0 and len(buf.parts) == 1


def test_walled_mask_spares_ground_from_deck_clamp():
    from roads.build_world import walled_ramp_mask
    s = np.arange(0.0, 31.0, 1.0)
    P = np.column_stack([s - 15.0, np.zeros_like(s)])
    walled = s <= 15.0
    bridge = np.ones_like(s, bool)                       # walled stations are bridge stations (mark_walled_ramps)

    def frame(ss):
        return np.tile([1.0, 0.0], (len(ss), 1)), np.tile([0.0, 1.0], (len(ss), 1))
    line = SimpleNamespace(s=s, p=P, frame=frame)
    c = SimpleNamespace(meta={"walled": walled}, bridge=bridge, line=line, hw=np.full(len(s), 3.5))
    hf = _hf()
    m = walled_ramp_mask(SimpleNamespace(chains=[c]), hf)
    j0 = int(round(hf.y1 - 0.0))
    # beside the walled run (E -10, N 5.5+1 = edge + 1 node) excluded from the clamp, beside the span (E +10) not
    assert m[int(round(hf.y1 - 6.0)), int(round(-10 - hf.x0))]
    assert not m[int(round(hf.y1 - 6.0)), int(round(10 - hf.x0))]
    assert m[j0, int(round(-10 - hf.x0))]
    # clamp: deck at 101.0 all along, ground at 100.8 beside it -> pit dug only beside the span
    deck = np.full(hf.z.shape, -np.inf)
    deck_mask = np.zeros(hf.z.shape, bool)
    deck_mask[j0 - 5: j0 + 6, :] = True
    deck[deck_mask] = 101.0
    z = np.full(hf.z.shape, 100.8)
    out = CF.clamp_under_decks(z, deck, deck_mask, 0.6, m)
    jb = j0 - 6                                          # first row beside the deck edge
    assert out[jb, int(round(-10 - hf.x0))] == 100.8     # walled: untouched
    assert out[jb, int(round(10 - hf.x0))] < 100.2       # span: cleared below the soffit
    # stage's second pass: ground under a walled ramp never reaches its surface (ramp toe, -0.003 m before)
    hi = np.full(hf.z.shape, 101.2)
    out2 = CF.clamp_under_decks(hi, deck, deck_mask & m, CF.TERRAIN_UNDER_WALLED - 0.3, np.zeros_like(m))
    assert np.isclose(out2[j0, int(round(-10 - hf.x0))], 101.0 - CF.TERRAIN_UNDER_WALLED)
    assert out2[j0, int(round(10 - hf.x0))] == 101.2     # span part untouched by this pass


def test_putry_fascia_and_wall_materials():
    """B-024: the painted strip has no texture, the two wall types tile independently."""
    from streetscape.materials import M as materials

    red = materials["bridge_fascia_red"]
    assert not red.get("texture_set")
    r, g, b = red["color"]
    assert r > max(g, b)
    wall = materials["ramp_wall_putry"]
    control = materials["ramp_wall_blocks"]
    assert wall["set_tile"] and control["set_tile"]
    assert wall["texture_set"] == "concrete_panels_putry"
    assert wall["texture_set"] != control["texture_set"]


def test_ramp_wall_courses_level():
    buf = M.MeshBuf()
    A = np.array([[0, 0, 100.0], [5, 0, 99.0], [10, 0, 100.5]])      # foot follows a dipping ground
    B = np.array([[0, 0, 103.0], [5, 0, 103.5], [10, 0, 104.0]])
    M._strip(buf, "bridge", "ramp_wall_blocks", A, B, "x:ramp_wall", both=False, v_abs=True)
    p = buf.parts[-1]
    # v - z is constant over all vertices -> courses level
    d = p.UV[:, 1] - p.V[:, 2]
    assert np.allclose(d, d[0])
    # If two sections of a tiled precast wall have different lowest ground
    # levels, the phase of the horizontal joints must still agree.
    M._strip(buf, "bridge", "ramp_wall_putry", A[:2], B[:2], "x:ramp_wall", both=False, v_abs=True)
    M._strip(buf, "bridge", "ramp_wall_putry", A[[0, 2]], B[[0, 2]],
             "x:ramp_wall", both=False, v_abs=True)
    for wall in buf.parts[-2:]:
        np.testing.assert_allclose(wall.UV[:, 1] - wall.V[:, 2], d[0], rtol=0, atol=1e-5)
        # A horizontal shelf would have a nonzero vertical normal component.
        a, b, c = wall.V[wall.T].transpose(1, 0, 2)
        normals = np.cross(b - a, c - a)
        assert np.all(np.linalg.norm(normals, axis=1) > 0)
        np.testing.assert_allclose(normals[:, 2], 0)
    M._strip(buf, "bridge", "ramp_wall_blocks", A, B, "x:ramp_wall", both=False)
    q = buf.parts[-1]
    assert np.allclose(q.UV[:3, 1], 0.0)                 # default unchanged (v from the foot)
