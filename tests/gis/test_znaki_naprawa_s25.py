"""Regression tests for helium-znaki-naprawa-s25 in streetscape.signs_route.osm_signs.

Every root cause from artifacts/helium-znaki-miejsca-s25/WYNIKI.md has synthetic checks AND real-tile checks
(read-only, no Unity, no build_world, no writes to Data/raw/derived or Data/Regions/*/generated):
  1. Reversed chain (rev XOR source_reversed, matching furniture.py:1111) for give_way/stop AND traffic_sign.
  2. Road choice by node centreline (smallest |lat| <= 1.5 m), never max(RANK); path / missing / offset skipped.
  3. Oneway handling: explicit conflict skipped; missing direction uses c.dirn.
  4. Two-way give_way/stop without direction: skipped when too close to junction centre or ambiguous.
  5. Post falling on another chain's carriageway ribbon is skipped (not left in a lane).
  6. Angle-aware duplicate skip: same-approach (< 40 deg) skipped; opposite / perpendicular kept.
"""

from __future__ import annotations

import json
import math
import sys
from pathlib import Path

import numpy as np
import pytest

from conftest import REPO

sys.path.insert(0, str(REPO / "tools" / "worldgen"))

ORIGIN = (775000.0, 596000.0)


def _face(yaw: float) -> np.ndarray:
    return np.array([-math.sin(yaw), math.cos(yaw)], float)


def _make_chain(cid, p0, p1, hw=3.0, cls="L", highway="residential",
                dirn=0, chain_rev=False, source_reversed=False):
    from roads.geom import Polyline
    from roads.network import Chain, EdgeSection
    pts = np.array([p0, p1], float)
    steps = max(2, int(round(math.hypot(p1[0] - p0[0], p1[1] - p0[1]))) + 1)
    dense = np.column_stack([np.linspace(p0[0], p1[0], steps), np.linspace(p0[1], p1[1], steps)])
    line = Polyline(dense)
    n = len(line.s)
    sec = EdgeSection(
        edge_id=cid, highway=highway, cls=cls, width=hw * 2, lanes=2,
        lanes_fwd=1, lanes_bwd=1, lane_w=hw - 0.25, edge_strip=0.25,
        width_src="test", surface_mat="road_asphalt", oneway=(dirn != 0),
        bridge=False, layer=0, roundabout=False, maxspeed=50.0,
        turn_fwd=None, turn_bwd=None, source_reversed=source_reversed,
    )
    c = Chain(
        id=cid, node_a=f"{cid}:a", node_b=f"{cid}:b", edges=[(cid, chain_rev)],
        raw=pts, raw_spans=[(0.0, float(line.length), cid, chain_rev)],
        line=line,
        sec_idx=np.zeros(n, dtype=int),
        hw=np.full(n, hw, float),
        dirn=np.full(n, dirn, dtype=int),
        bridge=np.zeros(n, dtype=bool),
        z=np.zeros(n, float),
        e=np.zeros(n, float),
        meta={"rev": np.full(n, chain_rev, dtype=bool)},
    )
    return c, sec


def _make_net(chain_secs, nodes=None):
    from types import SimpleNamespace
    chains, secs = [], []
    for i, (c, s) in enumerate(chain_secs):
        c.sec_idx[:] = i
        chains.append(c)
        secs.append(s)
    return SimpleNamespace(chains=chains, sec_list=secs, nodes=nodes or {})


def _node(nid, e, n, tags):
    return {
        "osm_node": nid,
        "tags": tags,
        "geometry": {"type": "Point", "coordinates": [ORIGIN[0] + e, ORIGIN[1] + n]},
    }


def _run_osm_signs(net, nodes, juncs=None, pre_items=None):
    from roads import network
    from streetscape import furniture as FU
    from streetscape import signs_route as SR
    network.assign_sides(net, [], built_up=True)
    pl = FU.Placer(lambda e, n: np.zeros(np.shape(e)))
    for it in (pre_items or []):
        pl.items.append(dict(it))
    rep, codes = {}, set()
    SR.osm_signs(pl, net, {"osm": {"nodes": nodes, "areas": []}, "bdot10k": {}},
                 np.array(ORIGIN), juncs or [], rep, codes)
    return pl, rep


def _run_tile(rid):
    from roads import junctions as J, network as Nw, pipeline
    from streetscape import furniture as FU
    from streetscape import signs_route as SR
    region = pipeline.load_region(rid)
    origin = np.array([region["origin"]["x"], region["origin"]["y"]], float)
    rdir = pipeline.REGIONS / rid
    ctx = json.loads((rdir / "generated" / "osm_context.json").read_text(encoding="utf-8"))
    src = json.loads((rdir / "generated" / "streetscape_sources.json").read_text(encoding="utf-8"))
    net, _, _, _ = pipeline.build_network(rid, seam_taper=False)
    pts, foot = pipeline.ctx_local(ctx, tuple(origin))
    Nw.assign_sides(net, foot, built_up=True)
    juncs = J.build_junctions(net, pts)
    Nw.assign_sides(net, foot, built_up=True, trims=True)
    pl = FU.Placer(lambda e, n: np.zeros(np.shape(e)))
    frep, codes = {}, set()
    FU.junction_signs(pl, net, juncs, pts, frep, codes)
    SR.osm_signs(pl, net, src, origin, juncs, frep, codes)
    return net, src, origin, juncs, pl, frep


# --------------------------------------------------------------------------------------------- Synthetic tests
@pytest.mark.parametrize("chain_rev,src_rev,direction,exp_face_x,exp_side_y", [
    (False, False, "forward",  -1.0, -1.0),
    (True,  False, "forward",  +1.0, +1.0),
    (False, True,  "forward",  +1.0, +1.0),
    (True,  True,  "forward",  -1.0, -1.0),
    (True,  False, "backward", -1.0, -1.0),
])
def test_synth_reversed_chain_rule(chain_rev, src_rev, direction, exp_face_x, exp_side_y):
    c, sec = _make_chain("c1", (0.0, 0.0), (100.0, 0.0), chain_rev=chain_rev, source_reversed=src_rev)
    net = _make_net([(c, sec)])
    pl, rep = _run_osm_signs(net, [_node(101, 50.0, 0.0, {"highway": "give_way", "direction": direction})])
    assert rep["osm_signs"]["placed"] == {"A-7": 1}
    plate = next(it for it in pl.items if it["p"] == "plate_A-7")
    assert _face(plate["yaw"])[0] == pytest.approx(exp_face_x, abs=0.05)
    assert np.sign(plate["n"]) == exp_side_y


def test_synth_traffic_sign_also_honours_reversed_chain():
    c, sec = _make_chain("c1", (0.0, 0.0), (100.0, 0.0), chain_rev=True, source_reversed=False)
    net = _make_net([(c, sec)])
    pl, rep = _run_osm_signs(net, [_node(102, 50.0, 0.0, {"traffic_sign": "maxspeed", "maxspeed": "40", "direction": "forward"})])
    assert rep["osm_signs"]["placed"] == {"B-33_40": 1}
    plate = next(it for it in pl.items if it["p"] == "plate_B-33_40")
    assert _face(plate["yaw"])[0] == pytest.approx(1.0, abs=0.05)
    assert plate["n"] > 0


def test_synth_centreline_beats_rank_and_skips_far_lat():
    c_res, s_res = _make_chain("res", (0.0, 0.0), (100.0, 0.0), hw=3.0, cls="L", highway="residential")
    c_srv, s_srv = _make_chain("srv", (0.0, 4.8), (100.0, 4.8), hw=2.2, cls="D", highway="service")
    net = _make_net([(c_res, s_res), (c_srv, s_srv)])
    pl, rep = _run_osm_signs(net, [
        _node(201, 50.0, 0.1, {"highway": "give_way", "direction": "forward"}),
        _node(202, 70.0, -3.5, {"highway": "stop", "direction": "forward"}),
    ])
    assert rep["osm_signs"]["placed"] == {"A-7": 1}
    assert rep["osm_signs"]["skipped_uncertain"] == 1
    plate = next(it for it in pl.items if it["p"] == "plate_A-7")
    assert plate["n"] < -3.0


def test_synth_oneway_uses_dirn_and_skips_conflict():
    c_ow, s_ow = _make_chain("ow", (0.0, 0.0), (100.0, 0.0), hw=3.0, cls="L", highway="residential", dirn=1)
    net = _make_net([(c_ow, s_ow)])
    pl, rep = _run_osm_signs(net, [
        _node(301, 30.0, 0.0, {"highway": "give_way"}),                        # no direction -> +x (oneway)
        _node(302, 60.0, 0.0, {"highway": "give_way", "direction": "backward"}),  # conflict -> skipped
    ])
    assert rep["osm_signs"]["placed"] == {"A-7": 1}
    assert rep["osm_signs"]["skipped_uncertain"] == 1
    plate = next(it for it in pl.items if it["p"] == "plate_A-7")
    assert _face(plate["yaw"])[0] == pytest.approx(-1.0, abs=0.05)


def test_synth_ambiguous_twoway_junction_skipped():
    from types import SimpleNamespace
    c, sec = _make_chain("c1", (0.0, 0.0), (100.0, 0.0), hw=3.0, dirn=0)
    net = _make_net([(c, sec)])
    j_mid_a = SimpleNamespace(center=np.array([35.0, 0.0]), nodes=[], roundabout=False, signalized=False)
    j_mid_b = SimpleNamespace(center=np.array([65.0, 0.0]), nodes=[], roundabout=False, signalized=False)
    pl, rep = _run_osm_signs(net, [
        _node(401, 50.0, 0.0, {"highway": "give_way"}),    # 15 m to both junctions -> ambiguous
        _node(402, 35.8, 0.0, {"highway": "give_way"}),    # 0.8 m from junction centre -> noise
    ], juncs=[j_mid_a, j_mid_b])
    assert rep["osm_signs"]["placed"] == {}
    assert rep["osm_signs"]["skipped_uncertain"] == 2


def test_synth_on_other_carriageway_skipped():
    c1, s1 = _make_chain("c1", (0.0, 0.0), (100.0, 0.0), hw=2.2, cls="D", highway="service", dirn=1)
    c2, s2 = _make_chain("c2", (0.0, -4.0), (100.0, -4.0), hw=2.2, cls="D", highway="service", dirn=1)
    net = _make_net([(c1, s1), (c2, s2)])
    pl, rep = _run_osm_signs(net, [_node(501, 50.0, 0.0, {"highway": "give_way"})])
    assert rep["osm_signs"]["placed"] == {}
    assert rep["osm_signs"]["skipped_carriageway"] == 1


def test_synth_dup_is_angle_aware():
    c, sec = _make_chain("c1", (0.0, 0.0), (100.0, 0.0), hw=3.0, dirn=0)
    net = _make_net([(c, sec)])
    # Opposite-facing plate 2 m away (facing +x, yaw=-pi/2) must NOT suppress a sign facing -x (yaw=+pi/2)
    pre = [{"p": "plate_A-7", "e": 50.0, "n": -4.0, "yaw": -math.pi / 2.0, "src": "rule:other"}]
    pl, rep = _run_osm_signs(net, [_node(601, 50.0, 0.0, {"highway": "give_way", "direction": "forward"})], pre_items=pre)
    assert rep["osm_signs"]["placed"] == {"A-7": 1}
    assert rep["osm_signs"]["dup_skipped"] == 0


# --------------------------------------------------------------------------------------------- Real tiles
def test_real_maczka_reversed_chains_fixed():
    net, src, origin, juncs, pl, frep = _run_tile("bialystok-maczka")
    # n3145340766 (new, rev=True, direction=forward): must be placed facing oncoming traffic on right side
    hit = [it for it in pl.items if it.get("src") == "osm:node/3145340766" and it["p"] == "plate_A-7"]
    assert len(hit) == 1
    nd = next(n for n in src["osm"]["nodes"] if int(n["osm_node"]) == 3145340766)
    q = np.asarray(nd["geometry"]["coordinates"], float) - origin
    ch = next(c for c in net.chains if any("137547627" in str(e[0]) for e in c.edges))
    s, _ = ch.line.project(q)
    tang, _ = ch.line.frame(s)
    # rev=True, src_rev=False, forward -> travel = -tang -> face = +tang
    assert float(np.dot(_face(hit[0]["yaw"]), tang)) > 0.9
    right = np.array([-tang[1], tang[0]])  # right of -tang
    assert float(np.dot(np.array([hit[0]["e"], hit[0]["n"]]) - q, right)) > 2.0
    # n4314795906 (old main, rev=True, direction=backward): corrected corner coincides with real PL:B-1 n2482696231
    assert not any(it.get("src") == "osm:node/4314795906" for it in pl.items)


def test_real_kleeberga_centreline_carriageway_and_close_pair():
    net, src, origin, juncs, pl, frep = _run_tile("bialystok-kleeberga")
    # n3144227218: placed on residential w281813932, NOT adjacent service
    hit = [it for it in pl.items if it.get("src") == "osm:node/3144227218" and it["p"] == "plate_A-7"]
    assert len(hit) == 1
    nd = next(n for n in src["osm"]["nodes"] if int(n["osm_node"]) == 3144227218)
    q = np.asarray(nd["geometry"]["coordinates"], float) - origin
    ch = next(c for c in net.chains if any("281813932" in str(e[0]) for e in c.edges))
    s, _ = ch.line.project(q)
    p = np.array([hit[0]["e"], hit[0]["n"]])
    _, lat_res = ch.line.project(p)
    assert abs(abs(lat_res) - (float(ch.hw_at(s)) + 0.9)) < 1.0  # right beside residential kerb
    # n4811166380: would land on adjacent service carriageway -> skipped
    assert not any(it.get("src") == "osm:node/4811166380" for it in pl.items)
    assert frep["osm_signs"]["skipped_carriageway"] >= 1
    # n4811166376 (B-20) and n4811166377 (A-7): different junctions at 42 deg -> both kept
    assert any(it.get("src") == "osm:node/4811166376" and it["p"] == "plate_B-20" for it in pl.items)
    assert any(it.get("src") == "osm:node/4811166377" and it["p"] == "plate_A-7" for it in pl.items)


def test_real_industrial_c_oneway_and_missing_service():
    _, _, _, _, pl, frep = _run_tile("bialystok-industrial-c")
    # n4332889394: service missing from graph beside secondary (|lat|=3.44 m) -> skipped
    assert not any(it.get("src") == "osm:node/4332889394" for it in pl.items)
    # n5711599623: oneway=yes without direction; post falls onto adjacent service carriageway -> skipped
    assert not any(it.get("src") == "osm:node/5711599623" for it in pl.items)
    assert frep["osm_signs"]["skipped_uncertain"] >= 1
    assert frep["osm_signs"]["skipped_carriageway"] >= 1


def test_real_dw678_02_oneway_conflict_skipped():
    _, _, _, _, pl, frep = _run_tile("dw678-02")
    assert not any(it.get("src") == "osm:node/2399803366" for it in pl.items)
    assert frep["osm_signs"]["skipped_uncertain"] >= 1


def test_real_s8_01_oneway_missing_direction_follows_oneway():
    net, src, origin, _, pl, _ = _run_tile("s8-01")
    for nid, wid in ((2248465430, "215414832"), (2248465435, "215414833")):
        hit = [it for it in pl.items if it.get("src") == f"osm:node/{nid}" and it["p"] == "plate_A-7"]
        assert len(hit) == 1, f"missing A-7 for {nid}"
        nd = next(n for n in src["osm"]["nodes"] if int(n["osm_node"]) == nid)
        q = np.asarray(nd["geometry"]["coordinates"], float) - origin
        ch = next(c for c in net.chains if any(wid in str(e[0]) for e in c.edges))
        s, _ = ch.line.project(q)
        tang, _ = ch.line.frame(s)
        dirn = int(ch.dirn[ch.idx(s)])
        assert float(np.dot(_face(hit[0]["yaw"]), tang * dirn)) < -0.9


def test_real_bacieczki_carriageway_skipped():
    _, _, _, _, pl, frep = _run_tile("dw669-bacieczki")
    assert not any(it.get("src") == "osm:node/2755074398" for it in pl.items)
    assert frep["osm_signs"]["skipped_carriageway"] >= 1


def test_real_starosielce_paths_link_ambiguous_and_roundabout_dups():
    _, _, _, _, pl, frep = _run_tile("dw669-starosielce")
    placed = {it.get("src", "") for it in pl.items}
    # highway=path nodes + shifted primary_link + centre-of-junction no-dir nodes + roundabout dups
    for bad in (6772383830, 6772383831, 6772383832, 6772383833, 7088327678,
                6539681233, 6760751151, 6140957160, 6140957161):
        assert f"osm:node/{bad}" not in placed, f"should have skipped osm:node/{bad}"
    assert frep["osm_signs"]["dup_skipped"] >= 2
    assert frep["osm_signs"]["skipped_uncertain"] >= 7


def test_real_wiadukt_traffic_sign_reversed_chain_fixed():
    net, src, origin, _, pl, _ = _run_tile("dw669-wiadukt")
    hit = [it for it in pl.items if it.get("src") == "osm:node/2998255996" and it["p"] == "plate_B-33_40"]
    assert len(hit) == 1
    nd = next(n for n in src["osm"]["nodes"] if int(n["osm_node"]) == 2998255996)
    q = np.asarray(nd["geometry"]["coordinates"], float) - origin
    ch = next(c for c in net.chains if any("208218900" in str(e[0]) for e in c.edges))
    s, _ = ch.line.project(q)
    tang, _ = ch.line.frame(s)
    # rev=True, src_rev=False, forward -> travel = -tang -> face = +tang
    assert float(np.dot(_face(hit[0]["yaw"]), tang)) > 0.9
