"""ADR 0339: stand heights, openings, young growth and the HLOD top line from the canopy height model of the tile
(GUGiK NMPT - NMT, streetscape.forest_chm). Synthetic model + the shipped products of the prototype tiles."""
import hashlib
import json
from pathlib import Path
from types import SimpleNamespace

import numpy as np
import pytest
import shapely

from streetscape import forest_chm as FCH
from streetscape import forest_hlod as FH
from streetscape import vegetation as VG
from test_house_greenery_0163 import _forest_src

REPO = Path(__file__).resolve().parents[2]
RING = [[0, 0], [400, 0], [400, 200], [0, 200]]
PROTOTYPES = ("dk65-04", "dk65-05", "dw671-tykocin-03")


def _chm():
    """400 x 200 m stand on a 4 m grid: west third old (27 m, one 33 m veteran), middle a 5 m plantation with a
    40 x 40 m opening (centre 200, 100), east third a 16 m pole stand with half the cover. Grid origin (0, 200), 10 cells of margin."""
    top = np.zeros((70, 120))
    cov = np.zeros((70, 120))
    top[10:60, 10:43], cov[10:60, 10:43] = 27.0, 0.9
    top[30, 20] = 33.0
    top[10:60, 43:77], cov[10:60, 43:77] = 5.0, 0.3
    top[30:40, 55:65], cov[30:40, 55:65] = 0.0, 0.0
    top[10:60, 77:110], cov[10:60, 77:110] = 16.0, 0.36
    return FCH.Chm(top, cov, -40.0, 240.0, 4.0, {"source": {"product": "synthetic"}, "stats": {}})


def _place(chm, overrides=None, kat="iglasty"):
    src = _forest_src("F1:0", RING)
    src["bdot10k"]["OT_PTLZ_A"][0]["props"]["kategoria"] = kat
    hf = SimpleNamespace(x0=-20.0, y1=220.0)
    zc = np.zeros((241, 441))
    rep = {}
    trees, forests = VG.place(src, (0.0, 0.0), hf, zc, np.zeros_like(zc, bool), rep, overrides or [], chm=chm)
    return trees, forests, rep


def _canopy(trees):
    return [t for t in trees if t["src"] == "bdot:F1:0"]


def test_forest_mask_combines_bdot_and_local_tree_stands(tmp_path, monkeypatch):
    monkeypatch.setattr(FCH, "REPO", tmp_path)
    source = tmp_path / "Data" / "Regions" / "pilot" / "generated" / "streetscape_sources.json"
    source.parent.mkdir(parents=True)
    origin = (780000, 590000)
    bbox = (780000, 590000, 780240, 590112)
    shape = (28, 60)
    bdot_ring = [[780044, 590044], [780064, 590044], [780064, 590064], [780044, 590064]]
    stands = [{"polygons_en": [[[164, 44], [184, 44], [184, 64], [164, 64]],
                               [[54, 44], [74, 44], [74, 64], [54, 64]]]}]
    feature = {"geometry": {"type": "Polygon", "coordinates": [bdot_ring]}}
    source.write_text(json.dumps({"bdot10k": {"OT_PTLZ_A": [feature]}}), encoding="utf-8")
    combined = FCH.forest_mask("pilot", bbox, shape, origin, stands)
    bdot_only = FCH.forest_mask("pilot", bbox, shape, origin, [])
    source.write_text(json.dumps({"bdot10k": {"OT_PTLZ_A": []}}), encoding="utf-8")
    authored_only = FCH.forest_mask("pilot", bbox, shape, origin, stands)
    assert not FCH.forest_mask("pilot", bbox, shape, origin, []).any()
    source.unlink()
    assert FCH.forest_mask("pilot", bbox, shape, origin, []) is None
    np.testing.assert_array_equal(FCH.forest_mask("pilot", bbox, shape, origin, stands), authored_only)
    np.testing.assert_array_equal(combined, bdot_only | authored_only)
    assert np.any(bdot_only & authored_only), "overlapping stands are covered once"
    assert combined[14, 43] and not bdot_only[14, 43], "the remote local ring is translated using the origin"
    assert combined[14, 53] and not combined[14, 57], "the buffer stops 40 m from the remote ring"
    assert not combined[0, 0], "neutral ground outside both buffers stays excluded"
    top, cover, count = FCH.reduce_chm(np.full((112, 240), 112.0), np.full((113, 241), 100.0))
    assert np.all(count == FCH.SAMPLES_PER_CELL)
    np.testing.assert_array_equal(np.where(combined, top, 0), combined * 12.0)
    np.testing.assert_array_equal(np.where(combined, cover, 0), combined.astype(float))


def test_no_model_no_change():
    """Opt-in by data: a tile without forest_chm.png is generated exactly as before."""
    a, _, ra = _place(None)
    src = _forest_src("F1:0", RING)
    hf = SimpleNamespace(x0=-20.0, y1=220.0)
    zc = np.zeros((241, 441))
    b, _ = VG.place(src, (0.0, 0.0), hf, zc, np.zeros_like(zc, bool), {}, [])
    assert a == b and "forest_chm" not in ra


def test_heights_follow_the_model():
    trees, _, rep = _place(_chm())
    can = _canopy(trees)
    old = [t for t in can if t["e"] < 120]
    young = [t for t in can if 150 < t["e"] < 260]
    pole = [t for t in can if t["e"] > 290]
    assert len(old) > 800 and len(young) > 300 and len(pole) > 200
    h = np.array([t["h"] for t in old if (t["e"] - 42) ** 2 + (t["n"] - 118) ** 2 > 20 ** 2])
    assert h.max() <= 27.0 and np.percentile(h, 90) > 25.0, "dominant trees reach the measured tops, none above"
    assert np.percentile(h, 10) < 0.8 * 27.0, "co-dominant and suppressed trees: no single crown height"
    vet = [t["h"] for t in old if (t["e"] - 42) ** 2 + (t["n"] - 118) ** 2 <= 6 ** 2]
    assert vet and max(vet) > 29.7, "the veteran of the model stands above the stand"
    assert {t["p"] for t in young} <= {"tree_pineyoung", "tree_birchyoung", "tree_spruce"}, "plantation = young prototypes"
    assert max(t["h"] for t in young) <= 5.0 and all(t["v"] == VG.SPRUCE_OPEN for t in young if t["p"] == "tree_spruce")
    hp = np.array([t["h"] for t in pole])
    assert hp.max() <= 16.0 and np.median(hp) > 12.0
    r = rep["forest_chm"]
    assert r["stands"] == 1 and r["young"] >= len(young) and r["mature"] > 1500 and r["gap"] > 20
    assert r["canopy_h_m"]["max"] > 29.7 and r["canopy_h_m"]["p10"] < 6.0 < 20.0 < r["canopy_h_m"]["p90"]


def test_openings_and_thinning():
    with_m, forests, rep = _place(_chm())
    without, forests0, _ = _place(None)
    box = lambda ts: [t for t in ts if t["src"] == "bdot:F1:0" and 188 < t["e"] < 212 and 88 < t["n"] < 112]  # noqa: E731
    assert len(box(without)) > 15 and not box(with_m), "no canopy tree in the opening of the model"
    assert rep["forest_chm"]["openings_m2"] >= 1000.0
    assert forests0[0].area - forests[0].area == pytest.approx(rep["forest_chm"]["openings_m2"], rel=1e-6)
    assert not forests[0].contains(shapely.Point(200, 100)), "the opening is cut out of the stand (HLOD, floor mask)"
    dens = lambda ts, e0, e1: len([t for t in ts if t["src"] == "bdot:F1:0" and e0 < t["e"] < e1]) / (e1 - e0)  # noqa: E731
    assert dens(with_m, 300, 390) < 0.65 * dens(without, 300, 390), "half the cover -> fewer trees"
    assert dens(with_m, 10, 110) == pytest.approx(dens(without, 10, 110), rel=0.01), "a closed stand keeps its trees"


def test_untouched_stream_outside_the_stand_rule():
    """Only the canopy trees of the stand change: understorey, floor and their positions are the same trees. Round 2:
    inside a pine stand most understorey birch saplings become spruce regeneration / hazel (same positions)."""
    a, _, _ = _place(_chm())
    b, _, _ = _place(None)
    key = lambda t: (t["src"], t["e"], t["n"])  # noqa: E731
    ua = {key(t): t for t in a if t["src"].endswith((":under", ":floor"))}
    ub = {key(t): t for t in b if t["src"].endswith((":under", ":floor"))}
    assert len(ua) >= len(ub), "the final thinning keeps more of them"
    rest = {k: v for k, v in ub.items() if v["p"] != "tree_birchyoung"}
    same = [k for k, v in rest.items() if ua.get(k) == v]
    assert len(same) >= 0.95 * len(rest), "plants other than the birch saplings are untouched"
    nb = sum(v["p"] == "tree_birchyoung" for v in ub.values())
    na = sum(v["p"] == "tree_birchyoung" for v in ua.values())
    assert 0.25 * nb < na < 0.75 * nb, "birch saplings stay in the edge zone, a third of them inside"
    c, _, _ = _place(_chm(), kat="mieszany")
    uc = {key(t): t for t in c if t["src"].endswith((":under", ":floor"))}
    d, _, _ = _place(None, kat="mieszany")
    ud = {key(t): t for t in d if t["src"].endswith((":under", ":floor"))}
    assert len([k for k, v in ud.items() if uc.get(k) == v]) >= 0.95 * len(ud), "mixed stands: understorey unchanged"
    pa, pb = {key(t) for t in _canopy(a)}, {key(t) for t in _canopy(b)}
    assert len(pa - pb) <= 0.02 * len(pa) and len(pa) < len(pb), "canopy trees are dropped, not moved"


def test_mantle_stays_under_the_measured_stand():
    trees, _, _ = _place(_chm())
    edge = [t for t in trees if t["src"].endswith(":edge") and t["p"] != "tree_shrub" and 160 < t["e"] < 250]
    assert edge and max(t["h"] for t in edge) <= 5.0 * 0.85 + 1e-6, max(t["h"] for t in edge)


def test_no_mantle_where_no_stand_stands():
    chm = _chm()
    chm2 = FCH.Chm(np.where(np.arange(120)[None, :] < 43, 0.0, chm.top), np.where(np.arange(120)[None, :] < 43, 0.0, chm.cover),
                   -40.0, 240.0, 4.0, chm.meta)                      # the west third of the BDOT polygon is open land
    trees, _, _ = _place(chm2)
    west = [t for t in trees if t["src"].endswith(":edge") and t["e"] < 100]
    east = [t for t in trees if t["src"].endswith(":edge") and t["e"] > 300]
    assert not west and len(east) > 50


def test_authored_stand_wins():
    ov = [{"kind": "forest_stand", "id": "s1", "target": {"bdot": "F1"}, "height_m": [20.0, 21.0]}]
    trees, forests, rep = _place(_chm(), ov)
    can = [t for t in _canopy(trees) if t["p"] != "tree_shrub"]
    assert min(t["h"] for t in can) >= 20.0 and rep["forest_chm"]["stands"] == 0
    assert forests[0].contains(shapely.Point(200, 100))


def test_species_clumps_and_wet_hollows():
    rng = np.random.default_rng(1)
    P = rng.uniform(0, 600, (6000, 2))
    sp = VG.chm_species(P, ["pine"] * len(P), "conifer", np.zeros(len(P), bool))
    share = lambda s: float(np.mean(sp == s))  # noqa: E731
    assert 0.08 < share("spruce") < 0.40 and 0.03 < share("birch") < 0.30 and share("pine") > 0.45
    # clumps: the spruces of a 30 m cell are far from the tile mean
    cell = (P // 30).astype(int)
    frac = {}
    for c, s in zip(map(tuple, cell), sp):
        frac.setdefault(c, []).append(s == "spruce")
    f = np.array([np.mean(v) for v in frac.values() if len(v) >= 8])
    assert f.std() > 0.15 and (f == 0).mean() > 0.3, "spruce in groups, not salt and pepper"
    wet = VG.chm_species(P, ["pine"] * len(P), "conifer", np.ones(len(P), bool))
    assert 0.6 < np.mean(wet == "alder") < 0.8 and np.mean(wet == "pine") < 0.25
    bl = VG.chm_species(P, ["birch"] * len(P), "broadleaf", np.zeros(len(P), bool))
    assert set(bl) == {"birch"}
    assert list(VG.chm_species(P, ["pine"] * len(P), "conifer", np.zeros(len(P), bool))) == list(sp), "deterministic"


def _hlod(chm):
    trees, forests, _ = _place(chm)
    rep = {}
    fm = [(forests[0], "conifer")]
    zg = lambda e, n: np.zeros(np.shape(e))  # noqa: E731
    cells = FH.build(trees, fm, shapely.Polygon(), zg, 512.0, rep, chm=chm)
    return cells, rep


def test_hlod_top_line_is_the_measured_one():
    cells, rep = _hlod(_chm())
    cells0, rep0 = _hlod(None)
    assert cells and cells0

    def canopy_tops(cs, e0, e1):
        z = []
        for c in cs.values():
            if not c["prims"][0]["mat"].startswith("forest_canopy"):
                continue
            V = c["prims"][0]["V"]
            m = (V[:, 0] > e0) & (V[:, 0] < e1) & (V[:, 1] > 30) & (V[:, 1] < 170)
            z += list(V[m, 2])
        return np.array(z)

    old, young, pole = (canopy_tops(cells, *r) for r in ((20, 110), (160, 180), (310, 380)))
    assert np.median(old) == pytest.approx(FH.CHM_CANOPY_K * 27.0, abs=1.0)
    assert np.median(young) == pytest.approx(FH.CHM_CANOPY_K * 5.0, abs=0.6)
    assert np.median(pole) == pytest.approx(FH.CHM_CANOPY_K * 16.0, abs=1.0)
    flat = canopy_tops(cells0, 20, 380)
    assert np.percentile(flat, 90) - np.percentile(flat, 10) < 8.0, "class rule: one crown level over the whole stand"
    allz = canopy_tops(cells, 20, 380)
    assert np.percentile(allz, 90) - np.percentile(allz, 10) > FH.CHM_CANOPY_K * 20.0
    # walls: the crown line of the edge picture sits at the measured tops (old stand 27 m, pole stand 16 m)
    def wall_tops(e0, e1):
        z = []
        for c in cells.values():
            for pr in [q for q in c["prims"] if q["mat"].startswith("forest_edge")]:
                V, UV = pr["V"], pr["UV"]
                m = (V[:, 0] > e0) & (V[:, 0] < e1) & (np.abs(UV[:, 1] - 0.75) < 1e-6) & (V[:, 1] > 201 - 0.8 - FH.CHM_EDGE_WOBBLE_M) & (V[:, 1] < 201.8)  # north edge (+ 1 m, r2: moved in by up to CHM_EDGE_WOBBLE_M), main wall
                z += list(V[m, 2])
        return np.array(z)

    wo, wp = wall_tops(30, 100), wall_tops(320, 380)
    assert len(wo) and len(wp)
    k = FH.CHM_WALL_TOP_FRAC["conifer"]
    assert np.median(wo) * k == pytest.approx(27.0, rel=0.08)
    assert np.median(wp) * k == pytest.approx(16.0, rel=0.08)
    # ... and of the second wall 6 m further in: no crown line above the tallest measured crown + 10 %
    for c in cells.values():
        for pr in [q for q in c["prims"] if q["mat"].startswith("forest_edge")]:
            top = pr["V"][np.abs(pr["UV"][:, 1] - 0.75) < 1e-6]
            assert (top[:, 2] * k <= 33.0 * 1.1).all(), float(top[:, 2].max())
    # no canopy sheet over the opening
    for c in cells.values():
        if not c["prims"][0]["mat"].startswith("forest_canopy"):
            continue
        V, T = c["prims"][0]["V"], c["prims"][0]["T"]
        cen = V[T].mean(axis=1)
        assert not ((abs(cen[:, 0] - 200) < 12) & (abs(cen[:, 1] - 100) < 12)).any()
    # no steep canopy triangle (from the road a sloping sheet is a pale shard), ribs every RIB_M carry the crowns there
    for c in cells.values():
        if not c["prims"][0]["mat"].startswith("forest_canopy"):
            continue
        tv = c["prims"][0]["V"][c["prims"][0]["T"]]
        n = np.cross(tv[:, 1] - tv[:, 0], tv[:, 2] - tv[:, 0])
        assert (np.hypot(n[:, 0], n[:, 1]) <= FH.CHM_SHEET_MAX_SLOPE * np.abs(n[:, 2]) + 1e-9).all()
    ribs = 0
    for c in cells.values():
        for pr in [q for q in c["prims"] if q["mat"].startswith("forest_edge")]:
            V = pr["V"]
            ribs += int(((V[:, 0] > 40) & (V[:, 0] < 100) & (V[:, 1] > 40) & (V[:, 1] < 160)).sum())    # deep inside the stand
    assert ribs > 100, "walls cross the stand, not only its outline"
    # triangle cost: walls around openings, stand steps and the ribs stay within 2.2 x of the class rule
    assert rep["forest_hlod"]["triangles"] <= 2.2 * rep0["forest_hlod"]["triangles"], (rep, rep0)


def test_wall_top_fraction_matches_the_baked_edge_pictures():
    from PIL import Image
    from conftest import require_lfs
    veg = REPO / "art-source" / "world" / "vegetation"
    for mix, frac in FH.CHM_WALL_TOP_FRAC.items():
        f = veg / f"forest_edge_{mix}.png"
        require_lfs(f)
        a = np.asarray(Image.open(f).convert("RGBA"))[..., 3]
        main = a[int(round(a.shape[0] * (1.0 - FH.edge_v_main(FH.bake_info()[mix]["edge"])))):] > 127
        tops = np.array([(main.shape[0] - np.argmax(main[:, c])) / main.shape[0] for c in range(main.shape[1]) if main[:, c].any()])
        assert np.percentile(tops, 90) == pytest.approx(frac, abs=0.02), (mix, np.percentile(tops, 90))


def test_reduce_and_gaps():
    dsm = np.full((16, 16), 100.0, np.float32)
    dsm[0:4, 0:4] = 125.0
    dsm[4, 4] = 400.0                       # a mast / bird: no tree
    dsm[8, 8] = np.nan
    top, cover, count = FCH.reduce_chm(dsm, np.full((17, 17), 100.0))
    assert top.shape == (4, 4) and top[0, 0] == 25.0 and cover[0, 0] == 1.0
    assert top[1, 1] == 0.0 and top[2, 2] == 0.0 and cover[1:, 1:].max() == 0.0
    assert count[1, 1] == 16 and count[2, 2] == 15
    chm = _chm()
    g = chm.gaps(shapely.Polygon(RING), 3.0, 300.0)
    assert g is not None and g.contains(shapely.Point(200, 100)) and not g.contains(shapely.Point(60, 100))
    assert 28 * 28 <= g.area <= 40 * 40, g.area       # the 40 m opening less the 4 m reach of the crowns around it
    assert chm.gaps(shapely.Polygon(RING), 3.0, 5000.0) is None


def _missing_samples_chm():
    dsm = np.full((240, 480), 118.0, np.float32)
    for left, right in ((104, 160), (212, 268), (320, 376)):
        dsm[108:172, left:right] = 100.0
    dsm[108:172:2, 212:268] = np.nan
    dsm[108:172, 320:376] = np.nan
    top, cover, count = FCH.reduce_chm(dsm, np.full((241, 481), 100.0))
    return FCH.Chm(top, cover, -40, 240, valid_count=count)


def test_missing_samples_do_not_cut_canopy_or_hlod():
    from streetscape.far_field import RingChm

    chm = _missing_samples_chm()
    before = FCH.Chm(chm.top, chm.cover, chm.x0, chm.y1)
    points = [(90, 100), (198, 100), (306, 100)]
    trees, forests, rep = _place(chm, kat="liściasty")
    old_trees, old_forests, _ = _place(before, kat="liściasty")
    assert [old_forests[0].contains(shapely.Point(*p)) for p in points] == [False] * 3
    assert [forests[0].contains(shapely.Point(*p)) for p in points] == [False, True, True]
    samples = rep["forest_chm"]["sample_coverage"]
    assert samples == {"status": "measured", "full_cells": 6752, "partial_cells": 224,
                       "missing_cells": 224, "valid_sample_share": pytest.approx(6864 / 7200)}
    assert rep["forest_chm"]["fallback_canopy"] > 0

    def nearby(canopy, p):
        x, y = p
        return [t for t in _canopy(canopy) if abs(t["e"] - x) < 14 and abs(t["n"] - y) < 14]

    default_trees, _, _ = _place(None, kat="liściasty")
    for i, p in enumerate(points):
        assert not nearby(old_trees, p)
        assert nearby(trees, p) == (nearby(default_trees, p) if i else [])

    def sheet_at(cells, p):
        return [z for c in cells.values() for pr in c["prims"] if pr["mat"].startswith("forest_canopy")
                for x, y, z in pr["V"] if abs(x - p[0]) < 14 and abs(y - p[1]) < 14]

    old_cells, _ = _hlod(before)
    cells, _ = _hlod(chm)
    for i, p in enumerate(points):
        assert not sheet_at(old_cells, p)
        heights = sheet_at(cells, p)
        assert bool(heights) == bool(i)
        assert all(z > 0 for z in heights)

    # A missing cell at the boundary, even with a tall measured neighbour, switches the distant ring to BDOT.
    h, measured = RingChm([("fixture", chm)]).sample_heights(np.array([277.0, 281.0]), np.full(2, 100), "conifer")
    assert measured.tolist() == [True, False]
    assert h[0] > 0 and h[1] == 0


def test_partial_cell_cover_uses_only_valid_samples():
    dsm = np.full((4, 4), np.nan)
    dsm[0, :2] = [118, 100]
    top, cover, count = FCH.reduce_chm(dsm, np.full((5, 5), 100.0))
    chm = FCH.Chm(top, cover, 0, 4, valid_count=count)
    d, _, c, usable = chm.sample([(2, 2)], VG.CHM_GAP_H)
    assert count.item() == 2 and usable.item() and d.item() == 18 and c.item() == 0.5


def test_gaps_filter_narrow_clipped_edge():
    top = np.zeros((8, 8))
    chm = FCH.Chm(top, top, 0.0, 32.0, 4.0, {})
    assert chm.gaps(shapely.box(0, 2, 1, 18), 3.0, 64.0) is None


def test_gaps_filter_each_component_after_clipping():
    top = np.zeros((8, 8))
    chm = FCH.Chm(top, top, 0.0, 32.0, 4.0, {})
    # One stand connected just outside the CHM, with three tongues inside it.
    stand = shapely.union_all([
        shapely.box(0, -2, 28, 0),
        shapely.box(0, -1, 8, 8),
        shapely.box(12, -1, 16, 8),
        shapely.box(20, -1, 24, 8),
    ])
    gap = chm.gaps(stand, 3.0, 64.0)
    assert gap is not None and gap.equals(shapely.box(0, 0, 8, 8))
    assert chm.gaps(stand, 3.0, 65.0) is None


@pytest.mark.parametrize("rid", PROTOTYPES)
def test_shipped_products(rid):
    rdir = REPO / "Data" / "Regions" / rid
    meta = json.loads((rdir / "forest_chm.json").read_text(encoding="utf-8"))
    png = rdir / "forest_chm.png"
    expected_schema = FCH.LEGACY_SCHEMA if rid == "dw671-tykocin-03" else FCH.SCHEMA
    assert meta["schema"] == expected_schema and hashlib.sha256(png.read_bytes()).hexdigest() == meta["sha256_png"]
    assert png.stat().st_size < 400_000, "the product stays small enough for git"
    assert "geoportal.gov.pl" in meta["source"]["service"] and "google" not in json.dumps(meta).lower()
    assert meta["source"]["survey_date"] == "UNVERIFIED" and meta["source"]["missing_share"] < 0.01
    reg_bbox = meta["bbox"]
    chm = FCH.load(rid, (reg_bbox[0] + 1024.0, reg_bbox[1] + 1024.0))
    assert chm.top.shape == (512, 512) and chm.top.max() <= 63.75
    if expected_schema == FCH.SCHEMA:
        assert chm.coverage_stats == meta["stats"]["sample_coverage"]
        assert chm.coverage_stats["valid_sample_share"] == 1.0
    else:
        assert chm.coverage_stats == {"status": "UNVERIFIED"}
    t = meta["stats"]["top_m"]
    assert 8.0 < t["p50"] < 32.0 and t["p90"] < 40.0 and t["p90"] - t["p10"] > 6.0, t      # real stands are not level


# ---- round 2 (critic r5): birch share of pine stands, prototype scale, crown line from the single cell, edge ----

def test_r2_pine_stand_keeps_a_few_per_cent_of_birch_inside():
    trees, _, _ = _place(_chm())
    can = [t for t in _canopy(trees) if t["h"] >= 9.0]
    inside = [t for t in can if 35 < t["e"] < 365 and 35 < t["n"] < 165]
    edge = [t for t in can if not (30 < t["e"] < 370 and 30 < t["n"] < 170)]
    broad = ("tree_birch", "tree_alder", "tree_maple", "tree_linden")
    share = lambda ts: sum(t["p"] in broad for t in ts) / len(ts)  # noqa: E731
    assert len(inside) > 500 and len(edge) > 300
    assert share(inside) < 0.08, share(inside)
    assert not [t for t in inside if t["p"] in ("tree_maple", "tree_linden")], "no maple / linden inside a pine stand"
    assert share(edge) > 1.5 * share(inside), "birch stands at the stand edge"
    # a mixed stand keeps its broadleaves
    mixed, _, _ = _place(_chm(), kat="mieszany")
    mi = [t for t in _canopy(mixed) if t["h"] >= 9.0 and 35 < t["e"] < 365 and 35 < t["n"] < 165]
    assert share(mi) > 0.30


def test_r2_no_prototype_scaled_beyond_the_limit():
    href = VG.proto_href()
    assert href.get("birch") and href.get("pine"), "tree library meta"
    for kat in ("iglasty", "mieszany", "liściasty"):
        trees, _, rep = _place(_chm(), kat=kat)
        can = _canopy(trees)
        sc = np.array([t["h"] / href[t["p"][5:]][t["v"]] for t in can])
        lim = VG.CHM_MAX_SCALE_BROADLEAF if kat == "liściasty" else VG.CHM_MAX_SCALE
        assert sc.max() <= lim + 0.01, (kat, float(sc.max()))
        if kat == "liściasty":          # 27 m measured, the tallest broadleaf prototype reaches ~ 21.8 m
            old = np.array([t["h"] for t in can if 20 < t["e"] < 110])
            cap = VG.chm_cap_m("broadleaf")
            assert old.max() <= cap + 0.05
            # ... and the stand keeps its structure: heights x (limit / stand height), not a ruler line at the limit
            assert np.percentile(old, 90) - np.percentile(old, 10) > 0.15 * cap, np.percentile(old, [10, 50, 90])
    t = {"p": "tree_birch", "v": 1, "h": 20.5, "e": 1.0, "n": 2.0}
    assert VG.chm_fit(t, href) is False and t["v"] == 0 and t["h"] == 20.5, "a taller variant instead of a larger scale"
    t = {"p": "tree_birch", "v": 1, "h": 23.0, "e": 1.0, "n": 2.0, "fk": "broadleaf"}
    assert VG.chm_fit(t, href) is False and t["v"] in (0, 2) and t["h"] == 23.0, "broadleaf stand: limit 1.6"
    t = {"p": "tree_birch", "v": 1, "h": 23.0, "e": 1.0, "n": 2.0, "fk": "conifer"}
    assert VG.chm_fit(t, href) is True and t["h"] <= VG.CHM_MAX_SCALE * 15.03 + 0.05, "among pines: limit 1.45"
    t = {"p": "tree_spruce", "v": 2, "h": 40.0, "e": 1.0, "n": 2.0}
    assert VG.chm_fit(t, href) is True and t["v"] == 2, "the open spruce form keeps its variant"


def _rough_chm():
    """200 x 200 m old stand whose single cells alternate 27 / 21 m (crown tops and the dips between crowns)."""
    top = np.full((70, 70), 21.0)
    top[::2, ::2] = 27.0
    top[:10], top[60:], top[:, :10], top[:, 60:] = 0.0, 0.0, 0.0, 0.0
    return FCH.Chm(top, np.where(top > 0, 0.9, 0.0), -40.0, 240.0, 4.0, {"source": {}, "stats": {}})


def test_r2_crown_line_from_the_single_cell_and_tone():
    chm = _rough_chm()
    src = _forest_src("F1:0", [[0, 0], [200, 0], [200, 200], [0, 200]])
    src["bdot10k"]["OT_PTLZ_A"][0]["props"]["kategoria"] = "iglasty"
    zc = np.zeros((241, 241))
    trees, forests = VG.place(src, (0.0, 0.0), SimpleNamespace(x0=-20.0, y1=220.0), zc, np.zeros_like(zc, bool), {}, [], chm=chm)
    cells = FH.build(trees, [(forests[0], "conifer")], shapely.Polygon(), lambda e, n: np.zeros(np.shape(e)), 512.0, {}, chm=chm)
    k = FH.CHM_WALL_TOP_FRAC["conifer"]
    tops, nz_top, nz_bot = [], [], []
    for c in cells.values():
        for pr in [q for q in c["prims"] if q["mat"].startswith("forest_edge")]:
            V, UV, N = pr["V"], pr["UV"], pr["N"]
            deep = (V[:, 0] > 30) & (V[:, 0] < 170) & (V[:, 1] > 30) & (V[:, 1] < 170)
            tops += list(V[deep & (np.abs(UV[:, 1] - 0.75) < 1e-6), 2] * k)
            out = ~deep & (N[:, 2] < 0.999)
            nz_top += list(N[out & (np.abs(UV[:, 1] - 0.75) < 1e-6), 2])
            nz_bot += list(N[out & (UV[:, 1] == 0.0), 2])
    tops = np.array(tops)
    assert len(tops) > 100
    # ribs: both levels of the model show (the dominant height alone gave 27 m everywhere), none above the measured top
    assert np.percentile(tops, 15) < 24.5 and np.percentile(tops, 85) > 25.0, np.percentile(tops, [15, 50, 85])
    assert tops.max() <= 27.0 * FH.CHM_TOP_VAR[1] * (1 + FH.CHM_TOP_JITTER) + 0.05
    assert tops.min() >= 27.0 * FH.CHM_LINE_FLOOR * FH.CHM_TOP_VAR[0] * (1 - FH.CHM_TOP_JITTER) - 0.35   # wall foot 0.3 m under the ground
    # walls: crown row lit from above, bole row nearly horizontal
    assert len(nz_top) and len(nz_bot) and min(nz_top) > 0.8 and max(nz_bot) < 0.3


def test_r2_edge_follows_the_falling_crowns():
    """Crowns come down to 10 m in the last 8 m before the north outline: the outer wall follows them (not below
    CHM_EDGE_FLOOR x the dominant height), the stand 20 m inside keeps its 27 m line."""
    top = np.zeros((70, 70))
    top[10:60, 10:60] = 27.0
    top[10:12, 10:60] = 10.0
    chm = FCH.Chm(top, np.where(top > 0, 0.9, 0.0), -40.0, 240.0, 4.0, {"source": {}, "stats": {}})
    src = _forest_src("F1:0", [[0, 0], [200, 0], [200, 200], [0, 200]])
    src["bdot10k"]["OT_PTLZ_A"][0]["props"]["kategoria"] = "iglasty"
    zc = np.zeros((241, 241))
    trees, forests = VG.place(src, (0.0, 0.0), SimpleNamespace(x0=-20.0, y1=220.0), zc, np.zeros_like(zc, bool), {}, [], chm=chm)
    cells = FH.build(trees, [(forests[0], "conifer")], shapely.Polygon(), lambda e, n: np.zeros(np.shape(e)), 512.0, {}, chm=chm)
    k = FH.CHM_WALL_TOP_FRAC["conifer"]
    north, inside = [], []
    for c in cells.values():
        for pr in [q for q in c["prims"] if q["mat"].startswith("forest_edge")]:
            V, UV = pr["V"], pr["UV"]
            t = (np.abs(UV[:, 1] - 0.75) < 1e-6) & (V[:, 0] > 40) & (V[:, 0] < 160)
            north += list(V[t & (V[:, 1] > 196.5), 2] * k)
            inside += list(V[t & (V[:, 1] > 100) & (V[:, 1] < 180), 2] * k)
    assert len(north) > 10 and len(inside) > 50
    north = np.array(north)
    lo = 27.0 * FH.CHM_EDGE_FLOOR * FH.CHM_TOP_VAR[0] * (1 - FH.CHM_TOP_JITTER) - 0.05
    wall = north[north >= lo]               # (the low mantle skirt in front of the wall has the same v)
    assert len(wall) > 10 and np.percentile(wall, 75) < 0.62 * 27.0, np.percentile(north, [0, 25, 50, 75, 100])
    assert np.median(inside) > 24.0


def test_r2_ablation_switch(monkeypatch):
    """KAMION_FOREST_CHM_R2=0: the round 1 rules (no scale limit, class mix of the pine stand, sheet at 0.80)."""
    monkeypatch.setenv("KAMION_FOREST_CHM_R2", "0")
    trees, forests, rep = _place(_chm(), kat="liściasty")
    assert rep["forest_chm"]["scale_capped"] == 0
    assert max(t["h"] for t in _canopy(trees)) > VG.chm_cap_m("broadleaf") + 2.0
    cells = FH.build(trees, [(forests[0], "conifer")], shapely.Polygon(), lambda e, n: np.zeros(np.shape(e)), 512.0, {}, chm=_chm())
    z = np.concatenate([c["prims"][0]["V"][:, 2] for c in cells.values() if c["prims"][0]["mat"].startswith("forest_canopy")])
    assert z.max() == pytest.approx(0.80 * 33.0, abs=0.5)
