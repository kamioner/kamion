"""ADR 0183: red-white blocking posts with chains (streetscape.chain_bollards) and the override `kind: chain_bollards`.

Light tests (no region build, no raw data).
Run: uv run --project tools/worldgen pytest tests/gis/test_chain_bollards_0183.py -q
"""

from __future__ import annotations

import math
import sys
from pathlib import Path

import numpy as np
import pytest

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))

from streetscape import chain_bollards as CB  # noqa: E402
from streetscape import export as EX  # noqa: E402
from streetscape import materials as MT  # noqa: E402
from streetscape import props as PP  # noqa: E402


class _Placer:
    """Placer stand-in: ground rising 5 % toward the east."""

    def __init__(self):
        self.items = []

    def add(self, proto, p, yaw, z=None, sz=1.0, src="", group=None):
        z = 0.05 * float(p[0])
        self.items.append({"p": proto, "e": float(p[0]), "n": float(p[1]), "z": z, "yaw": float(yaw), "src": src})
        return z


def _tris(mesh):
    return sum(len(p["T"]) for p in mesh.out())


def _V(mesh):
    return np.concatenate([p["V"] for p in mesh.out()])


# ---------------------------------------------------------------------------------------------- prototypes
def test_library_has_both_prototypes_with_one_material():
    P = PP.build_all(set(), {})
    for name in (CB.PROTO_BAY, CB.PROTO_BAY_B, CB.PROTO_POST):
        lod0, lod1, col = P[name]
        assert {p["mat"] for p in lod0.out()} == {CB.MAT}          # one material = one instanced draw per LOD
        assert {p["mat"] for p in lod1.out()} == {CB.MAT}
        assert col is not None
    assert CB.PROTO_BAY.startswith("bollard") and CB.PROTO_POST.startswith("bollard")   # seated like every bollard


def test_triangle_budget():
    bay0, bay1, _ = CB.bay()
    post0, post1, _ = CB.post()
    # B-058: both LODs have crossed opaque strips within the original 270 / 79 triangles.
    assert _tris(bay0) <= 280 and _tris(bay1) <= 80
    assert _tris(post0) <= 80 and _tris(post1) <= 16
    assert _tris(bay1) < _tris(bay0) / 3


def test_chain_quads_are_two_faced():
    """r4 (review P1-1): every chain face has a twin facing the other way, so no camera sees a back face."""
    for lod in (0, 1):
        p = CB.bay()[lod].out()[0]
        V, T = p["V"], p["T"]
        C = V[T]
        chain = C[:, :, 0].min(1) > CB.POST_D_M
        n = np.cross(C[:, 1] - C[:, 0], C[:, 2] - C[:, 0])
        n = n[chain] / np.linalg.norm(n[chain], axis=1)[:, None]
        cen = np.round(C[chain].mean(1), 3)
        for k in range(len(n)):
            twin = (np.abs(cen - cen[k]).max(1) <= 0.006) & ((n @ n[k]) < -0.99)
            assert twin.any(), (lod, k)


@pytest.mark.parametrize("proto", [CB.PROTO_BAY, CB.PROTO_BAY_B])
@pytest.mark.parametrize("lod", [0, 1])
def test_b058_keeps_opaque_chain_in_both_planes(proto, lod):
    p = CB.bay(proto)[lod].out()[0]
    vertices, uv = p["V"][p["T"]], p["UV"][p["T"]]
    for solid_uv in CB.UV_STRIP.values():
        core = vertices[np.isclose(uv, solid_uv).all(axis=(1, 2))]
        # Facets are offset along their normals, which can move the midpoint vertex in X as well.
        offset = CB.CORE_OFFSET_M if lod == 0 else CB.CARD_EPS_M
        near_midspan = abs(core[:, :, 0] - CB.BAY_M / 2) <= offset
        core = core[near_midspan.any(axis=1)]
        normals = np.cross(core[:, 1] - core[:, 0], core[:, 2] - core[:, 0])
        normals /= np.linalg.norm(normals, axis=1)[:, None]
        for side in (-1, 1):
            assert np.any(side * normals[:, 1] > .95)  # vertical strip
            assert np.any(side * normals[:, 2] > .95)  # horizontal strip


def test_post_dimensions():
    V = _V(CB.post()[1])                                            # LOD1: the bare tube
    r = np.hypot(V[:, 0], V[:, 1]).max()
    assert r == pytest.approx(CB.POST_D_M / 2, abs=1e-9)
    assert 0.06 <= CB.POST_D_M <= 0.11                              # task range for the tube
    # ADR 0202: chain fence U-12b (Dz.U. 2019 poz. 2311 zal. 4, p. 843): 1.10 m high, posts 1.5 or 2.0 m apart, bands
    # of 25 cm with the lowest white. (ADR 0183 asserted the U-12c range 0.6-0.8 m and bay = 2 x height here.)
    assert CB.POST_H_M == pytest.approx(1.10)
    assert CB.BAY_M == pytest.approx(2.00)                          # orthophoto 0.05 m: 1.90-2.04 m (cloud M58)
    assert [round(b[1] - b[0], 3) for b in CB.BANDS] == [0.25, 0.25, 0.25, 0.25, 0.10]
    assert V[:, 2].max() == pytest.approx(CB.POST_H_M + CB.CAP_RISE_M)
    assert V[:, 2].min() < 0                                        # buried foot: no gap on uneven paving
    assert [b[2] for b in CB.BANDS] == [False, True, False, True, False]      # white at the ground and at the top
    assert CB.BANDS[0][0] == 0.0 and CB.BANDS[-1][1] == pytest.approx(CB.POST_H_M)
    assert all(a[1] == pytest.approx(b[0]) for a, b in zip(CB.BANDS[:-1], CB.BANDS[1:]))


def test_catenary_sags_between_level_supports():
    x, dz, slope, s = CB.catenary(1.9, 0.18, 8)
    assert dz[0] == pytest.approx(0.0, abs=1e-6) and dz[-1] == pytest.approx(0.0, abs=1e-6)
    assert dz.min() == pytest.approx(-0.18, abs=1e-6) and np.argmin(dz) == 4
    assert slope[0] < 0 < slope[-1] and s[0] == pytest.approx(-s[-1])
    assert 2 * s[-1] > 1.9                                          # the chain is longer than the span


@pytest.mark.parametrize("lod", [0, 1])
def test_chains_hang_from_the_eyelets_and_reach_the_next_post(lod):
    bay = CB.bay()[lod]
    V = _V(bay)
    chain = V[V[:, 0] > CB.POST_D_M]                                # everything beyond the post = the two chains
    assert chain[:, 0].max() == pytest.approx(CB.BAY_M - CB.POST_D_M / 2 - CB.EYELET_M[0] + 0.002, abs=0.02)
    assert chain[:, 2].max() == pytest.approx(CB.CHAIN_Z_M[0], abs=0.02)
    lowest = CB.CHAIN_Z_M[1] - CB.CHAIN_SAG_M[1]
    assert chain[:, 2].min() == pytest.approx(lowest, abs=0.02) and lowest > 0.20      # clear of the ground
    mid = chain[np.abs(chain[:, 0] - CB.BAY_M / 2) < 0.02]
    assert mid[:, 2].max() == pytest.approx(CB.CHAIN_Z_M[0] - CB.CHAIN_SAG_M[0], abs=0.02)


def test_chain_uv_stays_inside_its_atlas_column():
    p = CB.bay()[0].out()[0]                                        # LOD0: alpha cards inside the link columns
    sel = p["V"][:, 0] > CB.POST_D_M
    core = np.isclose(p["UV"][:, 0], CB.U_STEEL)                  # r3b opaque core: solid patches only
    assert {round(float(x), 6) for x in p["UV"][sel & core, 1]} == {round(CB.UV_STRIP[r][1], 6) for r in (True, False)}
    u = p["UV"][sel & ~core, 0]
    assert u.min() >= CB.U_LINK[True][0] and u.max() <= CB.U_LINK[False][1]
    for red in (True, False):                                       # one bay carries one chain of each colour
        assert np.any((u > CB.U_LINK[red][0]) & (u < CB.U_LINK[red][1]))
    p1 = CB.bay()[1].out()[0]                                       # LOD1: strips = the two solid patches only
    uv1 = {tuple(np.round(x, 6)) for x in p1["UV"][p1["V"][:, 0] > CB.POST_D_M]}
    assert uv1 == {tuple(np.round(CB.UV_STRIP[r], 6)) for r in (True, False)}
    post = CB.post()[0].out()[0]
    assert post["UV"][:, 0].max() <= CB.U_STEEL + 1e-9


# ---------------------------------------------------------------------------------------------- texture / material
def test_atlas_regions():
    im = np.asarray(CB.texture())
    assert im.shape == (CB.ATLAS[1], CB.ATLAS[0], 4)
    h = im.shape[0]
    row = lambda z: int((1 - z / CB.POST_H_M) * h)                  # noqa: E731
    for z0, z1, red in CB.BANDS:
        px = im[row((z0 + z1) / 2), 10:100, :3].astype(float).mean(0)
        assert (px[0] > 1.8 * px[1]) == red                         # red band: R dominates; white: neutral
    assert im[:, :CB.STEEL_COL[1], 3].min() == 255                  # post + steel + strip patches are opaque
    for red in (True, False):
        c0 = int(round(CB.U_LINK[red][0] * CB.ATLAS[0]))
        c1 = int(round(CB.U_LINK[red][1] * CB.ATLAS[0]))
        a = im[:, c0:c1, 3] / 255.0
        assert c1 - c0 == 32 and 0.25 < a.mean() < 0.6 and a.min() == 0 and a.max() == 1     # links with holes
        s0, s1 = CB.LINK_SLOT[red]
        assert im[:, s0:c0, 3].max() == 0 and im[:, c1:s1, 3].max() == 0    # transparent gutters
        r0, r1 = CB.STRIP_ROWS[red]
        patch = im[r0:r1, CB.STEEL_COL[0]:CB.STEEL_COL[1]].astype(float)
        assert patch[..., 3].min() == 255 and np.ptp(patch[..., :3], axis=(0, 1)).max() == 0
        assert (patch[0, 0, 0] > 3 * patch[0, 0, 1]) == red


def test_atlas_r2_no_red_white_bleed():
    """r1 showed pink red links in Unity: ASTC 6x6 blocks and mip taps straddled the red | white column boundary.
    Every colour boundary must sit on whole 4/6/8/12 px blocks, and the red link column must stay red (R > 3 G,
    alpha-weighted, as the trilinear filter sees it) in every mip whose texel still fits inside its slot."""
    for x in (CB.POST_COL[1], CB.STEEL_COL[1], *CB.LINK_SLOT[True], *CB.LINK_SLOT[False]):
        assert x % CB.BLOCK_PX == 0 and all(x % k == 0 for k in (4, 6, 8, 12))
    for r0, r1 in CB.STRIP_ROWS.values():
        assert r0 % CB.BLOCK_PX == 0 and r1 % CB.BLOCK_PX == 0
    assert CB.LINK_SLOT[True][1] == CB.LINK_SLOT[False][0] == 192   # one red | white boundary, texel edge of mips 0-6
    im = np.asarray(CB.texture()).astype(float)
    a = im[..., 3:] / 255.0
    pm = np.concatenate([im[..., :3] * a, a], -1)                   # premultiplied, like coverage-weighted filtering
    c0, c1 = (int(round(u * CB.ATLAS[0])) for u in CB.U_LINK[True])
    for lvl in range(0, 5):                                         # mip 4 = 16 px texels: slot 144-192 = 3 texels
        k = 2 ** lvl
        mip = pm.reshape(pm.shape[0] // k, k, pm.shape[1] // k, k, 4).mean((1, 3))
        # bilinear taps at the outermost used u of the card reach half a texel beyond it
        lo, hi = (c0 + 1) / k - 0.5, (c1 - 1) / k + 0.5
        cols = mip[:, int(np.floor(lo)):int(np.ceil(hi))]
        rgb = cols[..., :3].sum((0, 1)) / max(1e-9, cols[..., 3].sum())
        assert rgb[0] > 3 * rgb[1] and rgb[0] > 3 * rgb[2], (lvl, rgb)
    assert np.array_equal(im, np.asarray(CB.texture()))             # deterministic


def test_material_and_export_wiring():
    m = MT.M[CB.MAT]
    assert m["texture"] == CB.MAT and m["alpha_cutoff"] == 0.5
    assert CB.MAT in EX.textures()
    assert EX.glb_materials()[CB.MAT]["texture_png"][:4] == b"\x89PNG"


# ---------------------------------------------------------------------------------------------- rows
def test_walk_keeps_every_bay_at_bay_length_on_the_line():
    from shapely.geometry import LineString, Point
    P = [[0, 0], [7.3, 0], [9.0, 4.0], [9.0, 11.3]]
    Q = CB.walk(P)
    d = np.hypot(*np.diff(Q, axis=0).T)
    assert np.allclose(d, CB.BAY_M)
    line = LineString(P)
    assert all(line.distance(Point(q)) < 1e-6 for q in Q[:-1])
    assert np.hypot(*(Q[-1] - np.array(P[-1]))) < CB.BAY_M / 2 + 1e-9      # the end is off by less than half a bay
    assert np.allclose(Q[0], P[0])


@pytest.mark.parametrize("bays,posts", [(0.2, 2), (1.0, 2), (1.45, 2), (1.55, 3), (7.0, 8)])
def test_walk_rounds_the_row_to_whole_bays(bays, posts):
    assert len(CB.walk([[0, 0], [bays * CB.BAY_M, 0]])) == posts


def test_apply_places_bays_and_a_closing_post():
    o = {"id": "row", "kind": "chain_bollards", "line_epsg2180": [[100.0, 200.0], [100.0, 200.0 + 3 * CB.BAY_M]]}
    pl, rep = _Placer(), {}
    CB.apply(pl, [o, {"id": "x", "kind": "depot_yard"}], (100.0, 200.0), rep)
    assert [i["p"] for i in pl.items] == [CB.PROTO_BAY, CB.PROTO_BAY_B, CB.PROTO_BAY, CB.PROTO_POST]   # ADR 0202
    assert np.allclose([(i["e"], i["n"]) for i in pl.items], [(0.0, k * CB.BAY_M) for k in range(4)])
    assert all(i["yaw"] == pytest.approx(math.pi / 2) for i in pl.items)   # local +x (the chain) points north
    assert pl.items[0]["src"] == "override:row:0:0"
    assert rep["chain_bollards"]["applied"] == [
        {"id": "row", "line": 0, "posts": 4, "bays": 3, "length_m": round(3 * CB.BAY_M, 2), "end_shift_m": 0.0, "max_step_m": 0.0}]


def test_apply_lines_posts_only_step_and_stale():
    B = CB.BAY_M
    ov = [{"id": "two", "kind": "chain_bollards", "chain": False,
           "lines": [{"line_epsg2180": [[0, 0], [2 * B, 0]]}, {"line_epsg2180": [[0, 5], [1.5 * B, 5]]}]},
          {"id": "bad", "kind": "chain_bollards", "line_epsg2180": [[1.0, 1.0]]},
          {"id": "none", "kind": "chain_bollards"}]
    pl, rep = _Placer(), {}
    CB.apply(pl, ov, (0.0, 0.0), rep)
    assert {i["p"] for i in pl.items} == {CB.PROTO_POST} and len(pl.items) == 3 + 3
    r = rep["chain_bollards"]
    assert [a["bays"] for a in r["applied"]] == [0, 0]
    assert r["applied"][0]["max_step_m"] == pytest.approx(0.05 * B)  # 5 % ground x one bay
    assert r["applied"][1]["end_shift_m"] == pytest.approx(0.5 * B)   # 1.5 bays of line -> 2 bays, half a bay past the end
    assert len(r["stale"]) == 2 and r["stale"][0].startswith("bad:0") and r["stale"][1].startswith("none")


def test_no_override_no_report():
    rep = {}
    CB.apply(_Placer(), [{"id": "x", "kind": "depot_yard"}], (0.0, 0.0), rep)
    assert rep == {}


# ---------------------------------------------------------------------------------------------- ADR 0202
def _chain_colours(mesh):
    """(upper red?, lower red?) of a bay's LOD1 strips; each chain must be ONE colour from post to post."""
    p = mesh.out()[0]
    sel = p["V"][:, 0] > CB.POST_D_M
    z, uv = p["V"][sel, 2], np.round(p["UV"][sel], 6)
    split = (CB.CHAIN_Z_M[0] - CB.CHAIN_SAG_M[0] + CB.CHAIN_Z_M[1]) / 2
    out = []
    for m in (z > split, z <= split):
        cols = {tuple(x) for x in uv[m]}
        assert len(cols) == 1, cols
        out.append(cols == {tuple(np.round(CB.UV_STRIP[True], 6))})
    return tuple(out)


def test_0202_each_chain_is_one_colour_and_bays_alternate():
    a = _chain_colours(CB.bay(CB.PROTO_BAY)[1])
    b = _chain_colours(CB.bay(CB.PROTO_BAY_B)[1])
    assert a == (True, False) and b == (False, True)                # upper / lower in opposite phase, swapped next bay
    split = (CB.CHAIN_Z_M[0] - CB.CHAIN_SAG_M[0] + CB.CHAIN_Z_M[1]) / 2
    for proto in (CB.PROTO_BAY, CB.PROTO_BAY_B):                    # LOD0 link cards: the same colours as LOD1
        p = CB.bay(proto)[0].out()[0]
        sel = (p["V"][:, 0] > CB.POST_D_M) & ~np.isclose(p["UV"][:, 0], CB.U_STEEL)
        up = p["V"][sel, 2] > split
        for m, red in zip((up, ~up), CB.CHAIN_PAINT[proto]):
            u = p["UV"][sel][m, 0]
            assert u.min() >= CB.U_LINK[red][0] and u.max() <= CB.U_LINK[red][1]
    o = {"id": "row", "kind": "chain_bollards", "first_upper": "white", "line_epsg2180": [[0.0, 0.0], [0.0, 3 * CB.BAY_M]]}
    pl, rep = _Placer(), {}
    CB.apply(pl, [o, dict(o, id="bad", first_upper="blue")], (0.0, 0.0), rep)
    assert [i["p"] for i in pl.items] == [CB.PROTO_BAY_B, CB.PROTO_BAY, CB.PROTO_BAY_B, CB.PROTO_POST]
    assert rep["chain_bollards"]["stale"] == ["bad: first_upper 'blue', expected red or white"]


def test_0202_dojlidy_row_is_the_m58_line():
    import yaml
    ov = yaml.safe_load((ROOT / "Data/Regions/bialystok-dojlidy/overrides.yaml").read_text(encoding="utf-8"))["overrides"]
    rows = [o for o in ov if o.get("kind") == "chain_bollards"]
    assert [o["id"] for o in rows] == ["mickiewicza-kuronia-chain-posts-p11-063"]
    P = np.asarray(rows[0]["line_epsg2180"], float)
    assert np.hypot(*(P[1] - P[0])) == pytest.approx(14.0, abs=0.02)        # cloud M58: 13.99 m (C58-012 -> C58-013)
    Q = CB.walk(P)
    assert len(Q) == 8 and np.hypot(*(Q[-1] - P[-1])) < 0.02                # 8 posts, 7 bays of 2.0 m
    # two of the five posts the s20 review measured on the 0.05 m orthophoto lie on the line
    d = (P[1] - P[0]) / np.hypot(*(P[1] - P[0]))
    for q in ([780014.20, 590459.92], [780016.90, 590452.60]):
        r = np.asarray(q) - P[0]
        assert abs(r[0] * d[1] - r[1] * d[0]) < 0.15
