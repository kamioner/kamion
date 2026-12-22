"""GR-H + GR-J fixes in scripts/audit-petla-s25.py (potwierdzone: mistral-potwierdz-mapa-s25 rows 3-4).

GR-H: the audit's own DiGraph kept the LAST of two parallel edges between the same node pair; in
dw671-tykocin-03 that replaced the 46 m DW671 edge w1111506762 with the 124 m service way w553605081.
ADR 0303 / roadgraph.to_digraph keep the SHORTER edge - add_directed applies the same rule.

GR-J: turn restrictions with via_is_way (via_node=null, e.g. the four no_u_turn relations of s8-12)
were matched against via = "n" + str(None) = "nNone", which never occurs on a path. restriction_hits
matches the from_way, via_ways..., to_way sequence along the saved path instead, and the audit exits
non-zero on any hit (node-via or way-via).
"""

from __future__ import annotations

import importlib.util
from pathlib import Path

import networkx as nx

REPO = Path(__file__).resolve().parents[2]
SCRIPT = REPO / "scripts" / "audit-petla-s25.py"


def _load():
    spec = importlib.util.spec_from_file_location("audit_petla_s25", SCRIPT)
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


AP = _load()


# ------------------------------------------------------------------ GR-H: parallel edges keep the shorter (ADR 0303)
def test_parallel_edges_keep_the_shorter_regardless_of_order():
    for order in ([1111506762, 553605081], [553605081, 1111506762]):
        lengths = {1111506762: 46.025, 553605081: 124.445}
        g = nx.DiGraph()
        for osm in order:
            AP.add_directed(g, "n5343489004", "n5343489009", length=lengths[osm], kind="road", geom=[], osm=osm)
        e = g["n5343489004"]["n5343489009"]
        assert e["length"] == 46.025, e
        assert e["osm"] == 1111506762, e


def test_longer_edge_does_not_replace_shorter_and_other_direction_is_kept():
    g = nx.DiGraph()
    AP.add_directed(g, "a", "b", length=46.025, kind="secondary", geom=[], osm=1)
    AP.add_directed(g, "a", "b", length=124.445, kind="service", geom=[], osm=2)
    AP.add_directed(g, "b", "a", length=30.0, kind="service", geom=[], osm=3)
    assert g["a"]["b"]["length"] == 46.025
    assert g["b"]["a"]["length"] == 30.0


def test_main_flow_uses_the_helper_and_exits_nonzero_on_hits():
    src = SCRIPT.read_text(encoding="utf-8")
    assert "add_directed(g, u, v, length=e[\"length_m\"]" in src
    assert "g.add_edge(u, v, length=e[\"length_m\"]" not in src
    assert "restriction_hits(result, restrictions, aliases)" in src
    assert 'return 1 if hits else 0' in src
    # the old inline matching loop is gone from main() (the helper keeps its own node-via branch)
    main_src = src.split("def main():")[1]
    assert 'for r in read(f)["restrictions"]' not in main_src
    assert "via_ids = {via, aliases[x[0]].get(via, via)}" not in main_src


# ------------------------------------------------------------------ GR-J: via-way restrictions on the saved path
def _row(tile, a, b, osm, metres=10.0):
    return (tile, a, b, "primary", osm, metres)


NO_U_TURN_VIA_WAY = {"id": 12093916, "restriction": "no_u_turn", "from_way": 692277649, "to_way": 888490241,
                     "via_node": None, "via_is_way": True, "via_ways": [179631946]}


def test_via_way_no_u_turn_hit_on_from_via_to_sequence():
    result = [_row("s8-12", "n1", "n2", 692277649),
              _row("s8-12", "n2", "n3", 179631946),
              _row("s8-12", "n3", "n4", 888490241)]
    hits = AP.restriction_hits(result, {"s8-12": [NO_U_TURN_VIA_WAY]}, {"s8-12": {}})
    assert [(h[0][4], h[1][4], h[2]) for h in hits] == [(692277649, 888490241, 12093916)]


def test_via_way_no_hit_when_the_via_way_is_not_taken():
    result = [_row("s8-12", "n1", "n2", 692277649),
              _row("s8-12", "n2", "n3", 999999),
              _row("s8-12", "n3", "n4", 888490241)]
    assert AP.restriction_hits(result, {"s8-12": [NO_U_TURN_VIA_WAY]}, {"s8-12": {}}) == []


def test_via_way_sequence_must_match_in_order_and_stay_in_one_tile():
    # via way taken in the opposite order: no hit
    result = [_row("s8-12", "n1", "n2", 692277649),
              _row("s8-12", "n2", "n3", 179631946),
              _row("s8-12", "n3", "n4", 888490241),
              _row("s8-12", "n4", "n5", 179631946)]
    assert AP.restriction_hits(result, {"s8-12": [NO_U_TURN_VIA_WAY]}, {"s8-12": {}}) != []
    # the to_way edge is in another tile: the relation does not apply there
    result_cross = [_row("s8-12", "n1", "n2", 692277649),
                    _row("s8-12", "n2", "n3", 179631946),
                    _row("s8-11", "n3", "n4", 888490241)]
    assert AP.restriction_hits(result_cross, {"s8-12": [NO_U_TURN_VIA_WAY], "s8-11": []}, {"s8-12": {}, "s8-11": {}}) == []


def test_node_via_still_matched_including_alias_and_only_semantics():
    only_right = {"id": 12093910, "restriction": "only_right_turn", "from_way": 183381878, "to_way": 183381875,
                  "via_node": 2315329138, "via_is_way": False}
    no_left = {"id": 7, "restriction": "no_left_turn", "from_way": 10, "to_way": 20,
               "via_node": 99, "via_is_way": False}
    restr = {"s8-12": [only_right, no_left]}
    aliases = {"s8-12": {"n2315329138": "n2315329138"}}
    # only_right_turn: driving the to_way is allowed, another exit is the violation
    assert AP.restriction_hits([_row("s8-12", "a", "n2315329138", 183381878), _row("s8-12", "n2315329138", "b", 183381875)],
                              restr, aliases) == []
    hits = AP.restriction_hits([_row("s8-12", "a", "n2315329138", 183381878), _row("s8-12", "n2315329138", "b", 777)],
                              restr, aliases)
    assert [h[2] for h in hits] == [12093910]
    # no_left_turn via node: taking the to_way is the violation
    assert [h[2] for h in AP.restriction_hits([_row("s8-12", "a", "n99", 10), _row("s8-12", "n99", "b", 20)],
                                               restr, aliases)] == [7]
    assert AP.restriction_hits([_row("s8-12", "a", "n99", 10), _row("s8-12", "n99", "b", 21)], restr, aliases) == []


def test_node_via_node_alias_is_translated():
    no_left = {"id": 7, "restriction": "no_left_turn", "from_way": 10, "to_way": 20,
               "via_node": 99, "via_is_way": False}
    # knyszyn split: the effective node key is the coordinates, the ingested id maps through the alias
    result = [_row("knyszyn", "a", "(748300.0, 613631.0)", 10), _row("knyszyn", "(748300.0, 613631.0)", "b", 20)]
    assert AP.restriction_hits(result, {"knyszyn": [no_left]}, {"knyszyn": {"n99": "(748300.0, 613631.0)"}}) != []
    assert AP.restriction_hits(result, {"knyszyn": [no_left]}, {"knyszyn": {}}) == []
