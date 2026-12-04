"""ADR 0307 (D91): B-16 / B-18 before bridges with a height / weight limit in the road graph - synthetic data, plus
the real edge of the DW671 bridge over the Narew in Tykocin (roads.graph.json in git)."""

from __future__ import annotations

import json
from pathlib import Path

import numpy as np
import pytest

from streetscape import limit_signs as LS
from streetscape import signs as SG

REPO = Path(__file__).resolve().parents[2]
ORIGIN = (750000.0, 600000.0)


def _net(bridge_attrs, oneway="no", stations=(0, 200, 400, 600), bridge_edges=(1,)):
    """Straight east-west road with configurable approach lengths and restricted edges."""
    from roads import network
    ox, oy = ORIGIN
    nodes = [{"id": f"n{i}", "x": ox + s, "y": oy} for i, s in enumerate(stations)]

    def edge(i, extra):
        return {"id": f"e{i}", "from": f"n{i}", "to": f"n{i + 1}",
                "geometry": [[ox + stations[i], oy], [ox + stations[i + 1], oy]],
                "attrs": {"highway": {"v": "secondary"}, "oneway": {"v": oneway}, "lanes": {"v": 2}, **extra}}
    g = {"nodes": nodes, "edges": [edge(i, bridge_attrs if i in bridge_edges else {})
                                  for i in range(len(nodes) - 1)]}
    net = network.load(g, ORIGIN)
    for c in net.chains:
        n = len(c.line.s)
        c.z, c.e = np.zeros(n), np.zeros(n)
    network.assign_sides(net, [], built_up=False)
    return net, {e["id"]: e["attrs"] for e in g["edges"]}


def _placer():
    from streetscape import furniture as FU
    return FU.Placer(lambda e, n: np.zeros(np.shape(e)))


TYKOCIN = {"bridge": {"v": "yes"}, "layer": {"v": 1}, "maxheight": {"v": "3.7", "src": "osm"},
           "maxweight:hgv": {"v": "12 ton", "src": "osm"}}


def test_faces_and_codes():
    assert SG.is_known("B-16_3.7") and SG.is_known("B-16_4") and not SG.is_known("B-16")
    shape, im = SG.face("B-16_3.7")
    assert shape == "disc" and im.size == (SG.S, SG.S)
    a = np.asarray(im)
    assert a[SG.S // 2, 6, 3] > 0 and a[SG.S // 2, 6, 0] > 150 and a[SG.S // 2, 6, 1] < 90      # red ring
    assert LS.plates_for(3.7, 12.0) == ["B-16_3.7", "B-18_12"]
    assert LS.plates_for(None, 7.5) == ["B-18_7.5"] and LS.plates_for(4.0, None) == ["B-16_4"]


def test_edge_limits_only_on_structures():
    assert LS.edge_limits(TYKOCIN) == (3.7, 12.0)
    assert LS.edge_limits({"maxweight": {"v": "12", "src": "osm"}}) == (None, None)
    assert LS.edge_limits({"bridge": {"v": "yes"}, "maxheight": {"v": "default", "src": "osm"}}) == (None, None)
    assert LS.edge_limits({"tunnel": {"v": "yes"}, "maxheight": {"v": "3,5 m", "src": "osm"},
                           "maxweight": {"v": "3500 kg", "src": "osm"}}) == (3.5, 3.5)


def test_both_entries_signed_right_side_facing_traffic():
    net, attrs = _net(TYKOCIN)
    pl, rep, codes = _placer(), {}, set()
    LS.limit_signs(pl, net, attrs, rep, codes)
    r = rep["limit_signs"]
    assert codes == {"B-16_3.7", "B-18_12"} and r["placed"] == {"B-16_3.7": 2, "B-18_12": 2}
    (st,) = r["structures"]
    assert st["edge"] == "e1" and st["maxheight_m"] == 3.7 and st["maxweight_t"] == 12.0
    ents = {e["dir"]: e for e in st["entries"]}
    assert set(ents) == {"forward", "backward"} and all(e["placed"] for e in ents.values())
    for e in ents.values():
        assert e["before_m"] == pytest.approx(LS.BEFORE_M, abs=1.5)
    c = net.chains[0]
    tang, _ = c.line.frame(ents["forward"]["s"])
    east = float(tang[0]) > 0                      # chain may run either way
    w_entry = ents["forward"] if east else ents["backward"]     # the post met by eastbound traffic
    e_entry = ents["backward"] if east else ents["forward"]
    assert w_entry["e"] == pytest.approx(200.0 - LS.BEFORE_M, abs=1.5) and w_entry["n"] < -3.0   # right of eastbound
    assert e_entry["e"] == pytest.approx(400.0 + LS.BEFORE_M, abs=1.5) and e_entry["n"] > 3.0    # right of westbound
    plates = [it for it in pl.items if it["p"].startswith("plate_B-1")]
    assert len(plates) == 4
    west = sorted((it for it in plates if it["e"] < 300.0), key=lambda it: -it["z"])
    assert [it["p"] for it in west] == ["plate_B-16_3.7", "plate_B-18_12"]                      # B-16 on top


def test_oneway_bridge_gets_one_entry_and_no_limit_no_sign():
    net, attrs = _net(TYKOCIN, oneway="yes")
    pl, rep, codes = _placer(), {}, set()
    LS.limit_signs(pl, net, attrs, rep, codes)
    (st,) = rep["limit_signs"]["structures"]
    assert len(st["entries"]) == 1 and rep["limit_signs"]["placed"] == {"B-16_3.7": 1, "B-18_12": 1}
    net, attrs = _net({"bridge": {"v": "yes"}})
    pl, rep, codes = _placer(), {}, set()
    LS.limit_signs(pl, net, attrs, rep, codes)
    assert rep["limit_signs"]["structures"] == [] and not codes and not pl.items


@pytest.mark.parametrize(("bridge_edge", "blocked_direction"), [(0, "forward"), (1, "backward")])
def test_chain_boundary_skips_only_the_entry_without_approach(bridge_edge, blocked_direction):
    net, attrs = _net(TYKOCIN, stations=(0, 30, 60), bridge_edges=(bridge_edge,))
    pl = _placer()
    result = LS.limit_signs(pl, net, attrs, {}, set())
    (structure,) = result["structures"]
    blocked, = (entry for entry in structure["entries"] if entry["dir"] == blocked_direction)
    placed, = (entry for entry in structure["entries"] if entry["dir"] != blocked_direction)
    assert not blocked["placed"] and blocked["reason"] == "no_upstream_space"
    assert blocked["before_m"] is None
    assert placed["placed"] and placed["before_m"] == pytest.approx(15)
    assert len(pl.pts["sign"]) == 1


@pytest.mark.parametrize(("trim", "distance"), [(0, 4.25), (4.25, None), (6, None)])
def test_short_approach_respects_the_exact_entry_and_trim(trim, distance):
    net, attrs = _net(TYKOCIN, stations=(0, 5.25, 30.75, 60))
    net.chains[0].t_a = trim
    result = LS.limit_signs(_placer(), net, attrs, {}, set())
    fwd = result["structures"][0]["entries"][0]
    assert fwd["dir"] == "forward" and fwd["entry_s"] == pytest.approx(5.25)
    if distance is None:
        assert not fwd["placed"] and fwd["reason"] == "no_upstream_space"
    else:
        assert fwd["placed"] and fwd["before_m"] == pytest.approx(distance)
        assert fwd["entry_s"] - fwd["s"] == pytest.approx(distance)


def test_reversed_oneway_signs_the_east_entry_of_the_entire_run():
    net, attrs = _net(TYKOCIN, oneway="-1", stations=(0, 20, 40, 60, 80), bridge_edges=(1, 2))
    pl = _placer()
    result = LS.limit_signs(pl, net, attrs, {}, set())
    (structure,) = result["structures"]
    (entry,) = structure["entries"]
    assert entry["dir"] == "backward" and entry["edge"] == "e2"
    assert entry["placed"] and entry["before_m"] == pytest.approx(15)
    assert entry["e"] == pytest.approx(75) and entry["n"] > 0
    assert len(pl.pts["sign"]) == 1


def test_full_trim_interval_produces_no_posts():
    net, attrs = _net(TYKOCIN, stations=(0, 20, 40, 60))
    net.chains[0].t_a = net.chains[0].t_b = 30
    pl = _placer()
    result = LS.limit_signs(pl, net, attrs, {}, set())
    assert [entry["reason"] for entry in result["structures"][0]["entries"]] == ["no_upstream_space"] * 2
    assert not pl.items


def test_occupied_approach_retries_only_upstream_and_reports_exhaustion():
    net, attrs = _net(TYKOCIN)
    pl = _placer()
    LS.limit_signs(pl, net, attrs, {}, set())
    rep = LS.limit_signs(pl, net, attrs, {}, set())
    assert all(entry["before_m"] == pytest.approx(19) for entry in rep["structures"][0]["entries"])
    LS.limit_signs(pl, net, attrs, {}, set())
    rep = LS.limit_signs(pl, net, attrs, {}, set())
    assert [entry["reason"] for entry in rep["structures"][0]["entries"]] == ["near_sign"] * 2


def test_tykocin_bridge_edge_in_the_graph():
    g = json.loads((REPO / "Data/Regions/tykocin/roads.graph.json").read_text(encoding="utf-8"))
    lim = {e["id"]: LS.edge_limits(e["attrs"]) for e in g["edges"]}
    hit = {k: v for k, v in lim.items() if v != (None, None)}
    assert hit == {"w96942026:1123400724-1123401506": (3.7, 12.0)}
