"""ADR 0170: measured forest stands (authored `kind: forest_stand`), no pine in broadleaf stands, taller thuja walls,
spruce core. Synthetic inputs only (no region data)."""
import numpy as np
import pytest
import shapely

from streetscape import forest_hlod as FH
from streetscape import plantings as PG
from streetscape import plot_kit as PK
from streetscape import plots as PLT
from streetscape import vegetation as VG
from test_house_greenery_0163 import _forest_src, _place

RING = [[0, 0], [200, 0], [200, 200], [0, 200]]


def test_forest_stand_sets_heights_mix_spacing_and_reports_stale():
    src = _forest_src("F1:0", RING)
    ov = [{"id": "young", "kind": "forest_stand", "target": {"bdot": "F1"}, "height_m": [6.5, 11.0], "spacing_m": 3.2,
           "mix": {"birch": 0.6, "maple": 0.4}, "emergent": {"share": 0.02, "height_m": [14.0, 19.0]}},
          {"id": "gone", "kind": "forest_stand", "target": {"bdot": "NOPE"}, "height_m": [5, 6]}]
    t0, _, _ = _place(src, [])
    t1, _, rep = _place(src, ov)
    stand = [t for t in t1 if t["src"] == "bdot:F1:0"]
    assert {t["p"] for t in stand} == {"tree_birch", "tree_maple"}
    h = np.array([t["h"] for t in stand])
    assert len(stand) > 1.5 * sum(1 for t in t0 if t["src"] == "bdot:F1:0"), "authored grid instead of the class spacing"
    canopy = h[h <= 11.0]
    assert canopy.min() >= 6.5 and 0.005 < (h > 11.0).mean() < 0.05 and h.max() <= 19.0
    edge = [t for t in t1 if t["src"].endswith(":edge") and t["p"] != "tree_shrub"]
    assert edge and max(t["h"] for t in edge if t["h"] < 14.0) <= 11.0 * 0.6 + 0.05, "edge row follows the stand's range"
    a = rep["forest_stands"]["applied"][0]
    assert a["id"] == "young" and 6.5 <= a["h_median_m"] <= 11.0 and a["emergent"] >= 1
    assert [s["id"] for s in rep["forest_stands"]["stale"]] == ["gone"]


def test_forest_stand_rejects_bad_input():
    for bad in ({"height_m": [0, 5]}, {"height_m": [9, 5]}, {"height_m": [5, 9], "mix": {"oak": 1.0}}):
        with pytest.raises(ValueError):
            VG.forest_stands([{"id": "x", "kind": "forest_stand", "target": {"bdot": "F"}, **bad}])


def test_broadleaf_stands_have_no_pine():
    assert VG.MIX["liściasty"][VG.SPECIES.index("pine")] == 0.0
    assert abs(sum(VG.MIX["liściasty"]) - 1.0) < 1e-9
    src = _forest_src("F1:0", RING)
    src["bdot10k"]["OT_PTLZ_A"][0]["props"]["kategoria"] = "liściasty"
    src["bdot10k"]["OT_PTLZ_A"][0]["props"]["rodzaj"] = "zadrzewienie"      # no understorey (young pine) in this class
    trees, _, _ = _place(src, [])
    assert not [t for t in trees if t["p"] == "tree_pine" and t["src"] == "bdot:F1:0"]


def test_crown_band_reuses_the_edge_batch_and_keeps_authored_poplars_separate():
    src = _forest_src("F1:0", RING)
    src["bdot10k"]["OT_PTLZ_A"][0]["props"].update(kategoria="liściasty", rodzaj="zadrzewienie")
    stand = {"kind": "forest_stand", "id": "young", "target": {"bdot": "F1"}, "height_m": [6.5, 11.0]}
    poplar = {"kind": "tree_groups", "id": "tall", "points_en": [[100, 100, 18.5]], "species": {"poplar": 1}}

    def build(overrides):
        trees, _, report = _place(src, overrides)
        cells = FH.build(trees, report["_forest_mix"], shapely.Polygon(), lambda e, n: np.zeros_like(e),
                         256, report, crown_bands=report["_forest_crown_bands"])
        return trees, cells

    _, before = build([stand])
    trees, after = build([{**stand, "hlod_crown_band": True}, poplar])
    assert before.keys() == after.keys()
    for cell, old in before.items():
        new = after[cell]
        assert old["tris"] == new["tris"]
        assert [p["mat"] for p in old["prims"]] == [p["mat"] for p in new["prims"]]
        assert new["prims"][-1]["UV"][:, 1].min() == pytest.approx(FH.CROWN_BAND_V[0])
    tall, = [t for t in trees if t["p"] == "tree_poplar"]
    assert tall["v"] < VG.NVAR["poplar"] and tall["h"] == 18.5
    assert "fc" not in tall and "fk" not in tall


def test_thuja_wall_clears_the_fences():
    lo, hi = PG.G7["thuja_h_m"]
    assert lo >= 2.4 and hi <= 3.6 and PG.G7["thuja_corner_h_m"] <= 4.0
    assert lo - max(PLT.PK.ROW_H_M[k] for k in ("picket", "boards_brown", "concrete", "lamella")) >= 0.59


def test_spruce_lite_keeps_its_budget_and_lowers_the_skirt():
    h = 9.0
    kit = PLT.Kit()
    PLT.spruce(kit, np.array([0.0, 0.0]), 0.0, h, "k")
    V, _, T, C = kit.out(low=True)
    assert len(T) == 20
    foliage = C[:, 3] > 0.5
    assert foliage.sum() == 40
    assert V[foliage, 2].min() == 0.0 and V[foliage, 2].max() == pytest.approx(h)
    assert np.linalg.norm(V[:, :2], axis=1).max() <= PLT._spruce_radius(h) + 1e-9
    cards = V.reshape(5, 2, 4, 3)
    feet = cards[:, 0, 0, 2]
    tips = cards[:, 0, 2, 2]
    assert np.all(feet[1:] < tips[:-1])
    assert np.max(tips - feet) <= 0.30 * h + 1e-9
    assert np.all(np.linalg.norm(cards[:, :, :2, :2].mean(axis=2), axis=-1) > 0.05)


@pytest.mark.parametrize(("h", "whorls"), ((2.5, 5), (6.0, 11), (10.0, 18), (16.5, 30)))
def test_spruce_near_road_uses_local_boughs_with_a_ground_skirt(h, whorls):
    from shapely import box

    radius = PLT._spruce_radius(h)
    p = (4 + 1.05 * radius, 0)
    carriage = box(-50.0, -50.0, 0.0, 50.0)
    assert PLT.spruce_near_road(p, h, carriage)
    assert not PLT.spruce_near_road((4 + 1.15 * radius, 0), h, carriage)
    kit = PLT.Kit()
    PLT.spruce(kit, p, 0.0, h, "k")
    V, UV, T, C = kit.out()
    fol = C[:, 3] > 0.5
    assert 20 < len(T) <= 270
    assert V[fol, 2].min() <= 0.07 and V[fol, 2].max() == pytest.approx(h)
    assert np.max(np.ptp(V[fol, :2], axis=0)) > 1.30 * radius
    assert fol.any() and (~fol).any()
    sprite = "spruce_a" if PLT.hfloat("k", "ss") < 0.5 else "spruce_b"
    u0, u1, v0, v1 = PK.sprite(sprite)
    core = fol & (u0 <= UV[:, 0]) & (UV[:, 0] <= u1) & (v0 <= UV[:, 1]) & (UV[:, 1] <= v1)
    assert core.sum() == 12
    assert len(T[core[T].all(axis=1)]) == 6
    assert np.min(V[core, 2]) < 0.02 * h and np.max(V[core, 2]) >= 0.8 * h
    u0, u1, v0, v1 = PK.spruce_spray_uv(sprite)
    spray = fol & ~core
    assert ((u0 <= UV[spray, 0]) & (UV[spray, 0] <= u1) & (v0 <= UV[spray, 1]) & (UV[spray, 1] <= v1)).all()
    root_heights = []
    tip_heights = []
    for P, faces, colour, layer in zip(kit.V, kit.T, kit.C, kit.L):
        if layer is False and colour[0, 3] > 0.5:
            assert len(faces) in (2, 4)
            if len(faces) == 4:
                assert np.linalg.matrix_rank(P[1:] - P[0]) == 3
                root, knee, tip = P.reshape(3, 2, 3).mean(axis=1)
                assert root[2] < knee[2] and tip[2] < knee[2]
                root_heights.append(root[2])
                tip_heights.append(tip[2])
    gaps = np.diff(sorted(root_heights))
    gaps = gaps[gaps > 0.25]
    assert len(gaps) == whorls - 1
    assert 0.4 <= np.mean(gaps) <= 0.6
    assert 0.02 <= min(tip_heights) <= 0.07
    far = PLT.Kit()
    PLT.spruce(far, p, 0.0, h, "k", close=False)
    for a, b in zip(kit.out(low=True), far.out()):
        np.testing.assert_array_equal(a, b)


def test_near_lite_garden_tree_has_a_shaded_middle_and_no_core_body():
    """review s17 0170 P1: the dark core body of build 2 showed as a box under the cards. The lite crown near the street
    darkens its own cards towards the axis instead (+ 2 triangles per card) and keeps the two shoulder sprays (+ 4)."""
    def build(species="maple", **kw):
        kit = PLT.Kit()
        PG.garden_tree(kit, np.array([0.0, 0.0]), 0.0, 2.5, 7.0, 1.3, species, "k", lite=True, cards=3, **kw)
        return kit
    plain, near = build(), build(core=True)
    tris = lambda k: sum(len(t) for t in k.T)                               # noqa: E731
    assert tris(near) - tris(plain) == 10
    hedge_v = PK.row("hedge")
    for V, UV, C in zip(near.V, near.UV, near.C):
        fol = C[:, 3] > 0.5
        if not fol.any():
            continue
        assert not ((UV[:, 1] > hedge_v[0]) & (UV[:, 1] < hedge_v[1])).all(), "no body of the hedge row inside the crown"
        occ = np.linalg.norm(C[:, :3] * 2 - 1, axis=1)
        if len(V) == 5:                                                       # a crown card: lit rim, shaded middle
            assert occ[:4].min() > 0.9 and 0.45 <= occ[4] <= 0.65
            assert np.hypot(V[4, 0], V[4, 1]) < 0.4, "the dark vertex is on the crown's axis"
    assert sum(1 for V in near.V if len(V) == 5) == 3
    assert tris(build("birch", core=True)) == tris(build("birch")), "open habit: no shaded middle"


def test_thuja_wall_low_has_a_tip_card_per_plant():
    """Low keeps the sparse wall and varies the tips across its clipped crest."""
    kit = PLT.Kit()
    PG.thuja_hedge(kit, np.array([0.0, 0.0]), np.array([22.0, 0.0]), np.array([0.0, -1.0]), lambda q: 0.0, 3.0, "h", low=True)
    cards = [(V, UV) for V, UV in zip(kit.V[1:], kit.UV[1:])]
    assert len(cards) == 20                                                   # 22 m at 1.1 m
    wall_top = kit.V[0][:, 2].max()
    assert 3.0 - 0.65 <= wall_top <= 3.0 - 0.15
    u0, u1, v0, v1 = PK.sprite("thuja_a")
    heights = []
    for V, UV in cards:
        assert V[:, 2].min() < wall_top - 0.2 and 2.65 <= V[:, 2].max() <= 3.45
        assert UV[:, 1].max() == pytest.approx(v1) and UV[:, 1].min() >= v0 + 0.5 * (v1 - v0)
        heights.append(V[:, 2].max())
    assert np.ptp(heights) >= 0.30


def test_spruce_card_is_green_not_turquoise():
    """review s17 0170 P2: B <= 0.8 G over the spruce cards (the 0170 build 2 palette read turquoise under the sky)."""
    N = PK.N
    for name in ("spruce_a", "spruce_b"):
        u0, u1, v0, v1 = PK.sprite(name)
        a = np.asarray(PK.atlas().crop((int(u0 * N), int((1 - v1) * N), int(u1 * N), int((1 - v0) * N))), float)
        m = a[..., 3] > 128
        r, g, b = (a[..., i][m].mean() for i in range(3))
        assert b <= 0.72 * g and r <= 0.8 * g and g < 75, (r, g, b)


def test_full_garden_tree_has_no_dark_core_body():
    """render-artifacts-s24 (critic s24 wave 11 P0 #3): the High (full) kit tree's 4-sided dark _core (occ 0.26) showed
    through the card gaps as straight-edged dark rhombi in the crown (knyszyn-w tykocka-dw671-out). ADR 0352 addendum
    (garden-trees-s24): the small full tree is lobes of foliage on boughs (small_trees.young_tree) - no foliage vertex
    is darker than a shaded lobe foot, no card stands on the crown's axis (three crossed there drew a dark wedge in
    sunlight), and every lobe shades by the direction from the crown's centre, not by its own plane."""
    for species in ("maple", "linden", "birch"):
        kit = PLT.Kit()
        PG.garden_tree(kit, np.array([0.0, 0.0]), 0.0, 1.25, 4.7, 1.6, species, "k", lite=False, cards=3)
        lobes = 0
        for V, C, T in zip(kit.V, kit.C, kit.T):
            fol = C[:, 3] > 0.5
            if not fol.any():
                continue
            occ = np.linalg.norm(C[fol, :3] * 2 - 1, axis=1)
            assert occ.min() >= 0.5, f"{species}: dark foliage body (occ {occ.min():.2f}) inside the crown"
            assert len(V) == 4 and len(T) == 2, "a lobe is one quad"
            foot = V[:2].mean(0)
            assert np.hypot(foot[0], foot[1]) >= 0.05, f"{species}: a card stands on the crown's axis"
            n = (C[:, :3] * 2 - 1) / occ[:, None]
            face = np.cross(V[1] - V[0], V[3] - V[0])
            face /= np.linalg.norm(face)
            # the normals fan out from the crown's centre (they differ across the lobe) and none is the card's plane normal
            assert np.ptp(n, axis=0).max() > 0.3 and np.abs(n @ face).max() < 0.999 and n[:, 2].mean() > 0.0, species
            lobes += 1
        assert lobes == 6, f"{species}: three lower + three upper lobes"
        assert 28 <= sum(len(t) for t in kit.T) <= 38                           # 3D crossed-strip boughs + optional leader + 6 lobes (<= 44 cap)
