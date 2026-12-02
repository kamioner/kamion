"""ADR 0110 (junctions r4 + barriers): verge strips behind kerbs, bridge barrier-railing, guardrail terminals,
Douglas-Peucker of long runs, the P-9 guidance arrow, world numbers of the built region."""
import json
import sys
from pathlib import Path

import numpy as np
import pytest
from shapely.geometry import Polygon

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))
from roads import standards as S  # noqa: E402
from roads.geom import dp_keep  # noqa: E402
from roads.markings import arrow_glyph  # noqa: E402
from roads.meshing import MeshBuf, _emit_verge  # noqa: E402
from streetscape import furniture as FU  # noqa: E402

REGION = ROOT / "Data" / "Regions" / "bialystok-industrial-c"


def test_dp_keep_drops_collinear_points_and_keeps_the_tolerance():
    x = np.arange(0.0, 101.0)
    P = np.column_stack([x, np.zeros_like(x), 100.0 + 0.02 * x])          # straight, graded
    assert dp_keep(P, 0.01).sum() == 2
    # arc R = 300 m: the dropped points stay within the tolerance
    a = x / 300.0
    Q = np.column_stack([300.0 * np.sin(a), 300.0 * (1 - np.cos(a)), np.zeros_like(x)])
    k = dp_keep(Q, 0.01)
    assert 2 < k.sum() < len(Q) / 2
    idx = np.where(k)[0]
    for i0, i1 in zip(idx[:-1], idx[1:]):
        ab = Q[i1] - Q[i0]
        for q in Q[i0 + 1:i1]:
            t = np.clip((q - Q[i0]) @ ab / (ab @ ab), 0, 1)
            assert np.linalg.norm(q - Q[i0] - t * ab) <= 0.01 + 1e-9


def _verge(vw, kap=None, n=60):
    buf = MeshBuf()
    G = np.column_stack([np.arange(n, dtype=float), np.zeros(n)])
    OUT = np.tile([0.0, 1.0], (n, 1))
    zg = 100.0 + 0.01 * G[:, 0]
    _emit_verge(buf, G, OUT, zg, np.full(n, S.KERB_HEIGHT), np.asarray(vw, float),
                np.zeros(n) if kap is None else kap, np.full(n, 3.5), False, "c:test:L:vg")
    return buf


def _slopes(p):
    t = p.V[p.T]
    nrm = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])
    return np.abs(nrm[:, 2]) / np.maximum(np.linalg.norm(nrm, axis=1), 1e-12)


def _top_skirt(buf):
    """(flat top strips, battered skirts) of the verge parts: the top rises 2 % outward, the skirt falls 1 : 1.5."""
    top = [p for p in buf.parts if _slopes(p).min() > 0.99]
    return top, [p for p in buf.parts if not any(p is q for q in top)]


def test_verge_strip_sits_at_the_kerb_crown_and_ends_in_a_1_to_2_skirt():
    buf = _verge(np.full(60, 1.0))
    top, skirt = _top_skirt(buf)
    assert len(top) == 1 and len(skirt) == 1 and top[0].mat == "verge_grass"
    # straight graded kerb: one quad per strip (Douglas-Peucker), not one per station
    assert len(top[0].T) == 2 and len(skirt[0].T) == 2
    V = top[0].V
    inner = V[np.isclose(V[:, 1], S.KERB_TOP_W)]
    assert np.allclose(inner[:, 2], 100.0 + 0.01 * inner[:, 0] + S.KERB_HEIGHT)          # kerb crown
    assert np.isclose(V[:, 1].max(), S.KERB_TOP_W + 1.0)
    assert _slopes(skirt[0]).min() > 0.88                                                 # 1 : 2 = 0.894 (QA wall < 0.80)
    assert np.isclose(skirt[0].V[:, 1].max(), S.KERB_TOP_W + 1.0 + S.FLANGE_DEPTH * S.VERGE_SKIRT_SLOPE)


def test_verge_strip_runs_out_over_two_metres_without_steep_faces():
    vw = np.full(60, 1.0)
    vw[:20] = 0.0                                   # e.g. a sidewalk starts / a bridge
    buf = _verge(vw)
    for p in buf.parts:
        # as terrain_mesh.conform.terrain_walls: a grass face steeper than ~1:1.33 counts when it is > 0.15 m tall
        tz = p.V[p.T][:, :, 2]
        steep = _slopes(p) < 0.80
        assert not (steep & (tz.max(1) - tz.min(1) > 0.15)).any(), "steep grass face where the strip starts"
        assert p.V[np.unique(p.T)][:, 0].min() >= 19.0 - 1e-6       # nothing before the last station without a strip
    top = _top_skirt(buf)[0][0]
    V = top.V[np.unique(top.T)]
    w_at = lambda x: V[np.isclose(V[:, 0], x)][:, 1].max() - S.KERB_TOP_W   # noqa: E731
    assert np.isclose(w_at(19.0), 0.0, atol=1e-6) and np.isclose(w_at(21.0), 1.0, atol=1e-6)   # 1 m per 2 m


def test_verge_radius_transition_keeps_the_skirt_sloped_on_inside_of_bend():
    """D94: an independently clipped radius envelope made a nominal 1:2 skirt almost vertical."""
    s = np.arange(-12.0, 12.01, 0.15)
    theta = (np.pi / 4) * (1 + np.tanh(s / 3))
    out = np.column_stack([-np.sin(theta), np.cos(theta)])
    centre = np.cumsum(np.column_stack([np.cos(theta), np.sin(theta)]) * 0.15, axis=0)
    hw = np.full(len(s), 2.75)
    curvature = (np.pi / 12) / np.cosh(s / 3) ** 2
    buf = MeshBuf()
    _emit_verge(buf, centre + out * hw[:, None], out, np.zeros(len(s)), np.full(len(s), S.KERB_HEIGHT),
                np.ones(len(s)), curvature, hw, False, "c:radius-transition:L:vg")
    assert len(buf.parts) == 2
    for p in buf.parts:
        ext = np.ptp(p.V[p.T][:, :, 2], axis=1)
        assert not ((_slopes(p) < 0.80) & (ext > 0.15)).any()


def test_verge_strip_on_the_inside_of_a_curve_keeps_its_slope():
    buf = _verge(np.full(60, 3.0), kap=np.full(60, 1.0 / 5.0))      # R = 5 m, carriageway half width 3.5 m
    for p in buf.parts:
        assert _slopes(p).min() > 0.80
        assert p.V[:, 1].max() <= 0.9 * 5.0 - 3.5 + 1e-6 or p.V[:, 1].max() <= 0.3 + 1e-6 + 1.0


class _Lin(FU.Lin):
    def __init__(self, z0=0.0):
        super().__init__(MeshBuf(), lambda e, n: np.full(len(np.atleast_1d(e)), z0))


def _rail(n=80, tall=None, term=(True, True)):
    lin = _Lin(10.0)       # ground at the foot line (ADR 0159: terminals follow lower ground)
    P = np.column_stack([np.arange(n, dtype=float), np.zeros(n)])
    FU.guardrail(lin, P, np.full(n, 10.0), "c:test:R:bridge", tall, term)
    return lin.buf.parts


def _is_beam(p):
    """W-beam part (ADR 0117): 6 flat facets = 12 vertex rows, UV v spans the unrolled profile (0 .. 0.472 m)."""
    return p.mat == "barrier_steel" and abs(float(p.UV[:, 1].max()) - FU._w_unrolled()[0]) < 1e-6 \
        and float(p.UV[:, 1].min()) == 0.0


def _is_posts(p):
    """C posts: the web of each post drawn from both sides = 8 vertices / 4 triangles (ADR 0117; flanges: a single-sided part)."""
    return p.mat == "barrier_steel" and len(p.V) % 8 == 0 and len(p.T) == len(p.V) // 2 and not _is_beam(p) \
        and float(np.ptp(p.V[:, 2])) > 0.6          # (the spacer blocks are 0.16 m high)


def _posts(parts):
    return [p for p in parts if p.layer in ("furniture", "bridge") and _is_posts(p)]


def test_guardrail_free_ends_are_turned_down_and_the_beam_is_decimated():
    parts = _rail()
    beam = [p for p in parts if p.layer == "furniture" and _is_beam(p)][0]
    z = beam.V[:, 2] - 10.0
    assert np.isclose(z.max(), S.GUARDRAIL_H)
    ends = beam.V[(beam.V[:, 0] < 0.5) | (beam.V[:, 0] > 78.5)]
    # ADR 0159: the end is sunk - beam top GUARDRAIL_TERMINAL_END_TOP, its bottom edge below the foot line
    assert np.isclose((ends[:, 2] - 10.0).max(), S.GUARDRAIL_TERMINAL_END_TOP)
    assert (ends[:, 2] - 10.0).min() < -0.15
    # The eased terminals need extra stations. The long straight section is still one span.
    assert len(beam.V) <= 12 * 8
    stations = np.unique(beam.V[:, 0])
    assert np.diff(stations).max() >= 79 - 2 * S.GUARDRAIL_TERMINAL_M
    posts = _posts(parts)[0]
    assert posts.V[:, 0].min() >= S.GUARDRAIL_TERMINAL_M - 0.2        # full-height posts start behind the terminal
    # ADR 0159: one short post in the middle of each terminal (the beam does not hang 4 m without a support)
    tp = min((p for p in _posts(parts) if p.V[:, 0].min() < S.GUARDRAIL_TERMINAL_M - 0.5), key=lambda p: len(p.V))
    assert len(tp.V) // 8 == 2
    assert abs(tp.V[:, 0].min() - S.GUARDRAIL_TERMINAL_M / 2) < 0.2 and abs(tp.V[:, 0].max() - (79 - S.GUARDRAIL_TERMINAL_M / 2)) < 0.2
    assert tp.V[:, 2].max() - 10.0 < S.GUARDRAIL_H - 0.25
    # ground posts every GUARDRAIL_POST_SPACING_GROUND, top just below the top edge of the beam (the beam hangs on
    # the face of the post)
    assert len(posts.V) // 8 == round((79 - 2 * S.GUARDRAIL_TERMINAL_M) / S.GUARDRAIL_POST_SPACING_GROUND) + 1
    assert np.isclose(posts.V[:, 2].max() - 10.0, S.GUARDRAIL_H - 0.03)


def test_w_beam_profile_is_the_folded_sheet_with_hard_arrises():
    """REVIEW s10-0110 P1-1: 310 mm high, 83 mm deep, flat crests; every facet owns its vertices (flat shading - the
    5-point profile with shared rows rendered as a tube)."""
    pr = np.array(FU.W_PROFILE)
    assert np.isclose(pr[:, 1].min(), -0.31) and np.isclose(pr[:, 0].max() - pr[:, 0].min(), 0.083)
    assert len(pr) >= 7
    beam = [p for p in _rail(term=(False, False)) if p.layer == "furniture" and _is_beam(p)][0]
    n = len(beam.V) // (2 * (len(pr) - 1))
    assert n == 2 and len(beam.V) == 2 * (len(pr) - 1) * n          # straight: 2 stations x 12 rows
    from terrain_mesh.gltf import smooth_normals
    N = smooth_normals(beam.V, beam.T)
    # two crest facets face the road squarely (+y in the test frame: P runs along +x, left normal = +y)
    flat = [r for r in range(0, 12, 2) if np.allclose(np.abs(N[r * n:(r + 1) * n, 1]), 1.0, atol=1e-6)]
    assert len(flat) == 2
    # the face of the beam stays where the 0110 beam had it (collision / swept-path clearance): 0.133 m
    assert np.isclose(np.abs(beam.V[:, 1]).max(), FU.W_BACK + 0.083)
    col = [p for p in _rail(term=(False, False)) if p.layer == "collision"][0]
    assert np.isclose(np.abs(col.V[:, 1]).max(), FU.W_BACK + 0.083)


def test_deck_barrier_has_heavy_posts_on_foot_plates_and_an_upper_beam():
    tall = np.zeros(80, bool)
    tall[20:60] = True
    parts = _rail(tall=tall, term=(False, False))
    posts = _posts(parts)
    tops = sorted({round(float(p.V[:, 2].max() - 10.0), 2) for p in posts})
    assert tops == [round(S.GUARDRAIL_H - 0.03, 2), S.BRIDGE_BARRIER_H]
    assert not [p for p in parts if p.layer == "furniture"]          # a deck run lives in the bridge mesh
    assert {p.mat for p in parts if p.layer == "bridge"} == {"barrier_steel"}      # one draw call
    deck_posts = [p for p in posts if np.isclose(p.V[:, 2].max() - 10.0, S.BRIDGE_BARRIER_H)][0]
    assert len(deck_posts.V) // 8 == round(39 / S.GUARDRAIL_POST_SPACING) + 1
    assert np.isclose(deck_posts.V[:, 2].min(), 10.0)                # stands on the cap (foot plate), not driven in
    steel = [p for p in parts if p.layer == "bridge" and not _is_posts(p)]
    zmax = max(float(p.V[:, 2].max()) for p in steel) - 10.0
    assert np.isclose(zmax, S.BRIDGE_BARRIER_H)                       # upper box beam; no handrail above it
    upper = [p for p in steel if np.isclose(p.V[:, 2].max() - 10.0, S.BRIDGE_BARRIER_H) and not _is_beam(p)
             and float(np.ptp(p.V[:, 2])) < 0.5]            # (not the flanges of the posts)
    assert upper and all(p.V[:, 0].min() >= 20.0 - 1e-6 and p.V[:, 0].max() <= 59.0 + 1e-6 for p in upper)
    # where the W-beam carries on along the ground the upper beam comes down to it instead of ending in the air
    lo = min(float(p.V[p.V[:, 0] < 20.5][:, 2].max()) for p in upper if (p.V[:, 0] < 20.5).any()) - 10.0
    assert lo <= S.GUARDRAIL_H + 0.01


@pytest.mark.parametrize("turn,sg", [("guide_left", 1.0), ("guide_right", -1.0)])
def test_p9_guidance_arrow_glyph(turn, sg):
    g = arrow_glyph([turn], False)
    assert isinstance(g, Polygon) and g.is_valid
    x0, y0, x1, y1 = g.bounds
    assert 4.5 < x1 - x0 < 6.0 and 2.4 < y1 - y0 < 3.2       # ~5.1 x 2.75 m (orthophoto read, WORKING_VALUE)
    assert g.area > 3.0                                     # a body, not a needle (r3: 0.15 m shaft)
    tip = max(g.exterior.coords, key=lambda c: c[0])
    assert sg * tip[1] > 2.0                                # the head points across, towards the next lane


def _qa(name):
    return json.load(open(REGION / "generated" / name, encoding="utf-8"))


def test_built_region_has_bridge_structure_and_hero_barriers():
    g = _qa("streetscape_qa.json")["furniture"]["guardrails_m"]
    if "structure" not in g:
        pytest.skip("streetscape_qa.json from before ADR 0110 (rebuild the region)")
    assert g["bridge"] > 1000 and g["structure"] > 100


def test_built_region_verge_strips_do_not_make_walls():
    w = _qa("terrain_walls_qa.json")
    if "verge_strips" not in w:
        pytest.skip("terrain_walls_qa.json from before ADR 0110 (rebuild the region)")
    v = w["verge_strips"]
    # ratchet (never raise): grass faces of the strips steeper than ~1 : 1.33 and taller than 0.15 m / near-vertical
    # strip faces standing > 0.15 m over the terrain. Build b8 of ADR 0110.
    assert v["steep_grass"] <= RATCHET_VERGE["steep_grass"], v
    assert v["skirt"] <= RATCHET_VERGE["skirt"], v
    assert v["max_m"] <= 0.65, v


RATCHET_VERGE = {"steep_grass": 230, "skirt": 20}     # b8: 226 / 18, max 0.627 m
