"""ADR 0196 - plant at Kuronia 2 as a dark hall with low annexes, authored wall gates, run-off streaks that do not
repeat per period, runway paint and the `krywlany_runway` place camera. All of it is opt-in: the reference region C
has none of the ADR 0196 overrides (asserted on the data and on the no-table code path)."""
import json
import sys
from pathlib import Path

import numpy as np
import pytest
import yaml

REPO = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPO / "tools" / "worldgen"))
sys.path.insert(0, str(REPO / "tools" / "worldgen" / "roads"))

DOJ = REPO / "Data" / "Regions" / "bialystok-dojlidy"
C = REPO / "Data" / "Regions" / "bialystok-industrial-c"
ORIGIN = (780043.0, 590079.0)


def _ov(d):
    return (yaml.safe_load((d / "overrides.yaml").read_text(encoding="utf-8")) or {}).get("overrides", [])


def _is_0196(o):
    return (o["id"].startswith("kuronia2-") or o.get("kind") in {"wall_gates", "runway_markings"}
            or (o.get("kind") == "facade_rules" and "runoff_shuffle" in o))


def test_region_c_has_no_0196_overrides():
    assert not [o["id"] for o in _ov(C) if _is_0196(o)]
    assert not (C / "control_cameras_place.authored.json").exists()


# ------------------------------------------------------------------------------------------------ run-off
def test_runoff_cells_without_table_is_the_old_quad():
    from streetscape import buildings_mesh as BM
    ro = (10.0, 7.3, 0.9)
    cells = BM.runoff_cells(ro, 30.0, 90.0, 2.0, 9.6)
    assert cells == [(30.0, 90.0, 2.0, 9.6, BM.runoff_uv1(ro, 30.0, 90.0, 2.0, 9.6))]
    assert BM.runoff_cells(None, 0.0, 5.0, 0.0, 3.0) == [(0.0, 5.0, 0.0, 3.0, None)]


def test_runoff_blocks_cover_the_wall_and_never_repeat_in_step():
    from streetscape import buildings_mesh as BM
    P = BM.RUNOFF_PERIOD_M
    assert sum(w for _, w in BM.RUNOFF_BLOCKS) == pytest.approx(P)
    bl = BM.runoff_blocks("bdot:some-hall", 400.0)
    assert bl == BM.runoff_blocks("bdot:some-hall", 400.0)                 # deterministic
    assert bl != BM.runoff_blocks("bdot:other-hall", 400.0)
    assert bl[0][0] == 0.0 and bl[-1][1] >= 400.0
    quiet = set(round(q, 2) for q in BM.RUNOFF_QUIET_U)
    for (a0, a1, t0, t1, mul), nxt in zip(bl, bl[1:] + [None]):
        assert a1 - a0 == pytest.approx(abs(t1 - t0)) and 2.2 < a1 - a0 < 6.2   # unit scale: streak widths unchanged
        assert {round(t0 % P, 2), round(t1 % P, 2)} <= quiet               # seams sit on quiet columns of the layer
        assert 0.29 < mul <= BM.RUNOFF_LEN_MUL[1]
        if nxt:
            assert nxt[0] == pytest.approx(a1)
            assert {round(min(t0, t1), 2)} != {round(min(nxt[2], nxt[3]), 2)}   # never the same block twice in a row
    # the old layout showed the same texture column at u and u + 24 m everywhere; now on a small share of the wall only
    def tex(u):
        for a0, a1, t0, t1, _ in bl:
            if a0 <= u < a1:
                return (t0 + (t1 - t0) * (u - a0) / (a1 - a0)) % P
    us = np.arange(0.5, 370.0, 0.5)
    same = np.mean([abs(tex(u) - tex(u + P)) < 0.3 for u in us])
    assert same < 0.2, same
    short = np.mean([b[4] < 0.31 for b in bl])
    assert 0.05 < short < 0.4


def test_runoff_cells_with_table_cut_only_the_streak_zone():
    from streetscape import buildings_mesh as BM
    bl = BM.runoff_blocks("k", 100.0)
    ro = (12.0, 0.0, 0.8, bl)
    cells = BM.runoff_cells(ro, 10.0, 40.0, 0.0, 12.0)
    low = [c for c in cells if c[2] == 0.0]
    assert len(low) == 1 and low[0][:2] == (10.0, 40.0)                    # one quad below the layer
    zs = low[0][3]
    assert zs == pytest.approx(12.0 - 4.0 * 0.8 * BM.RUNOFF_LEN_MUL[1] - 0.05)
    assert min(v for _, v in low[0][4]) - 1.0 > 4.0                        # depth beyond the layer: its empty row
    top = [c for c in cells if c[2] != 0.0]
    assert sum(c[1] - c[0] for c in top) == pytest.approx(30.0)
    assert all(c[2] == pytest.approx(zs) and c[3] == 12.0 for c in top)
    for c0, c1, _, _, uv1 in top:
        assert abs(uv1[1][0] - uv1[0][0]) == pytest.approx(c1 - c0)        # metres stay metres
        assert uv1[2][1] == pytest.approx(1.0) and 0.0 <= min(u for u, _ in uv1) and max(u for u, _ in uv1) < 30.0
        assert max(v for _, v in uv1) < 48.0                               # below the sill-mode threshold of the shader


def test_quiet_columns_match_the_layer_texture():
    png = REPO / "art-source" / "world" / "materials" / "parapet_runoff" / "High" / "T_parapet_runoff.png"
    if not png.exists():
        pytest.skip("generated texture not present (art-source/world/materials/_src/build_all.py)")
    Image = pytest.importorskip("PIL.Image")
    from streetscape import buildings_mesh as BM
    a = np.asarray(Image.open(png).convert("RGB"), float) / 255.0
    H, W, _ = a.shape
    rows = np.arange(H) * 4.0 / H
    col = a[rows > 0.45, :, 0].mean(0) + a[rows > 0.45, :, 1].mean(0)
    for q in BM.RUNOFF_QUIET_U_ALL:
        i0, i1 = int((q - 0.25) / 24.0 * W), int((q + 0.25) / 24.0 * W)
        assert col[i0:i1 + 1].max() <= 0.01, q                    # streak columns reach 0.23
    assert col.mean() > 0.012


# ------------------------------------------------------------------------------------------------ gates
def _hall(pid="bdot:h", ovr=None):
    from shapely.geometry import Polygon
    return {"id": pid, "poly": Polygon([(0, 0), (60, 0), (60, 20), (0, 20)]), "props": {"function": "produkcyjny",
            "height_m": 12.0}, "ovr": ovr or {}, "typ": "hall"}


def test_wall_gate_snaps_to_the_nearest_hall_wall():
    from streetscape import buildings_mesh as BM
    h = _hall()
    BM.wall_gates([h], [{"id": "g", "kind": "wall_gates", "gates": [{"at_en": [20.0, -1.0], "width_m": 4.5, "height_m": 5.0}]}])
    assert len(h["gates"]) == 1
    ops = [(18.0, 19.0, 3.0, 4.0, 0.12, "window", "x"), (40.0, 41.0, 3.0, 4.0, 0.12, "window", "x")]
    BM.gate_openings(h["gates"], np.array([0.0, 0.0]), np.array([1.0, 0.0]), 60.0, 100.0, 112.0, ops)
    gate = [o for o in ops if o[5] == "gate"]
    assert gate == [(17.75, 22.25, 100.02, 105.0, 0.2, "gate", "dock_door")]
    assert [o[0] for o in ops if o[5] == "window"] == [40.0]              # the rule window under the gate is gone
    assert h["gates"][0]["done"]
    # the far wall does not take it
    h2 = _hall()
    BM.wall_gates([h2], [{"id": "g", "kind": "wall_gates", "gates": [{"at_en": [20.0, -1.0]}]}])
    ops2 = []
    BM.gate_openings(h2["gates"], np.array([60.0, 20.0]), np.array([-1.0, 0.0]), 60.0, 100.0, 112.0, ops2)
    assert not ops2 and not h2["gates"][0].get("done")


@pytest.mark.parametrize(("wall_end", "door_count", "warning"), [
    (60.0, 2, None),
    (35.0, 1, "no hall wall within 2.0 m"),
    (46.0, 1, "does not fit the wall of building bdot:h"),
])
@pytest.mark.parametrize("with_finish", [False, True])
def test_wall_gate_mesh_survives_a_changed_hall_outline(wall_end, door_count, warning, caplog, with_finish):
    from shapely.geometry import Polygon, box
    from streetscape import buildings_mesh as BM

    hall = _hall()
    hall["poly"] = box(0.0, 0.0, wall_end, 20.0)
    finish = {"finish": {"jamb_m": 0.14, "head_m": 0.16, "apron_m": 2.4}} if with_finish else {}
    BM.wall_gates([hall], [{"id": "g", "kind": "wall_gates",
                           "gates": [{"at_en": [45.0, -1.0], **finish}, {"at_en": [20.0, -1.0], **finish}]}])

    class Heightfield:
        def sample(self, e, n):
            return np.full_like(e, 100.0)

    heightfield = Heightfield()
    buf = _Buf()
    BM.build(buf, [hall], heightfield, heightfield.sample, Polygon(), Polygon(), {})
    for level in ("buildings", "buildings_low"):
        panels = [vertices[faces] for layer, mat, vertices, faces, _, _ in buf.parts
                  if layer == level and mat == "dock_door"]
        triangles = np.concatenate(panels)
        assert len(triangles) == 4 * door_count
        assert np.any(np.isclose(triangles[:, :, 0], 18.0))
        assert np.any(np.isclose(triangles[:, :, 0], 22.0))
        if with_finish:
            frame = np.concatenate([vertices[faces] for layer, mat, vertices, faces, _, _ in buf.parts
                                    if layer == level and mat == "hall_flashing"])
            assert np.count_nonzero(np.all(np.isclose(frame[:, :, 1], -0.015), axis=1)) == 6 * door_count
    pads = [vertices[faces] for layer, mat, vertices, faces, _, _ in buf.parts
            if layer == "paved" and mat == "yard_concrete"]
    if with_finish:
        pad = np.concatenate(pads)
        assert np.min(pad[:, :, 1]) == pytest.approx(-2.4)
        assert np.count_nonzero(np.all(pad[:, :, 1] == 0.0, axis=1)) == 0
        threshold = pad[np.isclose(pad[:, :, 1], 0.0)]
        assert np.max(threshold[:, 2]) == pytest.approx(100.02)
        collision = np.concatenate([vertices[faces] for layer, mat, vertices, faces, _, _ in buf.parts
                                    if layer == "collision" and mat == "collision_building"])
        nz = np.cross(pad[:, 1] - pad[:, 0], pad[:, 2] - pad[:, 0])[:, 2]
        assert np.count_nonzero(nz > 0) == 80 * door_count
        np.testing.assert_array_equal(collision[np.min(collision[:, :, 1], axis=1) < 0], pad[nz > 0])
    else:
        assert not pads
    messages = [record.getMessage() for record in caplog.records if record.name == BM.__name__]
    assert messages == ([f"wall_gates g:0 skipped at local E/N [45.0, -1.0]: {warning}"] if warning else [])


# ------------------------------------------------------------------------------------------------ runway
class _Buf:
    def __init__(self):
        self.parts = []

    def add(self, layer, mat, V, UV, T, src=None, UV1=None, COL=None):
        self.parts.append((layer, mat, np.asarray(V, float), np.asarray(T), src, UV1))


def test_runway_paint_lies_on_the_runway_and_faces_up():
    from shapely.geometry import Point, Polygon
    from roads import standards as S
    from streetscape import runway_paint as RWP
    ov = _ov(DOJ)
    rw = next(o for o in ov if o["id"] == "krywlany-runway-09r-27l")
    asphalt = Polygon(np.asarray(rw["polygon_epsg2180"], float) - ORIGIN)
    buf, rep = _Buf(), {}
    RWP.build(buf, ov, lambda e, n: np.full(len(e), 150.0), rep)
    r = rep["runway_markings"][0]
    assert r["id"] == "krywlany-runway-paint" and 915.0 < r["length_m"] < 925.0
    tris = sum(len(p[3]) for p in buf.parts)
    assert tris == r["triangles"] and 1500 < tris < 4500
    area = 0.0
    for layer, mat, V, T, src, uv1 in buf.parts:
        assert layer == "markings" and mat == "marking_white" and src.startswith("runway:") and uv1 is not None
        assert np.allclose(V[:, 2], 150.0 + S.MARKING_LIFT)
        A = V[T]
        a2 = (A[:, 1, 0] - A[:, 0, 0]) * (A[:, 2, 1] - A[:, 0, 1]) - (A[:, 2, 0] - A[:, 0, 0]) * (A[:, 1, 1] - A[:, 0, 1])
        assert (a2 > 0).all(), src                                         # CCW seen from above
        area += 0.5 * a2.sum()
        assert all(asphalt.buffer(0.3).contains(Point(*q[:2])) for q in V), src
    # two side stripes 918 x 0.85 m (ADR 0202, was 0.9) carry most of the paint
    assert 2 * 917 * 0.85 < area < 2 * 918 * 0.85 + 700.0
    buf2, rep2 = _Buf(), {}
    RWP.build(buf2, _ov(C), lambda e, n: np.zeros(len(e)), rep2)
    assert not buf2.parts and not rep2


# ------------------------------------------------------------------------------------------------ data
def test_kuronia2_has_a_grey_hall_and_ivory_frontage():
    from streetscape import buildings_mesh as BM
    from streetscape import frontage as FR
    from streetscape import materials as MT
    fc = json.loads((DOJ / "buildings.geojson").read_text(encoding="utf-8"))
    ov = _ov(DOJ)
    assert "kuronia2-hall-dark-band" not in {o["id"] for o in ov}
    blds = {b["id"]: b for b in BM.load(fc, ORIGIN, ov)}
    host = blds["bdot:941cfc23-bd8b-40d5-a49b-d1bba751d5bd"]
    assert host["typ"] == "hall" and host["ovr"]["wall_material"] == "hall_wall_kuronia_grey"
    assert host["props"]["height_m"] == pytest.approx(11.9)               # ADR 0242: Kuronia eave of the NMPT (LoD1 12.72)
    parts = {k: b for k, b in blds.items() if k.startswith("override:kuronia2-")}
    assert len(parts) == 5
    for k in ("override:kuronia2-corner-portal", "override:kuronia2-front-portal"):
        fr = FR.plan(parts[k]["ovr"]["frontage"], MT.M)                    # dark frame round a light face
        assert parts[k]["typ"] == "office" and fr["fascia"]["material"] == "plaster_accent_grey"   # ADR 0242
        assert parts[k]["props"]["height_m"] == pytest.approx(9.9)
        assert fr["wall"] == "plaster_kuronia_ivory"
        assert ("SW" in fr["fascia"]["facings"]) == (k == "override:kuronia2-front-portal")
    for k in ("override:kuronia2-front-bay", "override:kuronia2-office-wing", "override:kuronia2-street-annex"):
        assert parts[k]["typ"] == "office"
        assert parts[k]["props"]["height_m"] == pytest.approx(5.35 if k.endswith("annex") else 9.35)   # ADR 0242
        assert FR.plan(parts[k]["ovr"]["frontage"], MT.M)["wall"] == "plaster_kuronia_ivory"
    polys = [host["poly"]] + [b["poly"] for b in parts.values()]
    for i, p in enumerate(polys):
        for q in polys[i + 1:]:
            assert p.intersection(q).area < 0.5
    assert sum(p.area for p in polys) == pytest.approx(11214.5, abs=40.0)   # BDOT10k outline, parts 0.3 m proud
    assert not [k for k in blds if k.startswith("bdot:941cfc23") and "#cut" in k]   # the host stays one piece
    rosti = blds["bdot:2BE4B431-BC59-1BF0-E053-CC2BA8C0D140"]
    assert len(rosti["gates"]) == 2 and all(b.get("runoff_shuffle") for b in blds.values())
    for o in ov:
        if _is_0196(o):
            assert o.get("reason") and o.get("confidence") and o.get("verify"), o["id"]
            assert "ravilor" not in json.dumps(o) and "osti " not in o["reason"]   # no brands in the data


def test_runway_camera_is_authored_and_stands_at_the_fence():
    cams = json.loads((DOJ / "control_cameras_place.authored.json").read_text(encoding="utf-8"))["cameras"]
    c = next(c for c in cams if c["id"] == "krywlany_runway")
    assert c["eye_m"] == 1.7
    from shapely.geometry import LineString, Point
    fence = LineString([(-160.8, 233.4), (24.4, -126.0)])                  # OSM barrier=fence (metal) of the aerodrome
    assert fence.distance(Point(*c["pos_en"])) < 1.5
    gen = DOJ / "generated" / "control_cameras.json"
    g = {x["id"]: x for x in json.loads(gen.read_text(encoding="utf-8"))["cameras"]}
    if "krywlany_runway" not in g:
        pytest.skip("generated/control_cameras.json older than ADR 0196 (build_world not run)")
    k = g["krywlany_runway"]
    d = np.array(k["look_at"][:2]) - np.array(k["pos"][:2])
    assert d[0] < -90.0 and -40.0 < d[1] < -20.0                           # looks WSW over the runway
    assert k["fov_deg"] == 14.0 and k["look_at"][2] < k["pos"][2]


# ------------------------------------------------------------------------------------------------ ADR 0202
def test_0202_runway_designator_27l_reads_from_the_east():
    """"27" then "L" toward the east end, feet to the east; flying west the "2" is on the left (south), the "7" on
    the right (north), the "L" on the axis with its foot to the right (north)."""
    from shapely.geometry import Point
    from streetscape import runway_paint as RWP
    o = next(o for o in _ov(DOJ) if o["id"] == "krywlany-runway-paint")
    d = o["designator"]
    assert d["base"] == "high"
    g = {x["char"]: x for x in d["glyphs"]}
    assert g["2"]["s_m"] == g["7"]["s_m"] == [845.9, 855.4] and g["L"]["s_m"] == [860.9, 870.4]      # cloud M58 - 422.6
    assert g["2"]["lat_m"] < 0 < g["7"]["lat_m"] and g["L"]["lat_m"] == 0.0
    polys = {c: RWP.glyph_polygon(c, *x["s_m"], x["lat_m"], x["width_m"], d["stroke_m"], d["base"]) for c, x in g.items()}
    for c, x in g.items():
        s0, la0, s1, la1 = polys[c].bounds
        assert (s0, s1) == pytest.approx(tuple(x["s_m"]), abs=1e-6)                                  # fills its box
        assert (la0, la1) == pytest.approx((x["lat_m"] - x["width_m"] / 2, x["lat_m"] + x["width_m"] / 2), abs=1e-6)
        assert polys[c].is_valid and 0.2 < polys[c].area / ((s1 - s0) * (la1 - la0)) < 0.7
    L, x = polys["L"], g["L"]
    assert L.contains(Point(x["s_m"][1] - 0.4, x["width_m"] / 2 - 0.2))        # foot: east end, north side
    assert not L.contains(Point(x["s_m"][0] + 0.4, x["width_m"] / 2 - 0.2))    # nothing at the top on the north side
    assert L.contains(Point(x["s_m"][0] + 0.4, -x["width_m"] / 2 + 0.2))       # stem: south side, up to the top
    seven, x = polys["7"], g["7"]
    assert seven.contains(Point(x["s_m"][0] + 0.4, x["lat_m"]))                # top bar at the west end
    assert not seven.contains(Point(x["s_m"][1] - 0.4, x["lat_m"] + x["width_m"] / 2 - 0.2))   # no foot on the right
    two, x = polys["2"], g["2"]
    assert two.contains(Point(x["s_m"][1] - 0.4, x["lat_m"]))                  # base bar at the east end
    with pytest.raises(ValueError):
        RWP.glyph_polygon("X", 0.0, 9.0, 0.0, 3.0, d["stroke_m"], "high")


def test_0202_runway_widths_and_fifth_dash():
    o = next(o for o in _ov(DOJ) if o["id"] == "krywlany-runway-paint")
    e = o["edge_lines"]
    assert e["width_m"] == 0.85 and e["offset_m"] == 14.55                     # cloud M58: 0.80-0.87 m, centres 29.1 m
    assert [b["width_m"] for b in o["bars"]] == [1.25, 1.25]
    assert all(b["half_span_m"] == pytest.approx(e["offset_m"] - e["width_m"] / 2) for b in o["bars"])   # bar meets the stripes
    assert o["centre_w_m"] == 0.35 and o["arrows"]["shaft_w_m"] == 0.35
    ds = sorted(tuple(x["s_m"]) for x in o["centre_dashes"])
    assert ds[0][0] == 0.5 and max(b for a, b in ds if a < 30) == 27.9         # the fifth dash: s 0.5-27.9
    bar = o["bars"][0]
    for a, b in ds:                                                            # ... and it never lies on the bar
        assert b <= bar["s_m"] - bar["width_m"] / 2 + 1e-9 or a >= bar["s_m"] + bar["width_m"] / 2 - 1e-9
    assert len([1 for a, b in ds if a > 30]) == 4


def test_0202_aerodrome_fence_is_green():
    from streetscape import furniture as FU
    st = FU.fence_styles(_ov(DOJ))
    ways = (483199984, 483199985, 542255310)
    assert {w: st.get(w) for w in ways} == dict.fromkeys(ways, "fence_green")
