"""Replay the CSV independently of the probe ranking and direction enumeration."""
import csv
import json
from functools import cache

from tools.worldgen.qa import bialystok_links as links
from tools.worldgen.navgraph import build_route_graph as nav


@cache
def network(tile):
    graph = nav.load_graph(tile)
    rules = links.DATA / "Regions" / tile / "turn_restrictions.json"
    table = nav.build(graph, (0, 0), json.loads(rules.read_text(encoding="utf8"))["restrictions"],
                      closed_edges=nav.load_closed_edges(tile, graph))
    return table, {e["id"]: i for i, e in enumerate(table["edges"])}


def replay(tile, ids, start, end):
    table, index = network(tile)
    first, last = map(index.get, ids)
    prev = None
    for i in (first, last):
        edge = table["edges"][i]
        assert edge["osm_way"] != 222579337
        assert not edge["flags"] & links.BLOCK
        a, b = edge["from"], edge["to"]
        if table["nodes"][a][:2] != start:
            assert not edge["flags"] & nav.F_ONEWAY
            a, b = b, a
        assert table["nodes"][a][:2] == start
        if prev is not None:
            assert a == prev
            targets = set()
            for src, via, dst, kind in table["restrictions"]:
                if src == first and via == a:
                    if kind:
                        targets.add(dst)
                    else:
                        assert dst != last
            assert not targets or last in targets
        prev = b
        start = table["nodes"][b][:2]
    assert start == end
    return [table["edges"][i]["osm_way"] for i in (first, last)]


def test_replay_both_directions(tmp_path):
    copy = tmp_path / "links.csv"
    links.export(copy)
    assert copy.read_text() == links.OUT.read_text()
    with links.OUT.open() as f:
        rows = list(csv.DictReader(f))
    with (links.DATA / "Streaming/route_links.bialystok-candidates.csv").open() as f:
        expected = {(r["tile"], r["neighbor"]) for r in csv.DictReader(f)}
    assert len(expected) == 49
    assert len(rows) == 98
    assert {(r["src"], r["dst"]) for r in rows} == expected | {(b, a) for a, b in expected}
    for r in rows:
        assert r["status"] == "UNVERIFIED"
        start, seam, end = [(float(r[k + "_x"]), float(r[k + "_y"])) for k in ("start", "seam", "end")]
        left = replay(r["src"], (r["approach"], r["exit"]), start, seam)
        right = replay(r["dst"], (r["entry"], r["departure"]), seam, end)
        assert left[-1] == right[0] == int(r["osm_way"])


def test_turn_rules_and_access():
    rules = [(1, 2, 3, 0), (4, 2, 5, 1)]
    assert not links.allowed(rules, 1, 2, 3)
    assert links.allowed(rules, 1, 9, 3)
    assert not links.allowed(rules, 4, 2, 3)
    assert links.allowed(rules, 4, 2, 5)
    edge = {"class": 1, "length": 1, "flags": 0, "osm_way": 222579337}
    assert not links.public(edge, {"attrs": {}})
    edge["osm_way"] = 1
    for flag in (nav.F_NO_TRUCK, nav.F_RESTRICTED, nav.F_HGV_DESTINATION, nav.F_HGV_TIMED):
        assert not links.public(dict(edge, flags=flag), {"attrs": {}})
    for key in ("maxweight", "access", "hgv:conditional"):
        assert not links.public(edge, {"attrs": {key: {"v": "private"}}})
