"""ADR 0237: sidewalk surface types, kerb drops at pedestrian crossings, red block / slab materials (research R6).

Synthetic cases + the git data of bialystok-industrial-c and bialystok-dojlidy (no Data/raw needed)."""

from __future__ import annotations

import json
from pathlib import Path
from types import SimpleNamespace

import numpy as np
import pytest
import yaml
from shapely.geometry import LineString, Polygon, box

from roads import meshing as M
from roads import network as NW
from roads import standards as S
from streetscape import built_up as BU
from streetscape import cycleways as CY
from streetscape import materials as MT
from streetscape import paved as PV
from streetscape import pavements as PVM
from streetscape import plots as PL
from streetscape import sources as SRC

REPO = Path(__file__).resolve().parents[2]
REGIONS = ("bialystok-industrial-c", "bialystok-dojlidy")
RULES = [{"id": "r", "kind": "pavement_rules", "sidewalk_bdot": True, "crossing_kerb_drops": True}]


def _region(rid):
    d = REPO / "Data" / "Regions" / rid
    reg = yaml.safe_load((d / "region.yaml").read_text(encoding="utf-8"))
    ov = yaml.safe_load((d / "overrides.yaml").read_text(encoding="utf-8"))["overrides"]
    return d, (reg["origin"]["x"], reg["origin"]["y"]), ov


def _json(p):
    return json.loads(p.read_text(encoding="utf-8"))


def _implied_street(reverse=False, sidewalk=None):
    origin = (761611.0, 612607.0)  # Knyszyn, outside the Białystok polygon
    west, east = [origin[0], origin[1]], [origin[0] + 240.0, origin[1]]
    a, b = (east, west) if reverse else (west, east)
    attrs = {"highway": {"v": "residential"}, "lanes": {"v": 2}, "surface": {"v": "asphalt"}, "oneway": {"v": "no"}}
    if sidewalk:
        attrs["sidewalk:right"] = {"v": sidewalk}
    graph = {"nodes": [{"id": name, "x": p[0], "y": p[1]} for name, p in (("a", a), ("b", b))],
             "edges": [{"id": "w1:a-b", "from": "a", "to": "b", "geometry": [a, b], "attrs": attrs}]}
    net = NW.load(graph, origin)
    net.region_id = "pavements-test"
    net.authored = [dict(RULES[0], implied_sidewalks=True)]
    return net, net.chains[0]


@pytest.mark.parametrize("reverse", [False, True])
@pytest.mark.parametrize("sidewalk", [None, "yes"])
def test_implied_sidewalk_stops_at_mapped_boundary_between_stations(monkeypatch, reverse, sidewalk):
    net, chain = _implied_street(reverse, sidewalk)
    boundary_x = 101.25
    src = {"osm": {"nodes": [{"geometry": {"type": "Point", "coordinates": [net.origin[0] + boundary_x, net.origin[1]]},
                              "tags": {"traffic_sign": "PL:D-42", "direction": "90"}}]}}
    monkeypatch.setattr(SRC, "load", lambda region_id: src)

    NW.assign_sides(net, [])

    assert bool(chain.line.p[0, 0] > chain.line.p[-1, 0]) == reverse
    zone = BU.zone_for(net, src, net.origin)
    inside = chain.line.p[:, 0] > boundary_x
    np.testing.assert_array_equal([zone.at(chain, s) for s in chain.line.s], inside)
    boundary_s, = zone.osm_at[chain.id]
    i = np.searchsorted(chain.line.s, boundary_s)
    assert chain.line.s[i - 1] < boundary_s < chain.line.s[i]
    np.testing.assert_array_equal(chain.side["L"]["walk"], inside)
    np.testing.assert_array_equal(chain.side["R"]["walk"], inside | (sidewalk == "yes"))


def test_implied_sidewalk_without_zone_data_preserves_explicit_sidewalk(monkeypatch):
    def missing(region_id):
        raise FileNotFoundError(region_id)

    monkeypatch.setattr(SRC, "load", missing)
    net, chain = _implied_street(sidewalk="yes")
    NW.assign_sides(net, [])
    assert not chain.side["L"]["walk"].any()
    assert chain.side["R"]["walk"].all()


# ------------------------------------------------------------------------------------------------ rule
def test_rule_priority_override_osm_bdot_typology_default():
    c = PVM.classify
    assert c() == ("paving_grey", "default")
    assert c(bdot_material="masa bitumiczna") == ("asphalt", "bdot10k_SKRP")
    assert c(bdot_material="płyty betonowe") == ("slabs", "bdot10k_SKRP")
    assert c(bdot_material="kostka prefabrykowana") == ("paving_grey", "bdot10k_SKRP")
    assert c(bdot_material="grunt naturalny") == ("paving_grey", "default")            # not a paved footway
    assert c(bdot_material="masa bitumiczna", use_bdot=False) == ("paving_grey", "default")
    assert c(osm_surface="concrete:plates", bdot_material="masa bitumiczna") == ("slabs", "osm_surface")
    assert c(override="paving_red", osm_surface="asphalt", bdot_material="płyty betonowe")[0] == "paving_red"
    # street class + building typology: only on local streets beside blocks, only when the region asks for it
    assert c(highway="residential", near_blocks=True, estate_slabs=True) == ("slabs", "typology(WORKING_VALUE)")
    assert c(highway="residential", near_blocks=True, estate_slabs=False)[0] == "paving_grey"
    assert c(highway="trunk", near_blocks=True, estate_slabs=True)[0] == "paving_grey"
    assert c(highway="residential", near_blocks=False, estate_slabs=True)[0] == "paving_grey"
    assert c(highway="residential", near_blocks=True, estate_slabs=True, bdot_material="kostka prefabrykowana")[0] == "paving_grey"


def test_surface_types_have_materials_with_existing_texture_sets():
    spec = _json(REPO / "art-source" / "world" / "materials" / "materials_spec.json")["sets"]
    for surface, mat in PVM.MATERIAL.items():
        assert PVM.material_of(surface) == mat and PVM.material_of(mat) == mat
        assert mat in MT.M, mat
        assert MT.M[mat]["texture_set"] in spec, (mat, MT.M[mat]["texture_set"])
    with pytest.raises(ValueError):
        PVM.material_of("marble")
    # red blocks: a modulation set of the grey block scan, sampled in plan metres; the old `paving_red` never existed
    assert "paving_red" not in spec
    for mat in ("sidewalk_paving_red", "cycle_red"):
        d = MT.M[mat]
        assert d["texture_set"] == "paving_20x10_tint" and d["uv"] == "planar"
        r, g, b = d["color"]
        assert r > 1.5 * g and abs(g - b) < 0.03                    # red-brown, not pink (r / g of the old flat red: 3.3)
        assert 0.10 < 0.2126 * r + 0.7152 * g + 0.0722 * b < 0.26   # darker than the grey blocks beside it
    tint, grey = spec["paving_20x10_tint"], spec["paving_20x10_grey"]
    assert tint["kind"] == "modulation_set" and tint["tile_m"] == grey["tile_m"]
    assert tint["source"]["elements_per_tile"] == grey["source"]["elements_per_tile"]
    assert tint["albedo"]["mean_rgb_linear"] == pytest.approx([0.5, 0.5, 0.5], abs=0.02)
    assert spec["sidewalk_slab_35"]["slots"] == ["sidewalk_slabs"]
    # footways keep the wear of the grey blocks
    for mat in ("sidewalk_slabs", "sidewalk_paving_red"):
        assert MT.M[mat]["ground_grime"] == MT.M["sidewalk_paving"]["ground_grime"]
        assert mat in PV.EDGED


def test_town_fallback_is_stable_by_way_and_yields_to_sourced_surfaces():
    points = np.array([[10.0, 10.0], [100.0, 100.0]])
    highways = {way: "residential" for way in range(1, 101)}
    highways[101] = "primary"
    rules = {"mixed_sidewalks": True, "older_sidewalks": True}
    zones = PVM.Zones(rules, way_highway=highways)
    seen = set()
    for way in highways:
        surfaces, _, _ = PVM.surface_types(points, way, zones)
        assert surfaces[0] == surfaces[1]
        assert np.array_equal(surfaces, PVM.surface_types(points[::-1], way, zones)[0])
        seen.update(surfaces)
    assert seen == set(PVM.MIXED_SURFACES)
    assert PVM.surface_types(points, 101, zones)[0].tolist() == ["paving_grey"] * 2
    zones.rules = {"mixed_sidewalks": True}
    assert all(PVM.surface_types(points, way, zones)[0][0].startswith("paving_") for way in highways)
    zones.osm = [(LineString([(9, 10), (11, 10)]), "asphalt")]
    assert PVM.surface_types(points, 1, zones)[0][0] == "asphalt"
    zones.ways[1] = ("owner", "paving_red")
    assert PVM.surface_types(points, 1, zones)[0].tolist() == ["paving_red"] * 2


def test_town_surface_boundaries_survive_welding_as_one_primitive():
    from roads import build_world

    vertices = np.array([[0., 0., 0.], [1., 0., 0.], [1., 1., 0.], [0., 1., 0.]])
    faces = np.array([[0, 1, 2], [0, 2, 3]])
    parts = [M.Part("road", "sidewalk_paving", vertices, vertices[:, :2], faces, True, "w17")]
    zones = PVM.Zones({"mixed_sidewalks": True}, polys=[
        ("slabs", Polygon([(0.55, 0.), (1., 0.), (1., 1.), (0.55, 1.)]), "slabs")
    ])
    report = PVM.retype_sidewalks(parts, zones)
    primitive, = next(iter(build_world.assemble(parts, {"road"}, 128, mixed_sidewalks=True).values()))["road"]
    assert primitive["mat"] == "sidewalk_paving"
    assert report["tris_in"] == report["tris_out"] == len(primitive["T"]) == 2
    assert len(primitive["V"]) == 6
    assert {tuple(color) for color in primitive["COL"]} == {(0., 0., 0., 1.), (2 / 3, 0., 0., 1.)}
    assert all(np.ptp(primitive["COL"][face, 0]) == 0 for face in primitive["T"])


def test_behaton_scaled_to_the_polish_double_t_block():
    """R6-023: double-T block 198 x 163 mm. The scan's block pitch is 275 x 160 mm (measured), so the 1.92 m tile
    laid blocks 37 % too long; the review's x 1.16 assumed 140 mm rows in the scan (ADR 0063 text), not a measurement."""
    b = _json(REPO / "art-source" / "world" / "materials" / "materials_spec.json")["sets"]["behaton_i_grey"]
    along, two_rows = b["source"]["measured_period_m"]
    assert along == pytest.approx(0.2747, abs=0.003) and two_rows == pytest.approx(0.3197, abs=0.003)
    sx, sy = b["source"]["scale_to_standard_xy"]
    assert along * sx == pytest.approx(0.201, abs=0.001)             # 198 mm block + 3 mm joint
    assert two_rows * sy == pytest.approx(0.289, abs=0.001)          # 163 + waist 120 + 2 joints
    assert b["tile_m"] == pytest.approx([1.92 * sx, 1.92 * sy], abs=0.002)
    assert sx < 1.0 and sy < 1.0                                     # blocks get smaller, not x 1.16 larger


def test_gully_grate_is_the_620_x_420_frame():
    from roads import decals as DC
    from streetscape import life as LF
    assert DC.GULLY_SIZE == LF.GULLY_SIZE == (0.42, 0.62)            # (across, along): long side along the kerb


# ------------------------------------------------------------------------------------------------ kerb drops
def _chain(cid="c1", n=121, hw=3.5, t_a=6.0, t_b=6.0, h=S.KERB_HEIGHT, mat=1, kind=NW.URBAN, bridge=None):
    s = np.arange(n) * 0.5
    p = np.column_stack([s, np.zeros(n)])

    def project(q):
        return float(np.clip(q[0], 0, s[-1])), float(q[1])
    side = {"kind": np.full(n, kind), "h": np.full(n, h), "mat": np.full(n, mat)}
    return SimpleNamespace(id=cid, meta={}, line=SimpleNamespace(s=s, p=p, project=project), hw_at=lambda _s: hw,
                           t_a=t_a, t_b=t_b, length=float(s[-1]), bridge=bridge,
                           idx=lambda x: int(np.clip(round(x / 0.5), 0, n - 1)),
                           side={"L": side, "R": {k: v.copy() for k, v in side.items()}})


def _pt(e, n, **kw):
    return dict({"kind": "highway=crossing", "osm_node": 1, "e": e, "n": n}, **kw)


def test_kerb_sources_are_cited_and_the_drop_is_two_centimetres():
    assert PVM.CROSSING_KERB_M == 0.02 and "§ 127 ust. 10" in PVM.KERB_SOURCES["crossing_m"]["src"]
    lo, hi = PVM.KERB_SOURCES["reveal_exception_m"]["value"]
    assert lo <= S.KERB_HEIGHT <= hi                                 # 0.13 m: inside 6-16 cm (R6-002/003) ...
    assert S.KERB_HEIGHT > PVM.KERB_SOURCES["reveal_default_m"]["value"][1]      # ... 1 cm above the OST default
    assert PVM.KERB_SOURCES["act_2022_number"]["value"] is None      # Dz.U. 2022 poz. 1518 names no number (R6-005)
    for k, v in PVM.KERB_SOURCES.items():
        assert v["status"].split()[0] in ("SOURCED", "WORKING_VALUE") and v["row"].startswith("R6-"), k
    assert PL.DROP_H_M == PVM.KERB_SOURCES["driveway_m"]["value"]
    assert PL.DROP_RAMP_M == PVM.CROSSING_RAMP_M == PVM.KERB_SOURCES["ramp_m"]["value"]


def test_crossing_lowers_both_kerbs_over_the_zebra_with_ramps():
    c = _chain()
    net = SimpleNamespace(chains=[c])
    st = {}
    drops = PVM.crossing_drops(net, [_pt(30.0, 0.4, crossing="uncontrolled")], RULES, st)
    assert [d["side"] for d in drops] == ["L", "R"] and st["dropped"] == 1 and st["shortened"] == 0
    assert all(d["kerb_only"] and d["h"] == 0.02 and d["half"] == S.P10_WIDTH / 2 for d in drops)
    n_before = {k: len(c.side[k]["h"]) for k in "LR"}
    assert PL.apply_drops(net, drops) == 2
    s = c.line.s
    for k in "LR":
        h = c.side[k]["h"]
        assert len(h) == n_before[k]                                              # no station added
        assert np.all(h[np.abs(s - 30.0) <= 2.0] == pytest.approx(0.02))         # flat over the 4 m crossing
        assert np.all(h[np.abs(s - 30.0) >= 2.0 + PVM.CROSSING_RAMP_M] == pytest.approx(S.KERB_HEIGHT))
        ramp = h[(np.abs(s - 30.0) > 2.0) & (np.abs(s - 30.0) < 3.0)]
        assert len(ramp) and np.all((ramp > 0.02) & (ramp < S.KERB_HEIGHT))
        assert np.all(np.diff(h[s <= 30.0]) <= 1e-12) and np.all(np.diff(h[s >= 30.0]) >= -1e-12)   # monotonic ramps


def test_crossing_drop_needs_rules_a_marked_crossing_and_room_on_the_chain():
    net = SimpleNamespace(chains=[_chain()])
    pts = [_pt(30.0, 0.0)]
    assert PVM.crossing_drops(net, pts, []) == []                                 # region without pavement_rules
    assert PVM.crossing_drops(net, pts, [{"kind": "pavement_rules", "crossing_kerb_drops": False}]) == []
    for skip in PVM.SKIP_CROSSING:
        assert PVM.crossing_drops(net, [_pt(30.0, 0.0, crossing=skip)], RULES) == []
    assert PVM.crossing_drops(net, [dict(_pt(30.0, 0.0), kind="highway=bus_stop")], RULES) == []
    st = {}
    assert PVM.crossing_drops(net, [_pt(30.0, 9.0)], RULES, st) == [] and st["skipped_off_chain"] == 1
    # inside the junction trim / closer to it than one ramp + 0.5 m: the corner strips own that kerb
    assert PVM.crossing_drops(net, [_pt(6.8, 0.0)], RULES, st) == [] and st["skipped_near_junction"] == 1
    # near the trim: a shorter flat part that still ends one ramp before the trim
    d = PVM.crossing_drops(net, [_pt(8.5, 0.0)], RULES, st)
    assert st["shortened"] == 1 and d[0]["half"] == pytest.approx(1.5)
    assert d[0]["s"] - d[0]["half"] - d[0]["ramp"] >= 6.0 - 1e-9
    # on a deck: no drop
    br = np.zeros(121, bool)
    br[50:70] = True
    assert PVM.crossing_drops(SimpleNamespace(chains=[_chain(bridge=br)]), [_pt(30.0, 0.0)], RULES, st) == []
    assert st["skipped_bridge"] == 1


def test_kerb_only_drop_leaves_ditches_flush_edges_and_deck_caps_alone():
    drop = [{"chain": "c1", "side": "L", "s": 30.0, "half": 2.0, "h": 0.02, "ramp": 1.0, "kerb_only": True}]
    for kw in ({"kind": NW.RURAL, "h": 0.4}, {"mat": NW.MAT_FLUSH_ROAD, "h": 0.0}, {"mat": 2, "h": S.BRIDGE_KERB_H}):
        c = _chain(**kw)
        before = c.side["L"]["h"].copy()
        PL.apply_drops(SimpleNamespace(chains=[c]), drop)
        assert np.array_equal(c.side["L"]["h"], before), kw
    assert NW.WALK_MATS[PL.KERB_ONLY_SKIP_MAT] == "bridge_concrete"
    # a driveway drop (ADR 0114) is unchanged: 3 cm, and it still fills a ditch
    c = _chain(kind=NW.RURAL, h=0.4)
    PL.apply_drops(SimpleNamespace(chains=[c]), [{"chain": "c1", "side": "L", "s": 30.0, "half": 2.0}])
    assert c.side["L"]["h"][60] == pytest.approx(PL.DITCH_FILL_M)


def test_lowered_kerb_adds_no_triangles():
    """Budget (ADR 0237): the strip of a side with a crossing drop has exactly as many triangles as without it."""
    n = 81
    G = np.column_stack([np.arange(n) * 0.5, np.zeros(n)])
    OUT = np.tile([0.0, -1.0], (n, 1))

    def tris(h):
        buf = M.MeshBuf()
        params = [(NW.URBAN, float(x), S.SIDEWALK_W, 0.3, 1) for x in h]
        M._emit_strip(buf, G, OUT, np.zeros(n), params, np.zeros(n), 3.5, False, None, False, "w1:a-b")
        return sum(len(p.T) for p in buf.parts), {p.mat for p in buf.parts}
    c = _chain(n=n, t_a=0.0, t_b=0.0)
    net = SimpleNamespace(chains=[c])
    full, mats = tris(c.side["L"]["h"])
    PL.apply_drops(net, PVM.crossing_drops(net, [_pt(20.0, 0.0)], RULES))
    assert c.side["L"]["h"].min() == pytest.approx(0.02)
    lowered, mats2 = tris(c.side["L"]["h"])
    assert lowered <= full and full > 0 and mats2 == mats
    assert "sidewalk_paving" in mats and "curb_concrete" in mats


# ------------------------------------------------------------------------------------------------ retype
def _strip(buf, src, x0, x1, y0, y1, layer="road", mat="sidewalk_paving", step=1.0):
    xs = np.arange(x0, x1 + 1e-9, step)
    V = np.array([[x, y, 0.0] for x in xs for y in (y0, y1)])
    T = []
    for i in range(len(xs) - 1):
        a = 2 * i
        T += [[a, a + 2, a + 3], [a, a + 3, a + 1]]
    buf.add(layer, mat, V, V[:, :2].copy(), T, src=src)


def _zones(**kw):
    return PVM.Zones({"sidewalk_bdot": True, **kw.pop("rules", {})}, **kw)


def test_retype_follows_bdot_and_overrides_and_conserves_triangles():
    buf = M.MeshBuf()
    _strip(buf, "w100:a-b", 0, 100, 4.0, 6.0)                       # footway of way 100, y 4..6
    _strip(buf, "w200:c-d", 0, 100, 40.0, 42.0)                     # footway of way 200 (authored: slabs)
    _strip(buf, "w100:a-b", 0, 100, 3.85, 4.0, mat="curb_concrete")  # kerb: never touched
    _strip(buf, "j:n1", 0, 100, 80.0, 82.0)                         # junction / island fill
    tris0 = sum(len(p.T) for p in buf.parts)
    z = _zones(bdot=[(LineString([(0, 5.5), (40, 5.5)]), "masa bitumiczna"),
                     (LineString([(40, 5.5), (70, 5.5)]), "kostka prefabrykowana"),
                     (LineString([(70, 5.5), (100, 5.5)]), "płyty betonowe"),
                     (LineString([(0, 30.0), (100, 30.0)]), "masa bitumiczna")],     # 9 m away: nobody's footway
               ways={200: ("slab-street", "slabs")},
               polys=[("red-island", Polygon([(20, 79), (30, 79), (30, 83), (20, 83)]), "paving_red"),
                      ("nothing-here", Polygon([(0, 200), (1, 200), (1, 201)]), "slabs")])
    rep = PVM.retype_sidewalks(buf.parts, z)
    assert rep["tris_in"] == rep["tris_out"] and sum(len(p.T) for p in buf.parts) == tris0
    assert {p.mat for p in buf.parts} == {"sidewalk_paving", "curb_concrete"}       # QA still sees the footway
    out = {}
    for p in buf.parts:
        if p.mat == "sidewalk_paving":
            for t in p.V[p.T].mean(axis=1):
                out.setdefault(getattr(p, "export_mat", None) or p.mat, []).append((round(t[0], 2), round(t[1], 2)))
    xs = lambda mat, y0, y1: sorted(x for x, y in out[mat] if y0 < y < y1)          # noqa: E731
    assert xs("path_asphalt", 4, 6)[0] < 1 and xs("path_asphalt", 4, 6)[-1] < 40.5
    assert 69.5 < xs("sidewalk_slabs", 4, 6)[0] and xs("sidewalk_slabs", 4, 6)[-1] > 99
    assert 39.5 < xs("sidewalk_paving", 4, 6)[0] and xs("sidewalk_paving", 4, 6)[-1] < 70.5
    assert len(xs("sidewalk_slabs", 40, 42)) == 200 and not xs("sidewalk_paving", 40, 42)
    red = xs("sidewalk_paving_red", 80, 82)
    assert len(red) == 20 and 20 < red[0] and red[-1] < 30
    assert rep["overrides_applied"] == ["red-island", "slab-street"] and rep["overrides_stale"] == ["nothing-here"]
    assert rep["tris_by_material"] == {"path_asphalt": 80, "sidewalk_paving": 60 + 180, "sidewalk_paving_red": 20,
                                       "sidewalk_slabs": 60 + 200}
    assert rep["m2_by_material"]["sidewalk_paving_red"] == pytest.approx(20.0)
    assert rep["tris_by_provenance"]["authored_override"] == 220 and rep["tris_by_provenance"]["bdot10k_SKRP"] == 200
    # a second run changes nothing (retyped parts are left alone)
    rep2 = PVM.retype_sidewalks(buf.parts, z)
    assert rep2["tris_by_material"].get("path_asphalt") is None and sum(len(p.T) for p in buf.parts) == tris0


def test_retype_is_off_without_rules_and_data_rules_stay_on_the_road_layer():
    buf = M.MeshBuf()
    _strip(buf, "w100:a-b", 0, 10, 4.0, 6.0)
    _strip(buf, "bdot:x", 0, 10, 4.0, 6.0, layer="paved")            # a set-back path: BDOT already chose its material
    n = len(buf.parts)
    assert PVM.retype_sidewalks(buf.parts, None)["enabled"] is False and len(buf.parts) == n
    assert PVM.plan([{"id": "x", "kind": "sidewalk_surface", "surface": "slabs", "polygon_en": [[0, 0], [1, 0], [1, 1]]}]) is None
    z = _zones(bdot=[(LineString([(0, 5), (10, 5)]), "masa bitumiczna")])
    PVM.retype_sidewalks(buf.parts, z)
    by_layer = {p.layer: getattr(p, "export_mat", None) for p in buf.parts}
    assert by_layer == {"road": "path_asphalt", "paved": None}
    with pytest.raises(ValueError):
        PVM.plan(RULES + [{"id": "x", "kind": "sidewalk_surface", "surface": "granite", "polygon_en": [[0, 0], [1, 0], [1, 1]]}])


def test_estate_rule_only_beside_blocks_on_local_streets():
    buf = M.MeshBuf()
    _strip(buf, "w1:a-b", 0, 100, 4.0, 6.0)        # residential
    _strip(buf, "w2:a-b", 0, 100, 14.0, 16.0)      # trunk, as close to the block
    block = Polygon([(40, 8), (60, 8), (60, 12), (40, 12)])
    z = _zones(rules={"estate_slabs": True}, blocks=[block], way_highway={1: "residential", 2: "trunk"})
    rep = PVM.retype_sidewalks(buf.parts, z)
    slabs = [p for p in buf.parts if getattr(p, "export_mat", None) == "sidewalk_slabs"]
    assert len(slabs) == 1 and slabs[0].src == "w1:a-b"
    x = slabs[0].V[slabs[0].T].mean(axis=1)[:, 0]
    assert 40 - PVM.ESTATE_M - 1 < x.min() < 40 - PVM.ESTATE_M + 3 and x.max() < 60 + PVM.ESTATE_M + 1
    assert rep["tris_by_provenance"]["typology(WORKING_VALUE)"] == len(slabs[0].T)


# ------------------------------------------------------------------------------------------------ cycle paths
def test_bdot_cycle_path_material_follows_the_region_rules():
    assert PVM.bdot_cycle_material([], "kostka prefabrykowana") == "cycle_red"          # regions without rules: as before
    assert PVM.bdot_cycle_material([], "masa bitumiczna") == "cycle_red"
    assert PVM.bdot_cycle_material([], "grunt naturalny") is None
    assert PVM.bdot_cycle_material(RULES, "kostka prefabrykowana") == "cycle_red"
    assert PVM.bdot_cycle_material(RULES, "masa bitumiczna") == "cycle_asphalt"         # grey DDR asphalt (ADR 0188)
    sidewalk_only = [dict(RULES[0], mixed_sidewalks=True, cycle_bdot_surface=False)]
    assert PVM.bdot_cycle_material(sidewalk_only, "masa bitumiczna") == "cycle_red"
    assert PVM.bdot_cycle_material(sidewalk_only, "grunt naturalny") is None
    grey = [dict(RULES[0], cycle_paver_material="sidewalk_paving")]
    assert PVM.bdot_cycle_material(grey, "kostka prefabrykowana") == "sidewalk_paving"
    assert PV.PATH_SURFACE["płyty betonowe"] == "sidewalk_slabs"


def test_cycleway_override_sets_the_footway_surface():
    way = {"osm_way": 7, "part": 0, "geometry": [[0.0, 0.0], [80.0, 0.0]],
           "tags": {"highway": "path", "bicycle": "designated", "foot": "designated", "segregated": "yes",
                    "surface": "paved"}}
    data = {"ways": [way]}
    base = CY.plan(data, (0.0, 0.0), [], None, None)
    assert base and base[0]["mat_foot"] == "sidewalk_paving"
    ov = [{"id": "o", "kind": "cycleway", "target": {"osm_way": [7]}, "foot_surface": "slabs"}]
    it = CY.plan(data, (0.0, 0.0), ov, None, None)
    assert it[0]["mat_foot"] == "sidewalk_slabs" and it[0]["mat_cycle"] == base[0]["mat_cycle"]


# ------------------------------------------------------------------------------------------------ regions (git data)
@pytest.mark.parametrize("rid", REGIONS)
def test_region_rules_and_zones_from_git_data(rid):
    d, origin, ov = _region(rid)
    rules = PVM.rules_of(ov)
    assert rules and rules["id"] == "pavements-0237" and rules["crossing_kerb_drops"] and rules["sidewalk_bdot"]
    assert rules["estate_slabs"] is False                           # WORKING_VALUE rule: off until a frame shows it
    z = PVM.plan(ov, origin, _json(d / "generated" / "streetscape_sources.json"),
                 _json(d / "generated" / "osm_context.json"), _json(d / "buildings.geojson"), _json(d / "roads.graph.json"))
    mats = {m for _, m in z.bdot}
    assert {"kostka prefabrykowana", "masa bitumiczna"} <= mats <= set(PVM.BDOT_SIDEWALK)
    half = _json(d / "roads.graph.json")["bbox"]
    for ln, _ in z.bdot:                                            # local metres: inside the 2 km tile (+ clip slack)
        assert max(abs(v) for v in ln.bounds) < 1100, (half, ln.bounds)
    assert z.way_highway and not z.blocks
    for oid, poly, surf in z.polys:
        assert poly.is_valid and 20 < poly.area < 2000 and surf in PVM.MATERIAL, oid


def test_dojlidy_cycle_tracks_stay_grey_and_the_red_strip_is_authored():
    """R6-110 / ADR 0188: no red cycle track in Dojlidy; red blocks only where photo P11-063 shows them."""
    d, origin, ov = _region("bialystok-dojlidy")
    assert PVM.bdot_cycle_material(ov, "kostka prefabrykowana") == "sidewalk_paving"
    assert not [o for o in ov if o.get("kind") == "cycleway" and o.get("colour") == "red"]
    items = CY.plan(_json(d / "generated" / "osm_cycleways.json"), origin, ov, None, None)
    assert items and {it["mat_cycle"] for it in items} <= {"cycle_asphalt", "path_asphalt"}
    red = [o for o in ov if o.get("kind") == "sidewalk_surface"]
    assert [o["id"] for o in red] == ["mickiewicza-kuronia-red-block-strip"] and red[0]["surface"] == "paving_red"
    strip = Polygon(red[0]["polygon_en"])
    cams = {c["id"]: c for c in _json(d / "control_cameras_photo.authored.json")["cameras"]}
    cam = np.array(cams["photo_P11-063"]["pos_en"])
    hd = np.radians(cams["photo_P11-063"]["heading_deg"])
    ahead = cam + 4.5 * np.array([np.sin(hd), np.cos(hd)])          # the strip lies 3-5.5 m in front of the camera
    from shapely.geometry import Point
    assert strip.contains(Point(*ahead)) and not strip.contains(Point(*cam))
    axis = [e for e in _json(d / "roads.graph.json")["edges"] if e["osm_way"] == 258564446]
    ln = LineString(np.asarray(axis[0]["geometry"]) - origin)
    dist = [ln.distance(Point(*p)) for p in red[0]["polygon_en"]]
    assert 4.0 < min(dist) and max(dist) < 9.0                      # a band beside the carriageway, not on it


def test_region_c_keeps_its_red_asphalt_tracks():
    d, origin, ov = _region("bialystok-industrial-c")
    red_ways = {w for o in ov if o.get("kind") == "cycleway" and o.get("colour") == "red" for w in o["target"]["osm_way"]}
    assert len(red_ways) == 11                                      # M65: Rondo Putry / Andersa
    items = CY.plan(_json(d / "generated" / "osm_cycleways.json"), origin, ov, None, None)
    red = {it["osm_way"] for it in items if it["mat_cycle"] == "cycle_asphalt_red"}
    assert red and red <= red_ways | set(CY.RED_ASPHALT_WAYS)
    assert PVM.bdot_cycle_material(ov, "kostka prefabrykowana") == "cycle_red"


@pytest.mark.parametrize("rid,lo", [("bialystok-industrial-c", 60), ("bialystok-dojlidy", 60)])
def test_marked_crossings_in_region_data(rid, lo):
    """The crossings the kerb drops come from: marked OSM crossing nodes on the built roads (snap by chain needs a
    build; here: nodes within 6 m of a graph edge)."""
    d, origin, _ = _region(rid)
    pts = [p for p in _json(d / "generated" / "osm_context.json")["points"]
           if p["kind"] == "highway=crossing" and p.get("crossing") not in PVM.SKIP_CROSSING]
    import shapely
    tree = shapely.STRtree([LineString(e["geometry"]) for e in _json(d / "roads.graph.json")["edges"]])
    near = tree.query_nearest(shapely.points([[p["x"], p["y"]] for p in pts]), max_distance=6.0, all_matches=False)[0]
    assert lo <= len(set(near.tolist())) <= len(pts)


# ------------------------------------------------------------------------------------------------ budget
def test_frame_budget_inputs_exist_and_the_change_is_triangle_neutral():
    """Region C sits at the 2 M triangle limit (streetscape_qa.json mesh_budget.frame_estimate). ADR 0237 adds no
    triangle by construction: kerb drops edit station heights (test_lowered_kerb_adds_no_triangles), the retype
    splits parts (tris_in == tris_out), the gully is one quad of another size. This test pins the inputs of that
    statement: the committed frame estimate and the generator constants that would change it."""
    qa = _json(REPO / "Data" / "Regions" / "bialystok-industrial-c" / "generated" / "streetscape_qa.json")
    fe = qa["mesh_budget"]["frame_estimate"]
    assert len(fe) >= 5 and all(c["tris_high"] > 0 and c["by_category_high"]["roads"] > 0 for c in fe)
    assert NW.DENSE == 0.5 and S.P10_WIDTH == 4.0                    # 8 stations flat + 2 per ramp on a 4 m crossing


def test_paved_edges_skirt_never_folds_inward_on_cw_exterior():
    """Tykocin water-oblique-bridge Z-fighting fix: poly.exterior is a Shapely property returning a new object per access,
    so `ring is poly.exterior` failed on CW exteriors (such as looped footpaths with an interior hole), folding the
    battered skirt inward under the paved surface and causing coplanar Z-fighting."""
    import shapely
    from shapely.geometry.polygon import orient
    loop = LineString([(0, 0), (40, 0), (40, 25), (0, 25), (0, 0)]).buffer(
        1.5, cap_style="flat", join_style="mitre", mitre_limit=2.0)
    cw_poly = orient(shapely.make_valid(loop), sign=-1.0)  # force CW exterior & CCW hole (the bug trigger)
    assert not cw_poly.exterior.is_ccw and cw_poly.interiors[0].is_ccw

    class _Buf:
        def __init__(self):
            self.parts = []
        def add(self, layer, mat, V, UV, T, **kw):
            self.parts.append((layer, mat, np.asarray(V, float), np.asarray(T, int).reshape(-1, 3), kw.get("src", "")))

    class _HF:
        x0, y1 = -10.0, 40.0
    zgrid = np.full((60, 60), 110.0)
    buf = _Buf()
    PV.build_meshes(buf, [{"id": "loop", "poly": cw_poly, "mat": "yard_concrete"}], zgrid, _HF())
    surf_tris = [p[2][p[3]] for p in buf.parts if p[0] == "paved" and not p[4].endswith(":edge")]
    edge_tris = [p[2][p[3]] for p in buf.parts if p[0] == "paved" and p[4].endswith(":edge")]
    assert surf_tris and edge_tris
    surf_u = shapely.union_all([shapely.Polygon(t[:, :2]) for t in np.concatenate(surf_tris)])
    for et in np.concatenate(edge_tris):
        ep = shapely.Polygon(et[:, :2])
        assert ep.intersection(surf_u).area < 1e-4, f"edge skirt folded inward over paved surface: {et[:, :2].tolist()}"


@pytest.mark.parametrize("clockwise", [False, True])
def test_plot_lawn_skirt_stays_behind_fence(clockwise):
    """The lawn edge at the fence must not paint the verge outside the plot."""
    from shapely.geometry.polygon import orient

    lawn = orient(Polygon([(0, 0), (8, 0), (8, 6), (0, 6)]), sign=-1 if clockwise else 1)
    hf = SimpleNamespace(x0=-10.0, y1=20.0)
    edges = []

    def add(layer, mat, vertices, uv, triangles, **kwargs):
        edges.append(vertices[np.unique(triangles)])

    PV._edges(SimpleNamespace(add=add), {"id": "lawn", "poly": lawn, "mat": "plot_lawn"},
              np.full((40, 40), 110.0), hf)

    assert len(edges) == 1
    assert np.ptp(edges[0][:, 2]) == pytest.approx(S.PAVED_FLANGE)
    np.testing.assert_allclose(edges[0][:, :2].min(axis=0), (0, 0))
    np.testing.assert_allclose(edges[0][:, :2].max(axis=0), (8, 6))


@pytest.mark.parametrize("drop", [0.20, 0.41])
def test_cycle_edging_meets_ground_with_shallow_concrete_face(drop):
    """The S8 cycle path sits above the surrounding 1 m terrain mesh."""
    poly = Polygon([(0, 0), (12, 0), (12, 3), (0, 3)])
    hf = SimpleNamespace(x0=-10.0, y1=20.0)
    path_z = np.full((40, 40), 136.0)
    ground_z = path_z + S.EDGING_H - drop
    meshes = {}

    def add(layer, mat, vertices, uv, triangles, **kwargs):
        meshes.setdefault(mat, []).append(vertices[triangles])

    PV._edges(SimpleNamespace(add=add), {"id": "ddr", "poly": poly, "mat": "cycle_asphalt"},
              path_z, hf, ground=ground_z)

    concrete = np.concatenate(meshes["curb_concrete"])
    assert np.ptp(concrete[:, :, 2], axis=1).max() <= 0.05 + 1e-9
    grass = np.concatenate(meshes["verge_grass"])
    # Across the middle of the straight south edge the grass starts at the
    # concrete foot and ends below the 1 m terrain, even for the deepest drop.
    section = grass[(grass[:, :, 0].min(axis=1) <= 6) & (grass[:, :, 0].max(axis=1) >= 6)
                    & (grass[:, :, 1].max(axis=1) < 0)]
    assert section.size
    assert section[:, :, 2].max() == pytest.approx(136.0 + S.EDGING_H - PV.CYCLE_EDGE_FACE_M)
    assert section[:, :, 2].min() < ground_z[0, 0]
    normals = np.cross(section[:, 1] - section[:, 0], section[:, 2] - section[:, 0])
    assert (np.abs(normals[:, 2]) / np.linalg.norm(normals, axis=1)).min() >= 0.85


@pytest.fixture(params=sorted(PV.CYCLE_EDGED))
def cycle_edge_neighbor(request):
    path = box(2, 8, 14, 10)
    path_z = np.ones((17, 17))
    ground = np.full_like(path_z, 0.72)
    hf = SimpleNamespace(x0=0, y1=16, step=1)

    def build(neighbor, *, dip=False):
        meshes = {}
        if dip:
            ground[8:11, 8] = 0.20

        def add(layer, mat, vertices, uv, triangles, **kwargs):
            meshes.setdefault(mat, []).append(vertices[triangles])

        PV._edges(SimpleNamespace(add=add), {"id": "ddr", "poly": path, "mat": request.param},
                  path_z, hf, ground=ground, occupied=path.union(neighbor))
        return {mat: np.concatenate(parts) for mat, parts in meshes.items()}

    return build


@pytest.mark.parametrize("dip,floor", [(False, 0.72), (True, 0.20)])
def test_cycle_edge_neighbor_parallel_has_no_opening(cycle_edge_neighbor, dip, floor):
    meshes = cycle_edge_neighbor(box(2, 6, 14, 7.7), dip=dip)
    concrete = meshes["curb_concrete"]
    assert np.ptp(concrete[:, :, 2], axis=1).max() <= 0.05 + 1e-9
    wall = meshes[PV.CYCLE_EDGE_WALL_MAT]
    end = np.roll(wall, -1, axis=1)
    a, b = wall[:, :, 0], end[:, :, 0]
    crossing = (np.minimum(a, b) <= 8) & (np.maximum(a, b) >= 8) & (a != b)
    fraction = (8 - a[crossing]) / (b[crossing] - a[crossing])
    section = wall[crossing] + fraction[:, None] * (end[crossing] - wall[crossing])
    south = section[section[:, 1] <= 8, 2]
    assert south.max() == pytest.approx(1.0 + S.PAVED_LIFT + S.EDGING_H - PV.CYCLE_EDGE_FACE_M)
    assert south.min() <= floor - PV.CYCLE_BATTER_BURY_M + 1e-9
    south_grass = meshes["verge_grass"]
    assert south_grass[:, :, 1].min() >= 8


@pytest.mark.parametrize("alternate", [False, True])
def test_retaining_foot_samples_diagonal_inside_a_ground_cell(alternate):
    ground = np.ones((5, 5))
    if alternate:
        ground[1, 2] = ground[2, 1] = 0.20
        start, end = np.array([1., 3.]), np.array([2., 2.])
    else:
        ground[1, 1] = ground[2, 2] = 0.20
        start, end = np.array([1., 2.]), np.array([2., 3.])
    fractions, heights = PV.fine_surface_profile(ground, 0., 4., start, end)
    assert fractions == pytest.approx([0., 0.5, 1.])
    assert heights == pytest.approx([1., 0.20, 1.])


@pytest.mark.parametrize("clearance", [0.30, 0.04])
def test_cycle_edge_neighbor_between_stations_has_no_overlap(cycle_edge_neighbor, clearance):
    neighbor = box(7.5, 6, 8.5, 8 - clearance)
    meshes = cycle_edge_neighbor(neighbor)
    for triangles in meshes.values():
        overlap = sum(Polygon(t[:, :2]).intersection(neighbor).area for t in triangles)
        assert overlap == pytest.approx(0.0, abs=1e-9)


def test_cycle_batter_skips_invalid_terrain_without_changing_concrete():
    path = box(2, 8, 14, 10)
    hf = SimpleNamespace(x0=0, y1=16)
    path_z = np.ones((17, 17))
    ground = np.full_like(path_z, 0.72)

    def build():
        meshes = {}

        def add(layer, mat, vertices, uv, triangles, **kwargs):
            meshes[mat] = vertices[triangles]

        PV._edges(SimpleNamespace(add=add), {"id": "ddr", "poly": path, "mat": "cycle_asphalt"},
                  path_z, hf, ground=ground)
        return meshes

    before = build()
    ground[:, :5] = np.nan
    after = build()
    np.testing.assert_array_equal(before["curb_concrete"], after["curb_concrete"])
    grass = after["verge_grass"]
    assert 0 < len(grass) < len(before["verge_grass"])
    assert np.isfinite(grass).all()
    assert grass[:, :, 0].min() >= 5


def test_cycle_batter_skips_zero_length_span_but_keeps_concrete(monkeypatch):
    path = Polygon([(2, 2), (14, 2), (14, 2), (14, 9), (2, 9)])
    hf = SimpleNamespace(x0=0, y1=16)
    path_z = np.ones((17, 17))
    meshes = {}
    # Keep the repeated station to exercise the edge emitter independently of simplification.
    monkeypatch.setattr(PV, "_edge_keep", lambda points, *_: np.arange(len(points)))

    def add(layer, mat, vertices, uv, triangles, **kwargs):
        meshes[mat] = vertices[triangles]

    PV._edges(SimpleNamespace(add=add), {"id": "ddr", "poly": path, "mat": "cycle_asphalt"},
              path_z, hf, ground=path_z - 0.28)

    assert len(meshes["curb_concrete"]) == 3 * (len(meshes["verge_grass"]) + 2)


def test_cycle_batter_uses_retaining_face_for_tall_drop():
    from terrain_mesh.conform import terrain_walls

    path = box(2, 8, 14, 10)
    hf = SimpleNamespace(x0=0, y1=16)
    ground = np.zeros((17, 17))
    parts = []

    def add(layer, mat, vertices, uv, triangles, *, src, **kwargs):
        parts.append(SimpleNamespace(layer=layer, mat=mat, V=vertices, T=triangles, src=src))

    PV._edges(SimpleNamespace(add=add), {"id": "ddr", "poly": path, "mat": "cycle_asphalt"},
              np.full_like(ground, 1.2), hf, ground=ground)

    assert {p.mat for p in parts} == {"curb_concrete", PV.CYCLE_EDGE_WALL_MAT}
    wall = next(p for p in parts if p.mat == PV.CYCLE_EDGE_WALL_MAT)
    face = wall.V[wall.T]
    assert (face[:, :, 2].min(axis=1) < ground.min()).all()
    assert (face[:, :, 2].max(axis=1) > 1.0).all()
    normals = np.cross(face[:, 1] - face[:, 0], face[:, 2] - face[:, 0])
    assert (normals[:, 2] == 0).all()
    qa = terrain_walls(parts, ground, hf)
    assert qa["count"] == 0
    assert qa["cycle_retaining"]["faces"] == len(wall.T)
    assert qa["cycle_retaining"]["max_face_dz_m"] > 1.0
    wall.src = "other_wall"
    assert terrain_walls(parts, ground, hf)["count"] > 0


def test_cycle_batter_handles_collapsed_rays_on_occupied_surface():
    # With zero clearance a ray collapses to its lip. GEOS reports an
    # intersection with the occupied polygon, but returns an empty cut.
    lip = np.array([[2.0, 2.0, 1.0], [4.0, 2.0, 1.0]])
    outward = np.array([[0.0, -1.0], [0.0, -1.0]])
    hf = SimpleNamespace(x0=0, y1=8)
    ground = np.full((9, 9), 0.72)

    toe, valid = PV._cycle_batter_toe(lip, outward, ground, hf, np.zeros(len(lip)), box(1, 2, 5, 4))

    assert valid.all()
    assert np.isfinite(toe).all()
    np.testing.assert_array_equal(toe[:, :2], lip[:, :2])


def test_cycle_batter_clamps_toe_to_grid_edges():
    lip = np.array([[0.1, 4, 1], [0.1, 6, 1], [4, 7.9, 1], [6, 7.9, 1]])
    outward = np.array([[-1, 0], [-1, 0], [0, 1], [0, 1]])
    hf = SimpleNamespace(x0=0, y1=8)
    ground = np.tile(np.arange(9) * 0.01, (9, 1))

    toe, valid = PV._cycle_batter_toe(lip, outward, ground, hf, np.ones(len(lip)), occupied=None)

    assert valid.all()
    np.testing.assert_allclose(toe[:, :2], [[0, 4], [0, 6], [4, 8], [6, 8]])
    np.testing.assert_allclose(toe[:, 2], np.array([0, 0, 0.04, 0.06]) - PV.CYCLE_BATTER_BURY_M)

