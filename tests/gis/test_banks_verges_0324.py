"""ADR 0324: reed clumps, irregular shore, roadside sward (verge_flora), U-1a guide posts, forest HLOD wall tops."""
import math
import sys
from pathlib import Path

import numpy as np
import shapely

REPO = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPO / "tools" / "worldgen"))

from roads.meshing import MeshBuf, grid_tris          # noqa: E402
from streetscape import forest_hlod as FH             # noqa: E402
from streetscape import guide_posts as GP             # noqa: E402
from streetscape import reeds as RD                   # noqa: E402
from streetscape import verge_flora as VF             # noqa: E402
from streetscape import water as WT                   # noqa: E402


def _rural_side(n=30, step=2.0, depth=0.6):
    st = np.arange(n) * step

    def strip(u0, z0, u1, z1):
        V = np.zeros((2 * n, 3))
        V[0::2] = np.column_stack([st, np.full(n, 3.5 + u0), np.full(n, 100 + z0)])
        V[1::2] = np.column_stack([st, np.full(n, 3.5 + u1), np.full(n, 100 + z1)])
        return V
    buf = MeshBuf()
    T = grid_tris(n, 2)
    rows = (("road_asphalt", (0, 0, 0.5, -0.01)), ("shoulder_gravel", (0.5, -0.01, 1.25, -0.05)),
            ("verge_grass", (1.25, -0.05, 1.25 + 1.5 * depth, -0.05 - depth)),
            ("verge_grass", (1.25 + 1.5 * depth, -0.05 - depth, 1.65 + 1.5 * depth, -0.05 - depth)),
            ("verge_grass", (1.65 + 1.5 * depth, -0.05 - depth, 1.65 + 3.0 * depth, 0.0)))
    for mat, (a, b, c, d) in rows:
        buf.add("road", mat, strip(a, b, c, d), np.zeros((2 * n, 2)), T, src="c1:R")
    return buf


def test_verge_flora_cards_stand_on_the_cross_section():
    buf = _rural_side()
    secs = VF.sections(buf.parts)
    assert len(secs) == 1 and secs[0]["ditch"] and secs[0]["X"].shape == (30, 5, 3)
    rep = {}
    ntri = VF.build(buf, secs, rep)
    cards = rep["verge_flora"]["cards"]
    assert ntri == 2 * sum(cards.values()) and all(cards[k] > 10 for k in ("edge", "slope", "bottom"))
    p = buf.parts[-1]
    assert (p.layer, p.mat) == ("banks", "verge_tufts") and p.COL is not None
    V = p.V.reshape(-1, 4, 3)
    # feet: never above the shoulder, never below the ditch bottom (minus the sink); tops within the tallest card
    assert V[:, :2, 2].max() <= 100.0 and V[:, :2, 2].min() >= 100 - 0.65 - VF.SINK_M - 1e-6
    h = V[:, 2:, 2].max(1) - V[:, :2, 2].min(1)
    assert h.max() <= VF.H_BOTTOM[1] * 1.1 + 2 * VF.SINK_M + 0.6 and h.min() >= VF.H_EDGE[0]
    # tall grass only in the bottom: cards taller than the slope range stand between the two bottom edges (+- card)
    tall = h > VF.H_SLOPE[1] + 2 * VF.SINK_M + 0.2
    assert tall.any() and (np.abs(V[tall][:, :2, 1].mean(1) - (3.5 + 2.35)) < 1.0).all()
    # some shoulder-edge tufts stand on the gravel (the edge is not a ruler line)
    short = h < VF.H_EDGE[1] + 2 * VF.SINK_M + 0.02
    assert (V[short][:, :2, 1].mean(1) < 3.5 + 1.25 - 0.05).sum() >= 5
    # deterministic
    buf2 = _rural_side()
    VF.build(buf2, VF.sections(buf2.parts), {})
    assert np.array_equal(buf2.parts[-1].V, p.V)


def test_verge_flora_keeps_off_driveway_crossings():
    """axis-driveway-s24 (critic build #10 pkt 7: "patyki" on the paving in the mirror): no card stands on a driveway
    crossing (plots.crossing_keepout footprint); the rest of the strip keeps its sward."""
    from shapely.geometry import box
    from streetscape import plots as PLT
    keep = box(20.0, 0.0, 26.0, 12.0)                     # a 6 m wide crossing over the whole side strip
    buf = _rural_side()
    rep = {}
    VF.build(buf, VF.sections(buf.parts), rep, keepout=keep)
    V = buf.parts[-1].V.reshape(-1, 4, 3)
    feet = V[:, :2, :2].mean(1)
    assert not ((feet[:, 0] > 20.3) & (feet[:, 0] < 25.7)).any()
    assert rep["verge_flora"]["keepout_skipped"] > 0 and len(V) > 20
    plan = {"plots": [{"access": {"d_cw": 6.0}, "lay": {"gate": {"m": np.array([10.0, 12.0]), "n": np.array([0.0, -1.0]), "w": 4.0}}},
                      {"access": None, "lay": {"gate": None}}]}
    k = PLT.crossing_keepout(plan)
    assert k.contains(shapely.Point(10.0, 7.0)) and k.contains(shapely.Point(11.9, 6.0)) and not k.contains(shapely.Point(13.0, 7.0))
    assert PLT.crossing_keepout({"plots": []}) is None


def test_verge_flora_flat_verge_has_no_tall_grass_and_skips_culled_stations():
    buf = _rural_side(depth=0.06)
    rep = {}
    VF.build(buf, VF.sections(buf.parts), rep)
    assert rep["verge_flora"]["cards"]["bottom"] == 0
    buf = _rural_side()
    g = next(p for p in buf.parts if p.mat == "shoulder_gravel")
    g.T = g.T[np.asarray(g.T).min(1) // 2 >= 15]                # first half culled (under a junction plate)
    VF.build(buf, VF.sections(buf.parts), {})
    assert buf.parts[-1].V[:, 0].min() > 15 * 2.0 - 1.2


def test_median_sward_only_paints_between_paired_ground_rails():
    from types import SimpleNamespace

    hf = SimpleNamespace(x0=0, y1=10)
    col = np.zeros((11, 41, 4), dtype=np.float32)
    col[4:6, 7:10, 2] = 1.0
    overrides = [{"kind": "median_sward", "ways": [11, 12]}]
    runs = [
        {"key": "c:w11:1-2:R:median", "pts": [(2, 8, 0, 0), (38, 8, 0, 0)]},
        {"key": "c:w12:3-4:L:median", "pts": [(38, 2, 0, 0), (2, 2, 0, 0)]},
        {"key": "authored", "pts": [(20, 2, 0, 0), (20, 8, 0, 0)]},
    ]
    paved = shapely.box(27, 3, 29, 7)
    buf = MeshBuf()
    v = np.array([(x, y, 0) for x in range(2, 39) for y in (6.0, 8.0)])
    for mat, src in (("verge_grass", "c:w11:1-2:R"), ("verge_grass", "c:w13:1-2:R"), ("road_asphalt", "c:w11:1-2")):
        buf.add("road", mat, v, v[:, :2], grid_tris(37, 2), src=src)
    triangles = [p.T.copy() for p in buf.parts]
    rep = {}
    painted = VF.median_colours(col, hf, (769803, 596223), overrides, runs, paved, rep, parts=buf.parts)
    j, i = np.where(np.any(painted != col, axis=-1))
    assert rep["median_sward"]["nodes"] == len(i) > 40
    assert i.min() >= 3 and i.max() <= 37
    assert j.min() >= 3 and j.max() <= 7
    assert 20 not in i and not np.isin(i, [27, 28, 29]).any()
    assert np.array_equal(painted[4:6, 7:10], col[4:6, 7:10])
    assert np.array_equal(painted[..., [0, 3]], col[..., [0, 3]])
    assert len(np.unique(painted[j, i, 1])) > 10 and len(np.unique(painted[j, i, 2])) > 10
    tint = buf.parts[0].COL
    assert rep["median_sward"]["verge_vertices"] == int(tint[:, 3].sum()) > 15
    protected = (v[:, 1] == 8) | np.isin(v[:, 0], [20, 27, 28, 29])
    assert (tint[protected] == [.5, .5, .5, 0.0]).all()
    assert all(p.COL is None for p in buf.parts[1:])
    assert all(np.array_equal(p.T, t) for p, t in zip(buf.parts, triangles))
    assert VF.median_colours(col, hf, (769803, 596223), [], runs, paved, {}) is col
    runs[0]["pts"] = [(2, 8, 0, 0), (38, 8, 0, 1)]
    assert VF.median_colours(col, hf, (769803, 596223), overrides, runs, paved, {}) is col


def test_ditch_becomes_terrain_with_damp_masks():
    buf = _rural_side()
    secs = VF.sections(buf.parts)
    assert VF.tag_for_terrain(secs) == 3 and VF.tag_for_terrain(secs) == 0
    assert [p.src for p in buf.parts[:5]] == ["c1:R", "c1:R", "c1:R:vg", "c1:R:vg", "c1:R:vg"]
    assert len(VF.sections(buf.parts)) == 1 and VF.sections(buf.parts)[0]["ditch"]      # tagged parts still found

    class HF:
        x0, y1 = -10.0, 20.0
    col = np.zeros((40, 80, 4), np.float32)
    col[..., 2] = 0.95                                          # farmland flag: must survive
    c = VF.ditch_colours(col, HF, secs, {})
    assert c[..., 1].max() > 0.05 and c[..., 3].max() <= 0.45 and (c[..., 2] == 0.95).all()
    j, i = np.nonzero(c[..., 1] > 0.02)
    assert (np.abs((HF.y1 - j) - (3.5 + 2.35)) <= 3.0).all()    # only around the bottom line


def test_guide_post_spacing_and_mesh():
    assert GP.spacing(float("inf")) == 100.0 and GP.spacing(2000.0) == 100.0      # GDDKiA: 100 m on a straight
    assert GP.spacing(100.0) < GP.spacing(300.0) < GP.spacing(1000.0) < 100.0
    for side in ("right", "left"):
        m, _, col = GP.post(side)
        assert col is None
        z = np.concatenate([v for p in m.prims.values() for v in p[0]])[:, 2]
        assert abs(z.max() - GP.H_M) < 1e-6
        assert set(m.prims) == {"paint_white_reflective", "paint_ral3020"}


def _reed_doc(n=40):
    e = np.arange(n) * RD.SEG_M
    return {"runs": [np.column_stack([e, np.zeros(n), np.zeros(n), np.ones(n), np.full(n, 6.0)]).ravel().tolist()]}


def test_reed_belt_is_dense_clumps_of_summer_height():
    buf = MeshBuf()
    rep = {}
    flat = lambda e, n: np.full(np.shape(np.asarray(e, float)), 100.0)                       # noqa: E731
    lvl = lambda e, n: np.where(np.asarray(n, float) < -0.5, 100.0, np.nan)                  # noqa: E731
    RD.build(buf, _reed_doc(), flat, lvl, shapely.Polygon(), rep, layer="banks", low=False)
    V = np.concatenate([p.V.reshape(-1, 4, 3) for p in buf.parts])
    h = V[:, 2:, 2].mean(1) - V[:, :2, 2].mean(1)
    assert h.min() >= RD.HERB_H[0] * RD.H_GEOM * 0.8 and h.max() <= RD.REED_H[1] * RD.H_GEOM * 1.15
    length = 39 * RD.SEG_M
    # at least 4 cards per metre of bank over the 4 rows (ADR 0321: ~2 per 2 m sample and row)
    assert len(V) / length >= 4.0
    # rows 0 / 1 (reed): nominal height 1.5-2.5 m
    front = V[:, :2, 1].mean(1) < 1.6
    assert (h[front] / RD.H_GEOM >= RD.REED_H[0] * 0.8).all()
    # cards lean in every direction (a top view shows faces, not lines)
    lean = np.hypot(*(V[:, 2, :2] - V[:, 0, :2]).T)
    assert np.percentile(lean, 75) > 0.15
    rep2 = {}
    buf2 = MeshBuf()
    RD.build(buf2, _reed_doc(), flat, lvl, shapely.Polygon(), rep2, layer="banks", low=False)
    assert rep2 == rep


def test_forest_wall_noise_is_smooth_and_bounded():
    a = [FH._vnoise2(x, 3.0, FH.TOP_NOISE_M) for x in np.arange(0, 400, 1.0)]
    assert 0.0 <= min(a) and max(a) <= 1.0 and max(a) - min(a) > 0.5
    assert np.abs(np.diff(a)).max() < 0.15                      # no step from one metre to the next
    assert FH._vnoise2(12.5, 7.0, 16.0) == FH._vnoise2(12.5, 7.0, 16.0)
    assert FH.TOP_VAR[0] < 1.0 < FH.TOP_VAR[1] and FH.CORNER_DROP < 0.8 and FH.SKIRT_KEEP > 0.18


def test_shore_constants_keep_the_sheet_overlap_rule():
    # a land node may dip only where the sheet (outline + SHEET_OVERLAP_M) covers it, and never deeper than the bed
    assert WT.SHEET_OVERLAP_M >= 1.0 and WT.SHORE_DIP_M <= WT.BED0_M and WT.SHORE_BAR_M < WT.FREEBOARD_M
    assert WT.MUD_BAND_M[0] < WT.MUD_BAND_M[1] <= WT.BANK_M


def test_real_network_dk65_07_gets_sward_and_guide_posts():
    """dk65-07 (old DK65 between fields and a wood) on a flat heightfield: every kerbless side gets grass cards, the
    ditch parts go to the terrain, U-1a posts stand in pairs outside the built-up area and off the carriageway."""
    import json
    import pytest
    from roads import pipeline
    from roads.profile import Heightfield
    from streetscape import built_up as BU
    rid = "dk65-07"
    rdir = pipeline.REGIONS / rid
    if not (rdir / "generated" / "streetscape_sources.json").exists():
        pytest.skip("dk65-07 sources not generated")
    region = pipeline.load_region(rid)
    origin = (region["origin"]["x"], region["origin"]["y"])
    tm = json.loads((rdir / "terrain.json").read_text(encoding="utf-8"))
    w_, h_ = tm["samples"]
    wd = pipeline.build(rid, hf=Heightfield(np.full((h_, w_), float(region["origin"]["z"])), tm["bbox"], origin))
    secs = VF.sections(wd.buf.parts)
    assert len(secs) >= 8 and all(s["ditch"] for s in secs)
    rep = {}
    assert VF.build(wd.buf, secs, rep) > 4000 and rep["verge_flora"]["triangles"] < 40000        # budget guard
    assert 3 * len(secs) <= VF.tag_for_terrain(secs) <= 4 * len(secs)      # + the skirt of the back slope where meshed

    class PL:
        surf = None

        def __init__(self):
            self.items = []

        def add(self, name, p, yaw, z=None, sz=1.0, src="", group=None):
            self.items.append({"p": name, "e": float(p[0]), "n": float(p[1]), "src": src})
            return 0.0
    pl = PL()
    src = json.loads((rdir / "generated" / "streetscape_sources.json").read_text(encoding="utf-8"))
    frep = {}
    n = GP.place(pl, wd.net, BU.zone_for(wd.net, src, origin), frep)
    assert n >= 4 and n % 2 == 0 and frep["guide_posts_u1a"]["skipped"]["built_up"] > 0
    chains = {c.id: c for c in wd.net.chains}
    for it in pl.items:
        c = chains[it["src"].split(":", 2)[2].rsplit(":", 2)[0]]
        s, lat = c.line.project(np.array([it["e"], it["n"]]))
        assert abs(lat) - float(c.hw_at(s)) >= GP.MIN_FROM_CARRIAGEWAY_M - 1e-6        # never on the carriageway


def test_verge_flora_clusters_with_gaps_and_context():
    """agy-verge-garden-p2-s25: verge_flora uses Poisson clumps separated by gaps, thickens around guide posts and deep
    ditches, and thins near driveway crossings."""
    from shapely.geometry import box
    buf = _rural_side(n=100, step=2.0, depth=0.6)
    posts = [(30.0, 4.85), (130.0, 4.85)]
    keep = box(78.0, 0.0, 84.0, 12.0)
    rep = {}
    VF.build(buf, VF.sections(buf.parts), rep, keepout=keep, posts=posts)
    V = buf.parts[-1].V.reshape(-1, 4, 3)
    feet = V[:, :2, :2].mean(1)
    xs = np.sort(feet[:, 0])
    # Clustered: close plants inside tufts (median step < 0.45 m) with real bare gaps (> 2.5 m)
    diffs = np.diff(xs)
    assert np.median(diffs) < 0.45 and diffs.max() > 2.5, (np.median(diffs), diffs.max())
    # Near posts (within 3 m) denser than average per metre
    near_posts = sum(((np.hypot(feet[:, 0] - px, feet[:, 1] - py)) < 3.5).sum() for px, py in posts) / (2 * 7.0)
    avg_rate = len(feet) / 198.0
    assert near_posts > avg_rate * 1.15, (near_posts, avg_rate)
    # Deeper ditch has more slope/bottom cards than a very shallow ditch
    buf_sh = _rural_side(n=100, step=2.0, depth=0.12)
    rep_sh = {}
    VF.build(buf_sh, VF.sections(buf_sh.parts), rep_sh)
    assert rep["verge_flora"]["cards"]["slope"] > rep_sh["verge_flora"]["cards"]["slope"]
    # Driveway keepout stays clean and counts skipped candidates
    assert rep["verge_flora"]["keepout_skipped"] > 0
    assert not ((feet[:, 0] > 78.3) & (feet[:, 0] < 83.7)).any()
