"""ADR 0187: forest wall - spruce in the conifer stands, young-tree prototypes instead of scaled-down mature trees,
a stand mantle with rising height, forest floor plants near roads (High only), mantle strip of the HLOD edge texture.
Synthetic inputs + the shipped tree library."""
import json
from pathlib import Path
from types import SimpleNamespace

import numpy as np
import shapely

from streetscape import forest_hlod as FH
from streetscape import vegetation as VG
from conftest import require_lfs
from test_house_greenery_0163 import _forest_src

REPO = Path(__file__).resolve().parents[2]
VEG = REPO / "art-source" / "world" / "vegetation"
RING = [[0, 0], [200, 0], [200, 200], [0, 200]]
YOUNG = {"tree_pineyoung", "tree_birchyoung", "tree_shrub", "tree_spruce", "tree_maple"}


def _place(src, road_x=None):
    hf = SimpleNamespace(x0=-10.0, y1=210.0)
    zc = np.zeros((221, 221))
    blocked = np.zeros_like(zc, bool)
    if road_x is not None:                       # a north-south road strip, 6 m wide
        blocked[:, int(road_x + 10) - 3:int(road_x + 10) + 3] = True
    rep = {}
    trees, _ = VG.place(src, (0.0, 0.0), hf, zc, blocked, rep, [])
    return trees, rep


def test_mixes_have_spruce_and_sum_to_one():
    for kat in ("iglasty", "mieszany", "liściasty", None):
        assert len(VG.MIX[kat]) == len(VG.SPECIES) and abs(sum(VG.MIX[kat]) - 1.0) < 1e-9, kat
    i = VG.SPECIES.index("spruce")
    assert VG.MIX["iglasty"][i] >= 0.15 and VG.MIX["mieszany"][i] >= 0.10 and VG.MIX["liściasty"][i] == 0.0
    assert VG.MIX["iglasty"][VG.SPECIES.index("pine")] > VG.MIX["iglasty"][i], "pine stays the dominant conifer"


def test_understorey_and_self_seeded_are_young_prototypes():
    src = _forest_src("F1:0", RING)
    src["bdot10k"]["OT_PTTR_A"] = [{"id": "G1", "props": {}, "geometry": {"coordinates": [[[0, -150], [200, -150], [200, -20], [0, -20]]]}}]
    hf = SimpleNamespace(x0=-10.0, y1=210.0)
    zc = np.zeros((381, 221))
    rep = {}
    trees, _ = VG.place(src, (0.0, 0.0), hf, zc, np.zeros_like(zc, bool), rep, [])
    under = [t for t in trees if t["src"].endswith(":under")]
    assert len(under) > 600 and {t["p"] for t in under} <= YOUNG, {t["p"] for t in under}
    assert "tree_pineyoung" not in {t["p"] for t in under}, "M68: no pine regeneration in understorey"
    assert all(t["v"] == VG.SPRUCE_OPEN for t in under if t["p"] == "tree_spruce"), "young spruce: boughs to the ground"
    assert max(t["h"] for t in under) <= 8.0
    seeded = [t for t in trees if t["src"].endswith(":self")]
    assert seeded and {t["p"] for t in seeded} <= {"tree_pineyoung", "tree_birchyoung", "tree_shrub"}
    assert max(t["h"] for t in seeded) <= 6.5, "no scaled-down mature trees (stick saplings) on self-seeded land"
    stand = [t for t in trees if t["src"] == "bdot:F1:0" and t["p"] == "tree_spruce"]
    assert stand and all(t["v"] in (0, 1) for t in stand), "canopy spruce uses the stand forms"
    for t in trees:
        assert t["v"] < VG.NVAR.get(t["p"][5:], 3), t


def test_mantle_height_rises_from_the_outline_into_the_stand():
    trees, rep = _place(_forest_src("F1:0", RING))
    poly = shapely.Polygon(RING)
    edge = [t for t in trees if t["src"].endswith(":edge")]
    d = np.array([poly.exterior.distance(shapely.Point(t["e"], t["n"])) * (1 if poly.contains(shapely.Point(t["e"], t["n"])) else -1)
                  for t in edge])
    h = np.array([t["h"] for t in edge])
    out, young, sub = h[d < 0], h[(d >= 0) & (d < 5)], h[d >= 5.5]
    assert 30 < len(out) < 200 and len(young) > 50 and len(sub) > 50
    assert out.max() <= 5.0 and np.median(out) < np.median(young) < np.median(sub) < 14.0
    assert sub.max() <= 15.0 < np.median([t["h"] for t in trees if t["src"] == "bdot:F1:0"])
    assert rep["forest_mantle"] == len(edge)


def test_forest_floor_only_near_roads_and_high_tier():
    trees, rep = _place(_forest_src("F1:0", RING), road_x=100)
    floor = [t for t in trees if t["p"] == "tree_floor"]
    assert len(floor) > 300 and rep["forest_floor"] == len(floor)
    assert all(t.get("tier") == "high" for t in floor), "Low keeps its instance count"
    assert max(abs(t["e"] - 100) for t in floor) <= VG.FLOOR_ROAD_M + 3.5
    assert all(0.4 <= t["h"] <= 0.95 for t in floor)
    assert not [t for t in trees if t["p"] != "tree_floor" and t.get("tier") == "high"]


def test_library_has_the_new_prototypes():
    meta = json.loads((VEG / "trees_meta.json").read_text(encoding="utf-8"))
    tr = meta["trees"]
    for sp, n in (("spruce", 3), ("pineyoung", 1), ("birchyoung", 1), ("floor", 2)):
        for v in range(n):
            t = tr[f"tree_{sp}_{v}"]
            assert t["tris_lod1"] < t["tris_lod0"], (sp, v)
    # young trees are cheap: the understorey no longer costs a mature tree each
    assert max(tr[f"tree_{sp}_0"]["tris_lod0"] for sp in ("pineyoung", "birchyoung")) <= 500
    assert "tree_pineyoung_1" not in tr and "tree_birchyoung_1" not in tr, "one variant per young species (Low draws)"
    assert max(tr[f"tree_spruce_{v}"]["tris_lod0"] for v in range(3)) <= 1000
    assert max(tr[f"tree_spruce_{v}"]["tris_lod1"] for v in range(3)) <= 520
    assert "impostor_views" not in tr["tree_floor_0"] and tr["tree_floor_0"]["tris_lod0"] <= 16
    assert (VEG / "leaves_spruce.png").exists()


def test_edge_texture_has_wall_and_mantle_rows():
    from PIL import Image
    meta = json.loads((VEG / "trees_meta.json").read_text(encoding="utf-8"))
    for mix, f in meta["forest_hlod"].items():
        e = f["edge"]
        vm = FH.edge_v_main(e)
        assert vm == 0.75 and e["mantle"]["h_m"] == 8.0, mix
        require_lfs(VEG / e["png"])       # CI pulls these via git lfs (ci.yml gis); the skip is only a safety net
        a = np.asarray(Image.open(VEG / e["png"]).convert("RGBA"))[..., 3] > 127
        h = a.shape[0]
        cut = int(round(h * (1 - vm)))              # image row 0 = v 1 = ground line of the mantle strip
        mantle, wall = a[:cut], a[cut:]
        assert mantle[: cut // 4].mean() > 0.6, (mix, "mantle is dense at its ground line")
        assert mantle[-cut // 8:].mean() < 0.25 and wall[: wall.shape[0] // 10].mean() < 0.15, (mix, "sky sides meet")
        # review s20 0170 P1-1: no palisade of bare boles - the lowest 30 % of the wall picture is mostly covered by
        # the mantle and the understorey
        low = wall[int(wall.shape[0] * 0.70):]
        assert low.mean() > 0.80, (mix, low.mean())


def test_skirt_wall_reuses_the_edge_primitive():
    trees, _ = _place(_forest_src("F1:0", RING))
    cells = FH.build(trees, [(shapely.Polygon(RING), "conifer")], shapely.Polygon(), lambda e, n: np.zeros(len(np.atleast_1d(e))),
                     1024.0, {})
    assert cells
    v_seen = set()
    for c in cells.values():
        assert len(c["prims"]) <= 2, "canopy + one edge primitive (skirt adds no draw)"
        for p in c["prims"]:
            if p["mat"].startswith("forest_edge_"):
                v_seen |= set(np.round(p["UV"][:, 1], 3))
    assert 1.0 in v_seen and 0.75 in v_seen and 0.0 in v_seen


def test_dojlidy_canopy_limit_preserves_the_skirt_and_wall_bases():
    vertices = np.array([[0., 0., 5.], [1., 0., 7.], [0., 0., 35.], [1., 0., 37.],
                         [0., 0., 5.], [0., 0., 9.]])
    uv = np.array([[0., 0.], [1., 0.], [0., 0.75], [1., 0.75 - 1e-12], [0.37, 1.], [0.37, 0.75]])
    scale = FH.limit_wall_crown_height(vertices, uv, 0.75, "broadleaf", [10.] * FH.MIN_TREES)
    assert np.array_equal(vertices[:, :2], [[0, 0], [1, 0], [0, 0], [1, 0], [0, 0], [0, 0]])
    assert np.array_equal(vertices[[0, 1, 4, 5], 2], [5., 7., 5., 9.])
    assert np.allclose((vertices[2:4, 2] - vertices[:2, 2]) * FH.CHM_WALL_TOP_FRAC["broadleaf"], 11.)
    assert FH.limit_wall_crown_height(vertices, uv, 0.75, "broadleaf", [20.] * FH.MIN_TREES) == 1.
    canopy = np.array([[0., 0., 17.], [1., 0., 19.]])
    FH.lower_canopy_for_wall(canopy, lambda e, n: np.array([5., 7.]), scale)
    assert np.allclose(canopy[:, 2] - [5., 7.], 12 * FH.CHM_CANOPY_K)


def test_tree_stand_override_is_a_low_stand_with_hlod_cells():
    """Authored wooded land outside the BDOT forest layer (allotment gardens): trees in the polygon, kept by
    open_ground, merged into forest HLOD cells at the stand's own height."""
    src = _forest_src("F1:0", [[900, 900], [901, 900], [901, 901]])           # no real forest
    ring = [[0, 0], [200, 0], [200, 200], [0, 200]]
    ov = [{"id": "rod", "kind": "tree_stand", "height_m": [4.0, 8.0], "spacing_m": 6.0,
           "mix": {"maple": 0.5, "spruce": 0.2, "shrub": 0.3}, "polygons_en": [ring]},
          {"id": "open", "kind": "open_ground", "polygons_en": [[[0, 0], [200, 0], [200, 60], [0, 60]]]}]
    hf = SimpleNamespace(x0=-10.0, y1=210.0)
    zc = np.zeros((221, 221))
    rep = {}
    trees, forests = VG.place(src, (0.0, 0.0), hf, zc, np.zeros_like(zc, bool), rep, ov)
    mine = [t for t in trees if t["src"].startswith("override:rod")]
    assert rep["tree_stands"] == [{"id": "rod", "area_m2": 40000.0, "trees": rep["tree_stands"][0]["trees"]}]
    assert len(mine) > 900 and any(t["n"] < 55 for t in mine), "open_ground keeps authored stands"
    canopy = [t["h"] for t in mine if t["p"] in ("tree_maple", "tree_spruce") and not t["src"].endswith(":edge")]
    assert 4.0 <= min(canopy) and max(canopy) <= 8.0
    assert all(shapely.Polygon(ring).area != f.area for f in forests), "ground mask stays grass"
    cells = FH.build(trees, rep["_forest_mix"], shapely.Polygon(), lambda e, n: np.zeros(len(np.atleast_1d(e))), 1024.0, {})
    assert len(cells) >= 6
    top = max(float(p["V"][:, 2].max()) for c in cells.values() for p in c["prims"] if p["mat"].startswith("forest_canopy"))
    assert 3.0 < top < 9.0, top


def test_stand_corner_steps_down():
    """The wall of an outer stand corner is lower than the wall along the straight edge (no full-height end cut)."""
    trees, _ = _place(_forest_src("F1:0", RING))
    cells = FH.build(trees, [(shapely.Polygon(RING), "conifer")], shapely.Polygon(), lambda e, n: np.zeros(len(np.atleast_1d(e))),
                     1024.0, {})
    tops_corner, tops_edge = [], []
    for c in cells.values():
        for p in c["prims"]:
            if not p["mat"].startswith("forest_edge_"):
                continue
            V, UV = p["V"], p["UV"]
            top = np.isclose(UV[:, 1], 0.75) & (V[:, 2] > 12.0)             # main wall tops (skirt tops are ~8 m)
            for v in V[top]:
                d_corner = min(np.hypot(v[0] - cx, v[1] - cy) for cx in (-1, 201) for cy in (-1, 201))
                (tops_corner if d_corner < 1.0 else tops_edge if d_corner > 20.0 else []).append(v[2])
    assert tops_corner and tops_edge
    assert max(tops_corner) < 0.86 * np.median(tops_edge), (max(tops_corner), np.median(tops_edge))


def test_forest_stand_zagajnik_keeps_explicit_height_and_young_edge():
    """Explicit height_m on zagajnik is not scaled by 0.7; young_edge keeps 4-11 m regrowth on the facing side."""
    src = _forest_src("F1:0", RING)
    src["bdot10k"]["OT_PTLZ_A"][0]["props"] = {"rodzaj": "zagajnik", "kategoria": "mieszany"}
    ov = [{"id": "z1", "kind": "forest_stand", "target": {"bdot": "F1"},
           "height_m": [22.0, 29.0], "mix": {"pine": 0.65, "birch": 0.20, "spruce": 0.10, "linden": 0.05},
           "young_edge": {"width_m": 10.0, "height_m": [4.0, 11.0], "facing": "N"}}]
    hf = SimpleNamespace(x0=-10.0, y1=210.0)
    zc = np.zeros((221, 221))
    rep = {}
    trees, _ = VG.place(src, (0.0, 0.0), hf, zc, np.zeros_like(zc, bool), rep, ov)
    stand = [t for t in trees if t["src"] == "bdot:F1:0"]
    interior = [t for t in stand if t["n"] < 180.0]
    north_edge = [t for t in stand if t["n"] >= 191.0 and 15.0 <= t["e"] <= 185.0]
    assert interior and np.median([t["h"] for t in interior]) >= 22.0
    assert north_edge and all(4.0 <= t["h"] <= 11.0 for t in north_edge)


def test_tree_stand_emergent_raises_small_share():
    src = _forest_src("F1:0", [[900, 900], [901, 900], [901, 901]])
    ov = [{"id": "rod", "kind": "tree_stand", "height_m": [4.0, 10.0], "spacing_m": 6.0,
           "emergent": {"share": 0.05, "height_m": [14.0, 17.0]},
           "mix": {"maple": 0.7, "shrub": 0.3}, "polygons_en": [RING]}]
    hf = SimpleNamespace(x0=-10.0, y1=210.0)
    zc = np.zeros((221, 221))
    trees, _ = VG.place(src, (0.0, 0.0), hf, zc, np.zeros_like(zc, bool), {}, ov)
    em = [t for t in trees if t["src"].startswith("override:rod") and t["h"] >= 14.0]
    assert 10 <= len(em) <= 80 and all(14.0 <= t["h"] <= 17.0 for t in em)


def test_dojlidy_dominant_survives_wall_limit_without_bridging_gap():
    stands = [(shapely.box(x, 2, x + 24, 62), "broadleaf") for x in (2, 38)]
    trees = [dict(e=x, n=y, z=2., h=14., fk="broadleaf", p="tree_maple")
             for x in (6, 12, 18, 24, 42, 48, 54, 60) for y in range(6, 61, 6)]
    for tree in trees:
        if (tree["e"], tree["n"]) == (12, 24):
            tree["h"] = 27.
    trees.append(dict(e=48, n=24, z=2., h=30., fk="broadleaf", p="tree_maple", src="test:under"))

    def build():
        cells = FH.build(trees, stands, shapely.Polygon(), lambda e, n: np.full_like(e, 2., dtype=float),
                         64., {}, match_wall_height=True)
        return {p["mat"]: p for p in cells["1_0"]["prims"]}

    uneven = build()
    sheet = uneven["forest_canopy_broadleaf"]
    v = sheet["V"]
    assert v[(v[:, 0] == 12) & (v[:, 1] == 24), 2].item() == 29.
    assert v[(v[:, 0] == 48) & (v[:, 1] == 24), 2].item() < 16.
    triangles = shapely.polygons(v[sheet["T"], :2])
    assert not shapely.intersects(triangles, shapely.box(28, 4, 36, 60)).any()

    for tree in trees:
        if tree["h"] == 27.:
            tree["h"] = 14.
    flat = build()
    for mat in uneven:
        for key in ("T", "UV"):
            assert np.array_equal(uneven[mat][key], flat[mat][key])
    assert np.array_equal(uneven["forest_edge_broadleaf"]["V"], flat["forest_edge_broadleaf"]["V"])
